"""Blackbox-Test: eigene Protokoll-Implementierung in Python, Zugriff nur über das Netz."""
import gzip, hashlib, hmac, os, select, socket, struct, subprocess, sys, tempfile, time
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
from cryptography.hazmat.primitives import padding
PW, PORT, EXE = "blackbox-Passwort-1", 8799, sys.argv[1]
H = lambda k, d: hmac.new(k, d, hashlib.sha256).digest()
s_ = lambda b: struct.pack(">i", len(b)) + b
cache = {}
def master(salt):
    if salt not in cache: cache[salt] = hashlib.pbkdf2_hmac("sha256", PW.encode(), salt, 200000, 32)
    return cache[salt]
def encrypt(plain, salt):
    m, iv = master(salt), os.urandom(16)
    p = padding.PKCS7(128).padder(); data = p.update(plain) + p.finalize()
    e = Cipher(algorithms.AES(H(m, b"enc")), modes.CBC(iv)).encryptor()
    body = b"NSV1" + struct.pack(">i", 200000) + salt + iv + e.update(data) + e.finalize()
    return body + H(H(m, b"mac"), body)
def decrypt(blob):
    m = master(blob[8:24]); assert hmac.compare_digest(blob[-32:], H(H(m, b"mac"), blob[:-32]))
    d = Cipher(algorithms.AES(H(m, b"enc")), modes.CBC(blob[24:40])).decryptor()
    u = padding.PKCS7(128).unpadder(); return u.update(d.update(blob[40:-32]) + d.finalize()) + u.finalize()
traffic = bytearray()
def raw(data, timeout=20, half_close=False):
    c = socket.create_connection(("127.0.0.1", PORT), timeout=timeout); out = b""
    try:
        c.sendall(data); traffic.extend(data)
        if half_close: c.shutdown(socket.SHUT_WR)
        while True:
            b = c.recv(65536)
            if not b: break
            out += b
    except (ConnectionError, socket.timeout): pass
    finally: c.close()
    traffic.extend(out); return out
def req(method, path, auth=None, body=None, length=None):
    h = f"{method} {path} HTTP/1.1\r\nHost: x\r\n"
    if auth: h += f"X-Auth: {auth}\r\n"
    if body is not None or length is not None: h += f"Content-Length: {len(body) if length is None else length}\r\n"
    out = raw(h.encode() + b"\r\n" + (body or b""))
    if not out: return 0, b""
    head, _, rest = out.partition(b"\r\n\r\n"); return int(head.split()[1]), rest
def hello():
    c, b = req("GET", "/hello"); assert c == 200 and len(b) == 32; return b[:16], b[16:]
def proof(salt, nonce, method): return H(H(master(salt), b"auth"), s_(method.encode()) + nonce).hex()
class Server:
    def __enter__(self):
        self.p = subprocess.Popen(["mono", EXE, tempfile.mkdtemp(), str(PORT), PW], stdout=subprocess.PIPE, text=True)
        assert self.p.stdout.readline().strip() == "READY"; return self
    def done(self, wait=8):
        r, _, _ = select.select([self.p.stdout], [], [], wait)
        return self.p.stdout.readline().strip() if r else None
    def __exit__(self, *a): self.p.kill(); self.p.wait()
def port_open():
    try: socket.create_connection(("127.0.0.1", PORT), timeout=1).close(); return True
    except OSError: return False
results = []
def test(name):
    def wrap(f):
        try:
            with Server() as srv: f(srv)
            results.append(True); print("OK   ", name)
        except Exception as e:
            results.append(False); print("FAIL ", name, "->", type(e).__name__, e)
        time.sleep(0.3)
    return wrap
def session():
    salt, nonce = hello()
    code, blob = req("GET", "/vault", proof(salt, nonce, "GET")); assert code == 200
    plain = decrypt(blob); assert plain[:10] == s_(b"server") and plain[10:26] == nonce
    return salt, nonce, blob, gzip.decompress(plain[26:])
def upload(salt, nonce, db): return encrypt(s_(b"client") + nonce + gzip.compress(db, 1), salt)
def post(salt, nonce, body): return req("POST", "/vault", proof(salt, nonce, "POST"), body)[0]

@test("Normaler Ablauf, danach ist der Port zu")
def _(srv):
    salt, nonce, blob, db = session(); assert post(salt, nonce, upload(salt, nonce, db)) == 200
    assert srv.done().startswith("DONE True"); time.sleep(0.3); assert not port_open()
