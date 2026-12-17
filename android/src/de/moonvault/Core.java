// Moonvault – Kernlogik. Datenformat identisch mit pc/Core.cs
package de.moonvault;

import java.io.*;
import java.net.*;
import java.nio.charset.Charset;
import java.security.*;
import java.text.Normalizer;
import java.util.*;
import java.util.zip.*;
import javax.crypto.*;
import javax.crypto.spec.*;

public final class Core {
    static final Charset UTF8 = Charset.forName("UTF-8");

    public static class WrongPassword extends Exception {
        public WrongPassword() { super("Falsches Passwort oder beschädigte Daten."); }
    }

    // ---------- Krypto ----------
    public static final int ITER = 200000;
    static final Map<String, byte[]> cache = new HashMap<String, byte[]>();
    static final SecureRandom RNG = new SecureRandom();

    public static byte[] random(int n) { byte[] b = new byte[n]; RNG.nextBytes(b); return b; }
    static Mac mac(byte[] key) throws GeneralSecurityException {
        Mac m = Mac.getInstance("HmacSHA256");
        m.init(new SecretKeySpec(key.length == 0 ? new byte[64] : key, "HmacSHA256"));
        return m;
    }
    public static byte[] hmac(byte[] key, byte[] data) throws GeneralSecurityException { return mac(key).doFinal(data); }
    public static String hex(byte[] b) {
        StringBuilder s = new StringBuilder();
        for (byte x : b) { s.append(Character.forDigit((x >> 4) & 15, 16)); s.append(Character.forDigit(x & 15, 16)); }
        return s.toString();
    }
    public static String sha(byte[] d) {
        try { return hex(MessageDigest.getInstance("SHA-256").digest(d)); }
        catch (NoSuchAlgorithmException e) { throw new RuntimeException(e); }
    }
    public static byte[] master(String password, byte[] salt, int iter) throws GeneralSecurityException {
        byte[] pw = Normalizer.normalize(password, Normalizer.Form.NFC).getBytes(UTF8);
        String id = sha(pw) + hex(salt) + iter;
        synchronized (cache) { if (cache.containsKey(id)) return cache.get(id); }
        Mac m = mac(pw);
        m.update(salt);
        byte[] u = m.doFinal(new byte[]{0, 0, 0, 1});
        byte[] result = u.clone();
        for (int i = 1; i < iter; i++) {
            u = m.doFinal(u);
            for (int j = 0; j < 32; j++) result[j] ^= u[j];
        }
        synchronized (cache) { cache.put(id, result); }
        return result;
    }
    public static void forget() { synchronized (cache) { cache.clear(); } }
    static byte[] subKey(byte[] m, String label) throws GeneralSecurityException { return hmac(m, label.getBytes(UTF8)); }

    static byte[] aes(int mode, byte[] key, byte[] iv, byte[] data, int off, int len) throws GeneralSecurityException {
        Cipher c = Cipher.getInstance("AES/CBC/PKCS5Padding");
        c.init(mode, new SecretKeySpec(key, "AES"), new IvParameterSpec(iv));
        return c.doFinal(data, off, len);
    }
    public static byte[] encrypt(byte[] plain, String password, byte[] salt) throws Exception {
        byte[] m = master(password, salt, ITER), iv = random(16);
        byte[] enc = aes(Cipher.ENCRYPT_MODE, subKey(m, "enc"), iv, plain, 0, plain.length);
        Writer w = new Writer();
        w.raw("NSV1".getBytes(UTF8)); w.num(ITER); w.raw(salt); w.raw(iv); w.raw(enc);
        w.raw(hmac(subKey(m, "mac"), w.toBytes()));
        return w.toBytes();
    }
    public static byte[] decrypt(byte[] blob, String password) throws Exception {
        if (blob.length < 88 || !new String(blob, 0, 4, UTF8).equals("NSV1")) throw new IOException("Keine Moonvault-Datei.");
        Reader r = new Reader(blob); r.raw(4);
        int iter = r.num();
        if (iter != ITER) throw new IOException("Unbekannte Dateiversion.");
        byte[] salt = r.raw(16), iv = r.raw(16);
        byte[] m = master(password, salt, iter);
        byte[] body = Arrays.copyOf(blob, blob.length - 32);
        byte[] tag = Arrays.copyOfRange(blob, blob.length - 32, blob.length);
        if (!MessageDigest.isEqual(tag, hmac(subKey(m, "mac"), body))) throw new WrongPassword();
        return aes(Cipher.DECRYPT_MODE, subKey(m, "enc"), iv, body, 40, body.length - 40);
    }

