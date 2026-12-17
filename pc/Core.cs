// Moonvault – Kernlogik (Krypto, Datenmodell, Verlauf, @, Kopierfelder, Sync)
// Das Datenformat ist identisch mit android/src/de/moonvault/Core.java
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Moonvault
{
    public class WrongPasswordException : Exception
    {
        public WrongPasswordException() : base("Falsches Passwort oder beschädigte Daten.") { }
    }

    // AES-256-CBC + HMAC-SHA256 (Encrypt-then-MAC), Schlüssel aus dem Passwort per PBKDF2
    public static class Crypto
    {
        public const int Iterations = 200000;
        static readonly Dictionary<string, byte[]> cache = new Dictionary<string, byte[]>();

        public static byte[] Random(int n)
        {
            var b = new byte[n];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return b;
        }
        public static byte[] Hmac(byte[] key, byte[] data)
        {
            using (var h = new HMACSHA256(key)) return h.ComputeHash(data);
        }
        public static string Hex(byte[] b)
        {
            var s = new StringBuilder();
            foreach (var x in b) s.Append(x.ToString("x2"));
            return s.ToString();
        }
        public static string Sha(byte[] d)
        {
            using (var s = SHA256.Create()) return Hex(s.ComputeHash(d));
        }
        public static byte[] Master(string password, byte[] salt, int iter)
        {
            byte[] pw = Encoding.UTF8.GetBytes(password.Normalize(NormalizationForm.FormC));
            string id = Sha(pw) + Hex(salt) + iter;
            lock (cache)
            {
                byte[] hit;
                if (cache.TryGetValue(id, out hit)) return hit;
            }
            var first = new byte[salt.Length + 4];
            Array.Copy(salt, first, salt.Length);
            first[first.Length - 1] = 1;
            byte[] result;
            using (var h = new HMACSHA256(pw))
            {
                byte[] u = h.ComputeHash(first);
                result = (byte[])u.Clone();
                for (int i = 1; i < iter; i++)
                {
                    u = h.ComputeHash(u);
                    for (int j = 0; j < 32; j++) result[j] ^= u[j];
                }
            }
            lock (cache) cache[id] = result;
            return result;
        }
        public static void Forget() { lock (cache) cache.Clear(); }
        public static byte[] SubKey(byte[] master, string label) { return Hmac(master, Encoding.UTF8.GetBytes(label)); }

        public static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int d = 0;
            for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i];
            return d == 0;
        }

        static Aes NewAes(byte[] key, byte[] iv)
        {
            var a = Aes.Create();
            a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7; a.Key = key; a.IV = iv;
            return a;
        }

        // Aufbau: "NSV1" | Iterationen(4) | Salt(16) | IV(16) | Chiffrat | HMAC(32)
        public static byte[] Encrypt(byte[] plain, string password, byte[] salt)
        {
            byte[] m = Master(password, salt, Iterations), iv = Random(16), enc;
            using (var a = NewAes(SubKey(m, "enc"), iv))
            using (var t = a.CreateEncryptor()) enc = t.TransformFinalBlock(plain, 0, plain.Length);
            var w = new Writer();
            w.Raw(Encoding.ASCII.GetBytes("NSV1")); w.Int(Iterations); w.Raw(salt); w.Raw(iv); w.Raw(enc);
            byte[] body = w.ToArray();
            w.Raw(Hmac(SubKey(m, "mac"), body));
            return w.ToArray();
        }
        public static byte[] Decrypt(byte[] blob, string password)
        {
            if (blob.Length < 4 + 4 + 16 + 16 + 16 + 32 || Encoding.ASCII.GetString(blob, 0, 4) != "NSV1")
                throw new InvalidDataException("Keine Moonvault-Datei.");
            var r = new Reader(blob); r.Raw(4);
            int iter = r.Int();
            if (iter != Iterations) throw new InvalidDataException("Unbekannte Dateiversion.");
            byte[] salt = r.Raw(16), iv = r.Raw(16);
            byte[] m = Master(password, salt, iter);
            var body = new byte[blob.Length - 32]; Array.Copy(blob, body, body.Length);
            var mac = new byte[32]; Array.Copy(blob, body.Length, mac, 0, 32);
            if (!Same(mac, Hmac(SubKey(m, "mac"), body))) throw new WrongPasswordException();
            using (var a = NewAes(SubKey(m, "enc"), iv))
            using (var t = a.CreateDecryptor()) return t.TransformFinalBlock(body, 40, body.Length - 40);
        }
    }

    // Vor dem Verschlüsseln komprimieren (schneller, kleiner). Alte, unkomprimierte Daten bleiben lesbar.
    public static class Zip
    {
        public static byte[] Pack(byte[] data)
        {
            var o = new MemoryStream();
            using (var z = new GZipStream(o, CompressionLevel.Fastest, true)) z.Write(data, 0, data.Length);
            return o.ToArray();
        }
        public static byte[] Unpack(byte[] data)
        {
            if (data.Length < 2 || data[0] != 0x1f || data[1] != 0x8b) return data;
            var o = new MemoryStream();
            using (var z = new GZipStream(new MemoryStream(data), CompressionMode.Decompress))
            {
                var buf = new byte[65536]; int n;
                while ((n = z.Read(buf, 0, buf.Length)) > 0)
                {
                    o.Write(buf, 0, n);
                    if (o.Length > 600 * 1024 * 1024) throw new InvalidDataException("Daten zu groß.");
                }
            }
            return o.ToArray();
        }
    }

    public class Writer
    {
        readonly MemoryStream s = new MemoryStream();
        public void Raw(byte[] b) { s.Write(b, 0, b.Length); }
        public void Int(int v) { Raw(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); }
        public void Long(long v) { Int((int)(v >> 32)); Int((int)v); }
        public void Bool(bool v) { s.WriteByte((byte)(v ? 1 : 0)); }
        public void Bytes(byte[] b) { Int(b.Length); Raw(b); }
        public void Str(string v) { Bytes(Encoding.UTF8.GetBytes(v)); }
        public byte[] ToArray() { return s.ToArray(); }
    }
    public class Reader
    {
        readonly byte[] d; int p;
        public Reader(byte[] data) { d = data; }
        public byte[] Raw(int n)
        {
            if (n < 0 || n > d.Length - p) throw new InvalidDataException("Daten unvollständig.");
            var r = new byte[n]; Array.Copy(d, p, r, 0, n); p += n; return r;
        }
        public int Int() { var b = Raw(4); return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3]; }
        public long Long() { long h = Int(); long l = (uint)Int(); return (h << 32) | l; }
        public bool Bool() { return Raw(1)[0] != 0; }
        public byte[] Bytes() { return Raw(Int()); }
        public string Str() { return Encoding.UTF8.GetString(Bytes()); }
    }

    public class DocVersion
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "", Text = "", Device = "";
        public long Time = Db.Now();
        public bool Deleted;
        public SortedDictionary<string, string> Images = new SortedDictionary<string, string>(StringComparer.Ordinal); // Name -> Blob-Hash

        // Inhalts-Hash: gleich bei gleichem Namen, Text, Status und Bildern
        public string Hash
        {
            get
            {
                var w = new Writer(); w.Str(Name); w.Str(Text); w.Bool(Deleted);
                foreach (var i in Images) { w.Str(i.Key); w.Str(i.Value); }
                return Crypto.Sha(w.ToArray());
            }
        }
        public DocVersion Edit(string device)
        {
            var v = new DocVersion { Name = Name, Text = Text, Device = device, Deleted = Deleted };
            foreach (var i in Images) v.Images[i.Key] = i.Value;
            v.Time = Math.Max(v.Time, Time + 1);
            return v;
        }
        public void Write(Writer w)
        {
            w.Str(Id); w.Str(Name); w.Str(Text); w.Long(Time); w.Str(Device); w.Bool(Deleted);
            w.Int(Images.Count);
            foreach (var i in Images) { w.Str(i.Key); w.Str(i.Value); }
        }
        public static DocVersion Read(Reader r)
        {
            var v = new DocVersion { Id = r.Str(), Name = r.Str(), Text = r.Str(), Time = r.Long(), Device = r.Str(), Deleted = r.Bool() };
            int n = r.Int();
            for (int i = 0; i < n; i++) { string k = r.Str(); v.Images[k] = r.Str(); }
            return v;
        }
    }

    public class Doc
    {
        public string Id = Guid.NewGuid().ToString("N");
        public DocVersion Current;
        public List<DocVersion> History = new List<DocVersion>();
        // Neue Version nur, wenn sich der Hash ändert
        public bool Commit(DocVersion v)
        {
            if (v.Hash == Current.Hash) return false;
            History.Add(Current); Current = v; return true;
        }
    }

    public class Person { public string Name; public long Time; public bool Deleted; }
    public class Mention { public Doc Doc; public int Line; public string Text; }
    public class MergeResult
    {
        public int Added, Updated, Conflicts;
        public override string ToString() { return Added + " neu, " + Updated + " aktualisiert, " + Conflicts + " Konflikt(e) (ältere Fassung liegt im Verlauf)"; }
    }

    public class Db
    {
        public List<Doc> Docs = new List<Doc>();
        public List<Person> People = new List<Person>();
        public Dictionary<string, byte[]> Blobs = new Dictionary<string, byte[]>();

        public static long Now() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds; }

        public byte[] Serialize()
        {
            var w = new Writer();
            w.Raw(Encoding.ASCII.GetBytes("NSDB")); w.Int(1);
            w.Int(Blobs.Count);
            foreach (var b in Blobs) { w.Str(b.Key); w.Bytes(b.Value); }
            w.Int(Docs.Count);
            foreach (var d in Docs)
            {
                w.Str(d.Id); d.Current.Write(w); w.Int(d.History.Count);
                foreach (var v in d.History) v.Write(w);
            }
            w.Int(People.Count);
            foreach (var p in People) { w.Str(p.Name); w.Long(p.Time); w.Bool(p.Deleted); }
            return w.ToArray();
        }
        public static Db Deserialize(byte[] data)
        {
            var r = new Reader(data);
            if (Encoding.ASCII.GetString(r.Raw(4)) != "NSDB" || r.Int() != 1) throw new InvalidDataException("Unbekanntes Format.");
            var db = new Db();
            int n = r.Int();
            for (int i = 0; i < n; i++) { string k = r.Str(); db.Blobs[k] = r.Bytes(); }
            n = r.Int();
            for (int i = 0; i < n; i++)
            {
                var d = new Doc { Id = r.Str(), Current = DocVersion.Read(r) };
                int m = r.Int();
                for (int j = 0; j < m; j++) d.History.Add(DocVersion.Read(r));
                db.Docs.Add(d);
            }
            n = r.Int();
            for (int i = 0; i < n; i++) db.People.Add(new Person { Name = r.Str(), Time = r.Long(), Deleted = r.Bool() });
            return db;
        }

        public string AddBlob(byte[] data) { string h = Crypto.Sha(data); Blobs[h] = data; return h; }

        public Doc FindByName(string name)
        {
            return Docs.Find(d => !d.Current.Deleted && string.Equals(d.Current.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        public string FreeName(string wanted)
        {
            string n = wanted;
            for (int i = 2; FindByName(n) != null; i++) n = wanted + " (" + i + ")";
            return n;
        }
        public Doc Create(string name, string text, string device)
        {
            var d = new Doc { Current = new DocVersion { Name = FreeName(name), Text = text, Device = device } };
            Docs.Add(d); return d;
        }
        // Import: gleicher Name = neue Version der vorhandenen Datei, alte bleibt im Verlauf
        public Doc Import(string name, string text, string device)
        {
            var d = FindByName(name);
            if (d == null) return Create(name, text, device);
            var v = d.Current.Edit(device); v.Text = text; d.Commit(v); return d;
        }

        public byte[] ExportPackage(Doc d)
        {
            var one = new Db();
            one.Docs.Add(new Doc { Id = d.Id, Current = d.Current });
            foreach (var h in d.Current.Images.Values) one.Blobs[h] = Blobs[h];
            return one.Serialize();
        }
        public Doc ImportPackage(byte[] data, string device)
        {
            var one = Deserialize(data);
            if (one.Docs.Count != 1) throw new InvalidDataException("Paket enthält kein Dokument.");
            var src = one.Docs[0].Current;
            foreach (var b in one.Blobs.Values) AddBlob(b);
            var d = Import(src.Name, src.Text, device);
            var v = d.Current.Edit(device);
            v.Images.Clear();
            foreach (var i in src.Images) v.Images[i.Key] = i.Value;
            d.Commit(v);
            return d;
        }

        public MergeResult Merge(Db other)
        {
            var res = new MergeResult();
            foreach (var b in other.Blobs) if (!Blobs.ContainsKey(b.Key) && Crypto.Sha(b.Value) == b.Key) Blobs[b.Key] = b.Value;
            var otherIds = new HashSet<string>();
            foreach (var d in other.Docs) otherIds.Add(d.Id);
            foreach (var r in other.Docs)
            {
                var l = Docs.Find(d => d.Id == r.Id);
                if (l == null && !r.Current.Deleted)
                {
                    // Unabhängig angelegte Dateien mit gleichem Namen zusammenführen
                    var same = FindByName(r.Current.Name);
                    if (same != null && !otherIds.Contains(same.Id))
                    {
                        l = same;
                        if (string.CompareOrdinal(r.Id, l.Id) < 0) l.Id = r.Id;
                    }
                }
                if (l == null)
                {
                    Docs.Add(new Doc { Id = r.Id, Current = r.Current, History = new List<DocVersion>(r.History) });
                    if (!r.Current.Deleted) res.Added++;
                    continue;
                }
                DocVersion a = l.Current, c = r.Current, win;
                if (a.Id == c.Id) win = a;
                else if (l.History.Exists(v => v.Id == c.Id)) win = a;
                else if (r.History.Exists(v => v.Id == a.Id)) win = c;
                else
                {
                    bool remoteNewer = c.Time > a.Time || (c.Time == a.Time && string.CompareOrdinal(c.Id, a.Id) > 0);
                    win = remoteNewer ? c : a;
                    if (a.Hash != c.Hash) res.Conflicts++;
                }
                if (win != a && win.Hash != a.Hash) res.Updated++;
                var all = new Dictionary<string, DocVersion>();
                foreach (var v in l.History) all[v.Id] = v;
                foreach (var v in r.History) all[v.Id] = v;
                all[a.Id] = a; all[c.Id] = c;
                all.Remove(win.Id);
                var hist = new List<DocVersion>(all.Values);
                hist.Sort((x, y) => x.Time != y.Time ? x.Time.CompareTo(y.Time) : string.CompareOrdinal(x.Id, y.Id));
                l.Current = win; l.History = hist;
            }
            foreach (var p in other.People)
            {
                var mine = People.Find(x => string.Equals(x.Name, p.Name, StringComparison.OrdinalIgnoreCase));
                if (mine == null) People.Add(new Person { Name = p.Name, Time = p.Time, Deleted = p.Deleted });
                else if (p.Time > mine.Time || (p.Time == mine.Time && p.Deleted)) { mine.Name = p.Name; mine.Time = p.Time; mine.Deleted = p.Deleted; }
            }
            return res;
        }

        // ---------- @-Personen ----------
        public static string CleanName(string n) { return Regex.Replace((n ?? "").Replace("@", ""), @"\s+", " ").Trim(); }

        public void SetPerson(string name, bool deleted)
        {
            name = CleanName(name);
            if (name.Length == 0) return;
            var p = People.Find(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (p == null) People.Add(new Person { Name = name, Time = Now(), Deleted = deleted });
            else { p.Deleted = deleted; p.Time = Math.Max(Now(), p.Time + 1); }
        }

        // Findet @Namen; bekannte Namen (auch mit Leerzeichen) haben Vorrang, E-Mail-Adressen zählen nicht
        public List<string> MentionsIn(string line) { return MentionsIn(line, KnownNames()); }
        List<string> KnownNames()
        {
            var known = new List<string>();
            foreach (var p in People) if (!p.Deleted) known.Add(p.Name);
            known.Sort((a, b) => b.Length - a.Length);
            return known;
        }
        static List<string> MentionsIn(string line, List<string> known)
        {
            var found = new List<string>();
            for (int i = line.IndexOf('@'); i >= 0; i = line.IndexOf('@', i + 1))
            {
                if (i > 0 && char.IsLetterOrDigit(line[i - 1])) continue;
                string hit = null;
                foreach (var k in known)
                {
                    int end = i + 1 + k.Length;
                    if (end <= line.Length && string.Compare(line, i + 1, k, 0, k.Length, StringComparison.OrdinalIgnoreCase) == 0
                        && (end == line.Length || !char.IsLetterOrDigit(line[end]))) { hit = k; break; }
                }
                if (hit == null)
                {
                    int e = i + 1;
                    while (e < line.Length && (char.IsLetterOrDigit(line[e]) || line[e] == '_' || line[e] == '-')) e++;
                    hit = line.Substring(i + 1, e - i - 1);
                }
                if (hit.Length > 0) found.Add(hit);
            }
            return found;
        }

        // Alle Personen mit allen Textstellen, über alle Dateien (aktuelle Versionen)
        public SortedDictionary<string, List<Mention>> MentionIndex()
        {
            var idx = new SortedDictionary<string, List<Mention>>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in People) if (!p.Deleted) idx[p.Name] = new List<Mention>();
            var known = KnownNames();
            foreach (var d in Docs)
            {
                if (d.Current.Deleted || d.Current.Text.IndexOf('@') < 0) continue;
                var lines = d.Current.Text.Replace("\r", "").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].IndexOf('@') < 0) continue;
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var name in MentionsIn(lines[i], known))
                    {
                        if (!seen.Add(name)) continue;
                        if (!idx.ContainsKey(name)) idx[name] = new List<Mention>();
                        idx[name].Add(new Mention { Doc = d, Line = i + 1, Text = lines[i].Trim() });
                    }
                }
            }
            return idx;
        }
    }

    // ---------- /-Befehl: Kopierfelder ----------
    public static class CopyFields
    {
        public const string Open = "```kopieren", Close = "```";

        static List<int[]> Ranges(string[] lines)
        {
            var r = new List<int[]>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != Open) continue;
                int j = i + 1;
                while (j < lines.Length && lines[j] != Close) j++;
                if (j >= lines.Length) break;
                r.Add(new[] { i, j }); i = j;
            }
            return r;
        }
        public static List<string> Find(string text)
        {
            var lines = text.Replace("\r", "").Split('\n');
            var res = new List<string>();
            foreach (var g in Ranges(lines)) res.Add(string.Join("\n", lines, g[0] + 1, g[1] - g[0] - 1));
            return res;
        }
        public static string Replace(string text, int index, string value)
        {
            var lines = text.Replace("\r", "").Split('\n');
            var g = Ranges(lines)[index];
            var o = new List<string>();
            for (int i = 0; i <= g[0]; i++) o.Add(lines[i]);
            if (value.Length > 0)
                foreach (var l in value.Replace("\r", "").Split('\n')) o.Add(l == Close ? " " + l : l);
            for (int i = g[1]; i < lines.Length; i++) o.Add(lines[i]);
            return string.Join("\n", o.ToArray());
        }
    }

    // ---------- Verlauf: Zeilenvergleich ----------
    public static class Diff
    {
        public static string Lines(string oldText, string newText)
        {
            var oa = oldText.Replace("\r", "").Split('\n');
            var ob = newText.Replace("\r", "").Split('\n');
            int head = 0, tail = 0, min = Math.Min(oa.Length, ob.Length);
            while (head < min && oa[head] == ob[head]) head++;
            while (tail < min - head && oa[oa.Length - 1 - tail] == ob[ob.Length - 1 - tail]) tail++;
            var a = new string[oa.Length - head - tail]; Array.Copy(oa, head, a, 0, a.Length);
            var b = new string[ob.Length - head - tail]; Array.Copy(ob, head, b, 0, b.Length);
            if ((long)a.Length * b.Length > 4000000) return "Zu viele Änderungen für den Zeilenvergleich.";
            var t = new int[a.Length + 1, b.Length + 1];
            for (int i = a.Length - 1; i >= 0; i--)
                for (int j = b.Length - 1; j >= 0; j--)
                    t[i, j] = a[i] == b[j] ? t[i + 1, j + 1] + 1 : Math.Max(t[i + 1, j], t[i, j + 1]);
            var s = new StringBuilder();
            for (int i = 0; i < head; i++) s.Append("   ").Append(oa[i]).Append('\n');
            int x = 0, y = 0;
            while (x < a.Length || y < b.Length)
            {
                if (x < a.Length && y < b.Length && a[x] == b[y]) { s.Append("   ").Append(a[x]).Append('\n'); x++; y++; }
                else if (x < a.Length && (y >= b.Length || t[x + 1, y] >= t[x, y + 1])) s.Append("-  ").Append(a[x++]).Append('\n');
                else s.Append("+  ").Append(b[y++]).Append('\n');
            }
            for (int i = oa.Length - tail; i < oa.Length; i++) s.Append("   ").Append(oa[i]).Append('\n');
            return s.ToString();
        }
    }

    // ---------- Tresor auf der Festplatte ----------
    public class Vault
    {
        public readonly string Dir;
        public Db Db;
        string password;
        byte[] salt;

        public Vault(string dir) { Dir = dir; Directory.CreateDirectory(dir); }
        string DataFile { get { return Path.Combine(Dir, "tresor.dat"); } }
        string RecoveryFile { get { return Path.Combine(Dir, "rettung.dat"); } }
        public bool Exists { get { return File.Exists(DataFile); } }
        public string Password { get { return password; } }

        public static void WriteAtomic(string path, byte[] data)
        {
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
            else File.Move(tmp, path);
        }
        public void Save() { WriteAtomic(DataFile, Crypto.Encrypt(Zip.Pack(Db.Serialize()), password, salt)); }

        public void Unlock(string pw)
        {
            byte[] blob = File.ReadAllBytes(DataFile);
            Db = Db.Deserialize(Zip.Unpack(Crypto.Decrypt(blob, pw)));
            password = pw;
            salt = new byte[16]; Array.Copy(blob, 8, salt, 0, 16);
        }
        public void Lock() { Db = null; password = null; Crypto.Forget(); }

        static string Normalize(string s) { return Regex.Replace(s.Trim().ToLowerInvariant(), @"\s+", " "); }
        static string RecoveryKey(string code, string answer)
        {
            return Regex.Replace(code.ToUpperInvariant(), "[^A-Z0-9]", "") + "\n" + Normalize(answer);
        }

        // Neues Passwort setzen: liefert einen neuen Wiederherstellungscode
        public string SetPassword(string pw, string question, string answer)
        {
            if (Db == null) Db = new Db();
            const string abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // 32 Zeichen
            byte[] rnd = Crypto.Random(24);
            var code = new StringBuilder();
            for (int i = 0; i < 24; i++) { if (i > 0 && i % 4 == 0) code.Append('-'); code.Append(abc[rnd[i] & 31]); }
            password = pw; salt = Crypto.Random(16);
            var rec = new Writer();
            rec.Str(question);
            rec.Bytes(Crypto.Encrypt(Encoding.UTF8.GetBytes(pw), RecoveryKey(code.ToString(), answer), Crypto.Random(16)));
            Save();
            WriteAtomic(RecoveryFile, rec.ToArray());
            // Sicherungskopien mit dem alten Passwort entfernen
            File.Delete(DataFile + ".bak"); File.Delete(RecoveryFile + ".bak");
            return code.ToString();
        }
        public string Question { get { return new Reader(File.ReadAllBytes(RecoveryFile)).Str(); } }

        // Rettung braucht BEIDES: Code und Antwort auf die Sicherheitsfrage
        public void Recover(string code, string answer)
        {
            var r = new Reader(File.ReadAllBytes(RecoveryFile)); r.Str();
            Unlock(Encoding.UTF8.GetString(Crypto.Decrypt(r.Bytes(), RecoveryKey(code, answer))));
        }
    }

    // ---------- Sync: kleiner HTTP-Server, läuft nur während einer Übertragung ----------
    public class SyncServer
    {
        public const int DefaultPort = 8765;
        const int MaxBody = 200 * 1024 * 1024;
        readonly string password;
        readonly Func<byte[]> export;
        readonly Func<byte[], string> import;
        readonly Action<bool, string> finished;
        readonly byte[] nonce = Crypto.Random(16), salt = Crypto.Random(16);
        TcpListener listener;
        volatile bool stopped;
        int failures, active;
        bool committed;
        DateTime deadline;
        readonly object gate = new object();
        const int MaxConnections = 32, HeaderSeconds = 10;

        // export/import werden aus dem Server-Thread aufgerufen
        public SyncServer(string password, Func<byte[]> export, Func<byte[], string> import, Action<bool, string> finished)
        {
            this.password = password; this.export = export; this.import = import; this.finished = finished;
        }
        public void Start(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            deadline = DateTime.UtcNow.AddMinutes(3);
            new Thread(Loop) { IsBackground = true }.Start();
        }
        public void Stop() { stopped = true; try { listener.Stop(); } catch { } }

        void Finish(bool ok, string msg)
        {
            lock (gate)
            {
                if (stopped) return;
                Stop();
            }
            finished(ok, msg);
        }
        void Loop()
        {
            while (!stopped)
            {
                try
                {
                    if (DateTime.UtcNow > deadline) { Finish(false, "Zeitüberschreitung – Server wurde beendet."); return; }
                    if (!listener.Pending()) { Thread.Sleep(100); continue; }
                    var c = listener.AcceptTcpClient();
                    if (Interlocked.Increment(ref active) > MaxConnections) { Interlocked.Decrement(ref active); c.Close(); continue; }
                    new Thread(() => Serve(c)) { IsBackground = true }.Start();
                }
                catch (Exception) { /* abgebrochene Verbindung: weiter warten */ }
            }
        }
        void Serve(TcpClient c)
        {
            try
            {
                using (c)
                {
                    c.ReceiveTimeout = HeaderSeconds * 1000; c.SendTimeout = 60000;
                    Handle(c, c.GetStream());
                }
            }
            catch (Exception) { /* abgebrochene oder zu langsame Verbindung */ }
            finally { Interlocked.Decrement(ref active); }
        }
        // limit: Zeitlimit für den ganzen Anfragekopf, nicht nur pro Byte
        static string ReadLine(Stream s, DateTime limit)
        {
            var b = new StringBuilder();
            int c;
            while ((c = s.ReadByte()) >= 0 && c != '\n')
            {
                if (c != '\r') b.Append((char)c);
                if (b.Length > 4096) throw new IOException("Zeile zu lang");
                if (DateTime.UtcNow > limit) throw new IOException("Anfrage zu langsam");
            }
            if (c < 0) throw new IOException("Verbindung beendet");
            return b.ToString();
        }
        static void Reply(Stream s, int status, byte[] body)
        {
            var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + (status == 200 ? " OK" : " Error")
                + "\r\nContent-Type: application/octet-stream\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
            s.Write(head, 0, head.Length); s.Write(body, 0, body.Length); s.Flush();
        }
        byte[] Proof(string label)
        {
            var w = new Writer(); w.Str(label); w.Raw(nonce);
            return Crypto.Hmac(Crypto.SubKey(Crypto.Master(password, salt, Crypto.Iterations), "auth"), w.ToArray());
        }
        void Handle(TcpClient c, Stream s)
        {
            var limit = DateTime.UtcNow.AddSeconds(HeaderSeconds);
            var first = ReadLine(s, limit).Split(' ');
            if (first.Length < 2) return;
            long length = 0; string auth = "";
            for (int i = 0; i < 64; i++)
            {
                string h = ReadLine(s, limit);
                if (h.Length == 0) break;
                int p = h.IndexOf(':'); if (p < 0) continue;
                string k = h.Substring(0, p).ToLowerInvariant(), v = h.Substring(p + 1).Trim();
                if (k == "content-length") long.TryParse(v, out length);
                if (k == "x-auth") auth = v;
            }
            string method = first[0], path = first[1];
            if (method == "GET" && path == "/hello")
            {
                var w = new Writer(); w.Raw(salt); w.Raw(nonce);
                Reply(s, 200, w.ToArray()); return;
            }
            bool isGet = method == "GET" && path == "/vault", isPost = method == "POST" && path == "/vault";
            if (!isGet && !isPost) { Reply(s, 404, new byte[0]); return; }
            if (!Crypto.Same(Encoding.ASCII.GetBytes(auth), Encoding.ASCII.GetBytes(Crypto.Hex(Proof(method)))))
            {
                Reply(s, 403, new byte[0]);
                if (Interlocked.Increment(ref failures) >= 3) Finish(false, "3x falsches Passwort – Server wurde beendet.");
                return;
            }
            deadline = DateTime.UtcNow.AddMinutes(3);
            if (isGet)
            {
                // Sitzungs-Nonce steht im verschlüsselten Teil: alte Mitschnitte sind wertlos
                var w = new Writer(); w.Str("server"); w.Raw(nonce); w.Raw(Zip.Pack(export()));
                Reply(s, 200, Crypto.Encrypt(w.ToArray(), password, salt)); return;
            }
            if (length <= 0 || length > MaxBody) { Reply(s, 413, new byte[0]); return; }
            c.ReceiveTimeout = 30000;
            var body = new byte[(int)length];
            for (int got = 0; got < body.Length; )
            {
                int n = s.Read(body, got, body.Length - got);
                if (n <= 0) throw new IOException("Upload unvollständig");
                got += n;
            }
            string summary;
            lock (gate)
            {
                if (stopped || committed) return;
                committed = true;
            }
            try
            {
                var plain = Crypto.Decrypt(body, password);
                var r = new Reader(plain);
                if (r.Str() != "client" || !Crypto.Same(r.Raw(16), nonce)) throw new InvalidDataException("Falsche Sitzung");
                var rest = new byte[plain.Length - 26]; // 4 + "client"(6) + Nonce(16)
                Array.Copy(plain, 26, rest, 0, rest.Length);
                summary = import(Zip.Unpack(rest));
            }
            catch (Exception e) { Reply(s, 400, new byte[0]); Finish(false, "Sync fehlgeschlagen: " + e.Message); return; }
            try { Reply(s, 200, Encoding.ASCII.GetBytes("OK")); }
            finally { Finish(true, "Sync abgeschlossen: " + summary); }
        }
    }
}