@test("Mitschnitt enthält keinen Klartext und kein Passwort")
def _(srv):
    traffic.clear(); salt, nonce, blob, db = session(); post(salt, nonce, upload(salt, nonce, db))
    assert b"KLARTEXTMARKER-4711" in db
    for needle in (b"KLARTEXTMARKER", b"Geheim", b"Anna", PW.encode()): assert needle not in traffic, needle
@test("Ohne Anmeldung 403, nach 3 Versuchen Server aus")
def _(srv):
    hello()
    for a in (None, "00" * 32, "x"): assert req("GET", "/vault", a)[0] == 403
    assert srv.done().startswith("DONE False"); time.sleep(0.3); assert not port_open()
@test("Unbekannte Pfade und Methoden: 404")
def _(srv):
    for m, p in (("GET", "/"), ("GET", "/../tresor.dat"), ("DELETE", "/vault"), ("PUT", "/vault")): assert req(m, p)[0] == 404
@test("Verfälschter Upload wird verworfen")
def _(srv):
    salt, nonce, blob, db = session(); b = bytearray(upload(salt, nonce, db)); b[60] ^= 1
    assert post(salt, nonce, bytes(b)) == 400; assert "docs=1" in srv.done()
@test("Server-Antwort zurückspiegeln wird verworfen")
def _(srv):
    salt, nonce, blob, db = session(); assert post(salt, nonce, blob) == 400; assert srv.done().startswith("DONE False")
@test("Alter Upload aus anderer Sitzung (Replay) wird verworfen")
def _(srv):
    salt, nonce = hello(); old = upload(salt, os.urandom(16), b"egal")
    assert post(salt, nonce, old) == 400; assert "docs=1" in srv.done()
@test("Gültig verschlüsselter Datenmüll beschädigt nichts")
def _(srv):
    salt, nonce, blob, db = session(); assert post(salt, nonce, upload(salt, nonce, b"NSDB\0\0\0\1\x7f\xff\xff\xff")) == 400
    assert "docs=1" in srv.done()
@test("Absurde Content-Length: 413")
def _(srv):
    salt, nonce = hello()
    for n in (0, -5, 10**12, "abc"): assert req("POST", "/vault", proof(salt, nonce, "POST"), length=n)[0] == 413, n
@test("Abgebrochener Upload: Server läuft weiter")
def _(srv):
    salt, nonce = hello()
    raw(f"POST /vault HTTP/1.1\r\nX-Auth: {proof(salt, nonce, 'POST')}\r\nContent-Length: 5000\r\n\r\nabc".encode(), half_close=True)
    hello(); assert srv.done(1) is None
@test("200 zufällige Müll-Anfragen: Server überlebt")
def _(srv):
    import random; r = random.Random(1)
    for i in range(200):
        junk = bytes(r.getrandbits(8) for _ in range(r.randint(0, 300)))
        if i % 2: junk = b"GET /hello HTTP/1.1\r\n" + junk
        raw(junk, timeout=5, half_close=True)
    raw(b"A" * 100000, half_close=True); hello()
@test("Langsamer Störer (1 Byte/s) blockiert den echten Sync nicht")
def _(srv):
    import threading
    stop = threading.Event()
    def slow():
        try:
            c = socket.create_connection(("127.0.0.1", PORT))
            while not stop.is_set(): c.sendall(b"A"); time.sleep(1)
        except OSError: pass
    threading.Thread(target=slow, daemon=True).start(); time.sleep(0.5)
    try:
        t = time.time(); hello(); assert time.time() - t < 5, "zu langsam"
    finally: stop.set()
@test("25 langsame Verbindungen gleichzeitig, danach klappt der Sync")
def _(srv):
    socks = [socket.create_connection(("127.0.0.1", PORT)) for _ in range(25)]
    for c in socks: c.sendall(b"GET")
    try:
        t = time.time(); salt, nonce, blob, db = session(); assert post(salt, nonce, upload(salt, nonce, db)) == 200
        assert time.time() - t < 15; assert srv.done().startswith("DONE True")
    finally:
        for c in socks: c.close()
@test("Zwei gleichzeitige Uploads: nur einer wird übernommen")
def _(srv):
    from concurrent.futures import ThreadPoolExecutor
    salt, nonce, blob, db = session(); body = upload(salt, nonce, db)
    with ThreadPoolExecutor(2) as ex: codes = list(ex.map(lambda i: post(salt, nonce, body), range(2)))
    assert codes.count(200) == 1, codes; assert srv.done().startswith("DONE True"); assert srv.done(1) in (None, "")
print(f"{sum(results)}/{len(results)} bestanden"); sys.exit(0 if all(results) else 1)