    public static byte[] pack(byte[] data) throws IOException {
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        GZIPOutputStream z = new GZIPOutputStream(o, 65536) {{ def.setLevel(Deflater.BEST_SPEED); }};
        z.write(data); z.close();
        return o.toByteArray();
    }
    public static byte[] unpack(byte[] data) throws IOException {
        if (data.length < 2 || data[0] != 0x1f || data[1] != (byte) 0x8b) return data;
        return readAll(new GZIPInputStream(new ByteArrayInputStream(data), 65536), 600);
    }

    public static final class Writer {
        final ByteArrayOutputStream s = new ByteArrayOutputStream();
        public void raw(byte[] b) { s.write(b, 0, b.length); }
        public void num(int v) { raw(new byte[]{(byte) (v >> 24), (byte) (v >> 16), (byte) (v >> 8), (byte) v}); }
        public void lng(long v) { num((int) (v >> 32)); num((int) v); }
        public void bool(boolean v) { s.write(v ? 1 : 0); }
        public void bytes(byte[] b) { num(b.length); raw(b); }
        public void str(String v) { bytes(v.getBytes(UTF8)); }
        public byte[] toBytes() { return s.toByteArray(); }
    }
    public static final class Reader {
        final byte[] d; int p;
        public Reader(byte[] data) { d = data; }
        public byte[] raw(int n) throws IOException {
            if (n < 0 || n > d.length - p) throw new IOException("Daten unvollständig.");
            byte[] r = Arrays.copyOfRange(d, p, p + n); p += n; return r;
        }
        public int num() throws IOException { byte[] b = raw(4); return ((b[0] & 255) << 24) | ((b[1] & 255) << 16) | ((b[2] & 255) << 8) | (b[3] & 255); }
        public long lng() throws IOException { long h = num(); long l = num() & 0xffffffffL; return (h << 32) | l; }
        public boolean bool() throws IOException { return raw(1)[0] != 0; }
        public byte[] bytes() throws IOException { return raw(num()); }
        public String str() throws IOException { return new String(bytes(), UTF8); }
    }

    // ---------- Modell ----------
    static String newId() { return UUID.randomUUID().toString().replace("-", ""); }

    public static final class Version {
        public String id = newId(), name = "", text = "", device = "";
        public long time = System.currentTimeMillis();
        public boolean deleted;
        public final TreeMap<String, String> images = new TreeMap<String, String>();

        public String hash() {
            Writer w = new Writer(); w.str(name); w.str(text); w.bool(deleted);
            for (Map.Entry<String, String> i : images.entrySet()) { w.str(i.getKey()); w.str(i.getValue()); }
            return sha(w.toBytes());
        }
        public Version edit(String dev) {
            Version v = new Version(); v.name = name; v.text = text; v.device = dev; v.deleted = deleted;
            v.images.putAll(images); v.time = Math.max(v.time, time + 1); return v;
        }
        void write(Writer w) {
            w.str(id); w.str(name); w.str(text); w.lng(time); w.str(device); w.bool(deleted);
            w.num(images.size());
            for (Map.Entry<String, String> i : images.entrySet()) { w.str(i.getKey()); w.str(i.getValue()); }
        }
        static Version read(Reader r) throws IOException {
            Version v = new Version();
            v.id = r.str(); v.name = r.str(); v.text = r.str(); v.time = r.lng(); v.device = r.str(); v.deleted = r.bool();
            int n = r.num();
            for (int i = 0; i < n; i++) { String k = r.str(); v.images.put(k, r.str()); }
            return v;
        }
    }
    public static final class Doc {
        public String id = newId();
        public Version current;
        public List<Version> history = new ArrayList<Version>();
        public boolean commit(Version v) {
            if (v.hash().equals(current.hash())) return false;
            history.add(current); current = v; return true;
        }
    }
    public static final class Person {
        public String name; public long time; public boolean deleted;
        Person(String n, long t, boolean d) { name = n; time = t; deleted = d; }
    }
    public static final class Mention {
        public Doc doc; public int line; public String text;
    }
    public static final class MergeResult {
        public int added, updated, conflicts;
        public String toString() { return added + " neu, " + updated + " aktualisiert, " + conflicts + " Konflikt(e) (ältere Fassung liegt im Verlauf)"; }
    }
    static boolean contains(List<Version> l, String id) { for (Version v : l) if (v.id.equals(id)) return true; return false; }

