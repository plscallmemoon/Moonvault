using System; using System.Diagnostics; using System.IO; using System.Linq; using System.Text; using Moonvault;
class B {
  static void M(string n, int reps, Action a) { a(); var w = Stopwatch.StartNew(); for (int i = 0; i < reps; i++) a(); Console.WriteLine("{0,-44}{1,10:F2} ms", n, w.Elapsed.TotalMilliseconds / reps); }
  static string Words(Random r) { var s = new StringBuilder(); for (int w = 0; w < 8; w++) { for (int c = 2 + r.Next(8); c > 0; c--) s.Append((char)('a' + r.Next(26))); s.Append(' '); } return s.Append('\n').ToString(); }
  public static Db Big() {
    var r = new Random(1); var db = new Db();
    for (int i = 0; i < 12; i++) db.SetPerson("Person" + i, false);
    for (int d = 0; d < 500; d++) {
      var sb = new StringBuilder(); for (int l = 0; l < 100; l++) sb.Append(l % 10 == 0 ? "Treffen mit @Person" + r.Next(12) + " am Montag\n" : Words(r));
      var doc = new Doc { Current = new DocVersion { Name = "Datei " + d, Text = sb.ToString() } }; db.Docs.Add(doc);
      for (int v = 0; v < 20; v++) { var n = doc.Current.Edit("PC"); n.Text = sb + "Version " + v; doc.Commit(n); }
    }
    for (int i = 0; i < 20; i++) { var b = new byte[1 << 20]; r.NextBytes(b); db.Docs[i].Current.Images["b.png"] = db.AddBlob(b); }
    return db;
  }
  static void Main() {
    var db = Big(); var plain = db.Serialize(); var salt = new byte[16];
    Console.WriteLine("Tresorgröße: " + plain.Length / 1048576 + " MB");
    M("Schlüssel ableiten (PBKDF2, ohne Cache)", 3, () => { Crypto.Forget(); Crypto.Master("passwort123", salt, Crypto.Iterations); });
    byte[] enc = null;
    M("Serialisieren", 5, () => db.Serialize());
    M("Komprimieren", 3, () => Zip.Pack(plain));
    Console.WriteLine("Gespeicherte Größe: " + Zip.Pack(plain).Length / 1048576 + " MB");
    M("Verschlüsseln", 5, () => enc = Crypto.Encrypt(plain, "passwort123", salt));
    var v = new Vault(Path.Combine(Path.GetTempPath(), "bench" + Guid.NewGuid())); v.SetPassword("passwort123", "q", "a"); v.Db = db;
    M("Speichern (bei jedem Dateiwechsel)", 5, () => v.Save());
    M("Entsperren (ohne Schlüssel-Cache)", 3, () => { Crypto.Forget(); v.Unlock("passwort123"); });
    v.Db = db;
    var other = Db.Deserialize(plain);
    M("Zusammenführen beim Sync (500 Dateien)", 3, () => db.Merge(other));
    M("@-Index (bisher bei JEDEM Tastendruck nach @)", 5, () => db.MentionIndex());
    var text = db.Docs[0].Current.Text;
    M("Kopierfeld-Prüfung (jeder Tastendruck)", 200, () => CopyFields.Find(text));
    var big = string.Join("\n", Enumerable.Range(0, 1900).Select(i => "Zeile " + i).ToArray());
    M("Zeilenvergleich 1900 Zeilen, 1 Änderung", 3, () => Diff.Lines(big, big.Replace("Zeile 900\n", "neu\n")));
  }
}