    public static final class Db {
        public final List<Doc> docs = new ArrayList<Doc>();
        public final List<Person> people = new ArrayList<Person>();
        public final Map<String, byte[]> blobs = new HashMap<String, byte[]>();

        public byte[] serialize() {
            Writer w = new Writer();
            w.raw("NSDB".getBytes(UTF8)); w.num(1);
            w.num(blobs.size());
            for (Map.Entry<String, byte[]> b : blobs.entrySet()) { w.str(b.getKey()); w.bytes(b.getValue()); }
            w.num(docs.size());
            for (Doc d : docs) {
                w.str(d.id); d.current.write(w); w.num(d.history.size());
                for (Version v : d.history) v.write(w);
            }
            w.num(people.size());
            for (Person p : people) { w.str(p.name); w.lng(p.time); w.bool(p.deleted); }
            return w.toBytes();
        }
        public static Db deserialize(byte[] data) throws IOException {
            Reader r = new Reader(data);
            if (!new String(r.raw(4), UTF8).equals("NSDB") || r.num() != 1) throw new IOException("Unbekanntes Format.");
            Db db = new Db();
            int n = r.num();
            for (int i = 0; i < n; i++) { String k = r.str(); db.blobs.put(k, r.bytes()); }
            n = r.num();
            for (int i = 0; i < n; i++) {
                Doc d = new Doc(); d.id = r.str(); d.current = Version.read(r);
                int m = r.num();
                for (int j = 0; j < m; j++) d.history.add(Version.read(r));
                db.docs.add(d);
            }
            n = r.num();
            for (int i = 0; i < n; i++) db.people.add(new Person(r.str(), r.lng(), r.bool()));
            return db;
        }
        public String addBlob(byte[] data) { String h = sha(data); blobs.put(h, data); return h; }

        public Doc findByName(String name) {
            for (Doc d : docs) if (!d.current.deleted && d.current.name.equalsIgnoreCase(name)) return d;
            return null;
        }
        public String freeName(String wanted) {
            String n = wanted;
            for (int i = 2; findByName(n) != null; i++) n = wanted + " (" + i + ")";
            return n;
        }
        public Doc create(String name, String text, String device) {
            Doc d = new Doc(); d.current = new Version();
            d.current.name = freeName(name); d.current.text = text; d.current.device = device;
            docs.add(d); return d;
        }
        public Doc importText(String name, String text, String device) {
            Doc d = findByName(name);
            if (d == null) return create(name, text, device);
            Version v = d.current.edit(device); v.text = text; d.commit(v); return d;
        }
        public byte[] exportPackage(Doc d) {
            Db one = new Db(); Doc c = new Doc(); c.id = d.id; c.current = d.current; one.docs.add(c);
            for (String h : d.current.images.values()) one.blobs.put(h, blobs.get(h));
            return one.serialize();
        }
        public Doc importPackage(byte[] data, String device) throws IOException {
            Db one = deserialize(data);
            if (one.docs.size() != 1) throw new IOException("Paket enthält kein Dokument.");
            Version src = one.docs.get(0).current;
            for (byte[] b : one.blobs.values()) addBlob(b);
            Doc d = importText(src.name, src.text, device);
            Version v = d.current.edit(device); v.images.clear(); v.images.putAll(src.images); d.commit(v);
            return d;
        }

        public MergeResult merge(Db other) {
            MergeResult res = new MergeResult();
            for (Map.Entry<String, byte[]> b : other.blobs.entrySet())
                if (!blobs.containsKey(b.getKey()) && sha(b.getValue()).equals(b.getKey())) blobs.put(b.getKey(), b.getValue());
            Set<String> otherIds = new HashSet<String>();
            for (Doc d : other.docs) otherIds.add(d.id);
            for (Doc r : other.docs) {
                Doc l = null;
                for (Doc d : docs) if (d.id.equals(r.id)) { l = d; break; }
                if (l == null && !r.current.deleted) {
                    Doc same = findByName(r.current.name);
                    if (same != null && !otherIds.contains(same.id)) {
                        l = same;
                        if (r.id.compareTo(l.id) < 0) l.id = r.id;
                    }
                }
                if (l == null) {
                    Doc c = new Doc(); c.id = r.id; c.current = r.current; c.history.addAll(r.history); docs.add(c);
                    if (!r.current.deleted) res.added++;
                    continue;
                }
                Version a = l.current, c = r.current, win;
                if (a.id.equals(c.id)) win = a;
                else if (contains(l.history, c.id)) win = a;
                else if (contains(r.history, a.id)) win = c;
                else {
                    boolean remoteNewer = c.time > a.time || (c.time == a.time && c.id.compareTo(a.id) > 0);
                    win = remoteNewer ? c : a;
                    if (!a.hash().equals(c.hash())) res.conflicts++;
                }
                if (win != a && !win.hash().equals(a.hash())) res.updated++;
                Map<String, Version> all = new HashMap<String, Version>();
                for (Version v : l.history) all.put(v.id, v);
                for (Version v : r.history) all.put(v.id, v);
                all.put(a.id, a); all.put(c.id, c);
                all.remove(win.id);
                List<Version> hist = new ArrayList<Version>(all.values());
                Collections.sort(hist, new Comparator<Version>() {
                    public int compare(Version x, Version y) {
                        if (x.time != y.time) return x.time < y.time ? -1 : 1;
                        return x.id.compareTo(y.id);
                    }
                });
                l.current = win; l.history = hist;
            }
            for (Person p : other.people) {
                Person mine = person(p.name);
                if (mine == null) people.add(new Person(p.name, p.time, p.deleted));
                else if (p.time > mine.time || (p.time == mine.time && p.deleted)) { mine.name = p.name; mine.time = p.time; mine.deleted = p.deleted; }
            }
            return res;
        }

        // ---------- @-Personen ----------
        Person person(String n) { for (Person p : people) if (p.name.equalsIgnoreCase(n)) return p; return null; }
        public static String cleanName(String n) { return n.replace("@", "").replaceAll("\\s+", " ").trim(); }
        public void setPerson(String name, boolean deleted) {
            name = cleanName(name);
            if (name.length() == 0) return;
            Person p = person(name);
            if (p == null) people.add(new Person(name, System.currentTimeMillis(), deleted));
            else { p.deleted = deleted; p.time = Math.max(System.currentTimeMillis(), p.time + 1); }
        }
        public List<String> mentionsIn(String line) { return mentionsIn(line, knownNames()); }
        List<String> knownNames() {
            List<String> known = new ArrayList<String>();
            for (Person p : people) if (!p.deleted) known.add(p.name);
            Collections.sort(known, new Comparator<String>() {
                public int compare(String a, String b) { return b.length() - a.length(); }
            });
            return known;
        }
        static List<String> mentionsIn(String line, List<String> known) {
            List<String> found = new ArrayList<String>();
            for (int i = line.indexOf('@'); i >= 0; i = line.indexOf('@', i + 1)) {
                if (i > 0 && Character.isLetterOrDigit(line.charAt(i - 1))) continue;
                String hit = null;
                for (String k : known) {
                    int end = i + 1 + k.length();
                    if (line.regionMatches(true, i + 1, k, 0, k.length())
                            && (end == line.length() || !Character.isLetterOrDigit(line.charAt(end)))) { hit = k; break; }
                }
                if (hit == null) {
                    int e = i + 1;
                    while (e < line.length() && (Character.isLetterOrDigit(line.charAt(e)) || line.charAt(e) == '_' || line.charAt(e) == '-')) e++;
                    hit = line.substring(i + 1, e);
                }
                if (hit.length() > 0) found.add(hit);
            }
            return found;
        }
        public TreeMap<String, List<Mention>> mentionIndex() {
            TreeMap<String, List<Mention>> idx = new TreeMap<String, List<Mention>>(String.CASE_INSENSITIVE_ORDER);
            for (Person p : people) if (!p.deleted) idx.put(p.name, new ArrayList<Mention>());
            List<String> known = knownNames();
            for (Doc d : docs) {
                if (d.current.deleted || d.current.text.indexOf('@') < 0) continue;
                String[] lines = d.current.text.replace("\r", "").split("\n", -1);
                for (int i = 0; i < lines.length; i++) {
                    if (lines[i].indexOf('@') < 0) continue;
                    Set<String> seen = new TreeSet<String>(String.CASE_INSENSITIVE_ORDER);
                    for (String name : mentionsIn(lines[i], known)) {
                        if (!seen.add(name)) continue;
                        if (!idx.containsKey(name)) idx.put(name, new ArrayList<Mention>());
                        Mention m = new Mention(); m.doc = d; m.line = i + 1; m.text = lines[i].trim();
                        idx.get(name).add(m);
                    }
                }
            }
            return idx;
        }
    }

    // ---------- Kopierfelder ----------
    public static final String OPEN = "```kopieren", CLOSE = "```";
    static List<int[]> ranges(String[] lines) {
        List<int[]> r = new ArrayList<int[]>();
        for (int i = 0; i < lines.length; i++) {
            if (!lines[i].equals(OPEN)) continue;
            int j = i + 1;
            while (j < lines.length && !lines[j].equals(CLOSE)) j++;
            if (j >= lines.length) break;
            r.add(new int[]{i, j}); i = j;
        }
        return r;
    }
    static String join(List<String> l) {
        StringBuilder s = new StringBuilder();
        for (int i = 0; i < l.size(); i++) { if (i > 0) s.append('\n'); s.append(l.get(i)); }
        return s.toString();
    }
    public static List<String> copyFields(String text) {
        String[] lines = text.replace("\r", "").split("\n", -1);
        List<String> res = new ArrayList<String>();
        for (int[] g : ranges(lines)) res.add(join(Arrays.asList(lines).subList(g[0] + 1, g[1])));
        return res;
    }
    public static String replaceField(String text, int index, String value) {
        String[] lines = text.replace("\r", "").split("\n", -1);
        int[] g = ranges(lines).get(index);
        List<String> o = new ArrayList<String>();
        for (int i = 0; i <= g[0]; i++) o.add(lines[i]);
        if (value.length() > 0) for (String l : value.replace("\r", "").split("\n", -1)) o.add(l.equals(CLOSE) ? " " + l : l);
        for (int i = g[1]; i < lines.length; i++) o.add(lines[i]);
        return join(o);
    }

    // ---------- Zeilenvergleich ----------
    public static String diff(String oldText, String newText) {
        String[] oa = oldText.replace("\r", "").split("\n", -1), ob = newText.replace("\r", "").split("\n", -1);
        int head = 0, tail = 0, min = Math.min(oa.length, ob.length);
        while (head < min && oa[head].equals(ob[head])) head++;
        while (tail < min - head && oa[oa.length - 1 - tail].equals(ob[ob.length - 1 - tail])) tail++;
        String[] a = Arrays.copyOfRange(oa, head, oa.length - tail), b = Arrays.copyOfRange(ob, head, ob.length - tail);
        if ((long) a.length * b.length > 1000000) return "Zu viele Änderungen für den Zeilenvergleich.";
        int[][] t = new int[a.length + 1][b.length + 1];
        for (int i = a.length - 1; i >= 0; i--)
            for (int j = b.length - 1; j >= 0; j--)
                t[i][j] = a[i].equals(b[j]) ? t[i + 1][j + 1] + 1 : Math.max(t[i + 1][j], t[i][j + 1]);
        StringBuilder s = new StringBuilder();
        for (int i = 0; i < head; i++) s.append("   ").append(oa[i]).append('\n');
        int x = 0, y = 0;
        while (x < a.length || y < b.length) {
            if (x < a.length && y < b.length && a[x].equals(b[y])) { s.append("   ").append(a[x]).append('\n'); x++; y++; }
            else if (x < a.length && (y >= b.length || t[x + 1][y] >= t[x][y + 1])) s.append("-  ").append(a[x++]).append('\n');
            else s.append("+  ").append(b[y++]).append('\n');
        }
        for (int i = oa.length - tail; i < oa.length; i++) s.append("   ").append(oa[i]).append('\n');
        return s.toString();
    }

    // ---------- Tresor ----------
    public static byte[] readAll(InputStream in) throws IOException { return readAll(in, 200); }
    static byte[] readAll(InputStream in, int maxMb) throws IOException {
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        byte[] buf = new byte[65536]; int n;
        try {
            while ((n = in.read(buf)) > 0) {
                o.write(buf, 0, n);
                if (o.size() > maxMb * 1024 * 1024) throw new IOException("Datei zu groß.");
            }
        } finally { in.close(); }
        return o.toByteArray();
    }
    static void writeAtomic(File f, byte[] data) throws IOException {
        File tmp = new File(f.getPath() + ".tmp");
        FileOutputStream o = new FileOutputStream(tmp);
        try { o.write(data); o.getFD().sync(); } finally { o.close(); }
        if (!tmp.renameTo(f)) throw new IOException("Speichern fehlgeschlagen.");
    }

    public static final class Vault {
        final File data, recovery;
        public Db db;
        String password; byte[] salt;
        public Vault(File dir) { dir.mkdirs(); data = new File(dir, "tresor.dat"); recovery = new File(dir, "rettung.dat"); }
        public boolean exists() { return data.exists(); }
        public String password() { return password; }
        public synchronized void save() throws Exception { writeAtomic(data, encrypt(pack(db.serialize()), password, salt)); }
        public void unlock(String pw) throws Exception {
            byte[] blob = readAll(new FileInputStream(data), 600);
            db = Db.deserialize(unpack(decrypt(blob, pw)));
            password = pw; salt = Arrays.copyOfRange(blob, 8, 24);
        }
        public void lock() { db = null; password = null; forget(); }
        static String recoveryKey(String code, String answer) {
            return code.toUpperCase(Locale.ROOT).replaceAll("[^A-Z0-9]", "") + "\n"
                    + answer.trim().toLowerCase(Locale.ROOT).replaceAll("\\s+", " ");
        }
        public String setPassword(String pw, String question, String answer) throws Exception {
            if (db == null) db = new Db();
            String abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            byte[] rnd = random(24);
            StringBuilder code = new StringBuilder();
            for (int i = 0; i < 24; i++) { if (i > 0 && i % 4 == 0) code.append('-'); code.append(abc.charAt(rnd[i] & 31)); }
            password = pw; salt = random(16);
            Writer w = new Writer();
            w.str(question);
            w.bytes(encrypt(pw.getBytes(UTF8), recoveryKey(code.toString(), answer), random(16)));
            save();
            writeAtomic(recovery, w.toBytes());
            return code.toString();
        }
        public String question() throws IOException { return new Reader(readAll(new FileInputStream(recovery))).str(); }
        public void recover(String code, String answer) throws Exception {
            Reader r = new Reader(readAll(new FileInputStream(recovery))); r.str();
            unlock(new String(decrypt(r.bytes(), recoveryKey(code, answer)), UTF8));
        }
    }

    // ---------- Sync-Client ----------
    public interface Merger { byte[] mergeAndExport(byte[] serverDb) throws Exception; }

    static byte[] http(String url, String method, String auth, byte[] body) throws Exception {
        HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection(Proxy.NO_PROXY);
        c.setConnectTimeout(8000); c.setReadTimeout(120000); c.setUseCaches(false);
        c.setRequestMethod(method);
        if (auth != null) c.setRequestProperty("X-Auth", auth);
        try {
            if (body != null) {
                c.setDoOutput(true); c.setFixedLengthStreamingMode(body.length);
                OutputStream o = c.getOutputStream(); o.write(body); o.close();
            }
            int code = c.getResponseCode();
            if (code == 403) throw new IOException("Die Passwörter auf PC und Handy stimmen nicht überein.");
            if (code != 200) throw new IOException("PC meldet Fehler " + code);
            return readAll(c.getInputStream());
        } finally { c.disconnect(); }
    }
    static String proof(String password, byte[] salt, byte[] nonce, String method) throws Exception {
        Writer w = new Writer(); w.str(method); w.raw(nonce);
        return hex(hmac(subKey(master(password, salt, ITER), "auth"), w.toBytes()));
    }
    public static void sync(String hostPort, String password, Merger merger) throws Exception {
        String base = "http://" + hostPort;
        byte[] hello = http(base + "/hello", "GET", null, null);
        if (hello.length != 32) throw new IOException("Das ist kein Moonvault-Server.");
        byte[] salt = Arrays.copyOf(hello, 16), nonce = Arrays.copyOfRange(hello, 16, 32);
        Reader r = new Reader(decrypt(http(base + "/vault", "GET", proof(password, salt, nonce, "GET"), null), password));
        if (!r.str().equals("server") || !Arrays.equals(r.raw(16), nonce)) throw new IOException("Falsche Sitzung.");
        byte[] merged = merger.mergeAndExport(unpack(r.raw(r.d.length - r.p)));
        Writer w = new Writer(); w.str("client"); w.raw(nonce); w.raw(pack(merged));
        http(base + "/vault", "POST", proof(password, salt, nonce, "POST"), encrypt(w.toBytes(), password, salt));
    }
}
