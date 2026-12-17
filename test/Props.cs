// Zufallstests (fester Seed, reproduzierbar)
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using Moonvault;
class P {
  static Random R; static int fails;
  static void Report(string name, string err) { if (err == null) Console.WriteLine("OK    " + name); else { Console.WriteLine("FAIL  " + name + " -> " + err); fails++; } }
  static string Pick(params string[] a) { return a[R.Next(a.Length)]; }
  static string RandText() { var s = new StringBuilder(); int n = R.Next(25);
    for (int i = 0; i < n; i++) s.Append(Pick("a","B"," ","\n","@","/","Anna","@Anna","@anna müller","ß","İ","😀","```","```kopieren","\n```\n","\n```kopieren\n","_","-",".","1")); return s.ToString(); }
  static Db Clone(Db d) { return Db.Deserialize(d.Serialize()); }
  static string State(Db d) {
    var l = d.Docs.Select(x => x.Id + ":" + x.Current.Id + ":" + x.Current.Hash + ":" + string.Join(",", x.History.Select(h => h.Id).OrderBy(h => h, StringComparer.Ordinal).ToArray())).OrderBy(x => x, StringComparer.Ordinal);
    var p = d.People.Select(x => x.Name.ToLowerInvariant() + x.Deleted).OrderBy(x => x, StringComparer.Ordinal);
    return string.Join("\n", l.Concat(p).ToArray()); }
  static void Op(Db d, string dev) {
    var live = d.Docs.Where(x => !x.Current.Deleted).ToList(); int k = R.Next(7);
    if (k == 0 || live.Count == 0) { d.Create(Pick("A","B","C"), RandText(), dev); return; }
    var doc = live[R.Next(live.Count)]; var v = doc.Current.Edit(dev);
    if (k == 1) v.Text = RandText();
    else if (k == 2) v.Deleted = true;
    else if (k == 3) v.Name = d.FreeName(Pick("A","B","C","D"));
    else if (k == 4) { if (doc.History.Count > 0) { var o = doc.History[R.Next(doc.History.Count)]; v = o.Edit(dev); v.Deleted = false; v.Time = Math.Max(Db.Now(), doc.Current.Time + 1); v.Name = d.FindByName(v.Name) == null || d.FindByName(v.Name) == doc ? v.Name : d.FreeName(v.Name); } }
    else if (k == 5) { d.SetPerson(Pick("Anna","Tom","Anna Müller"), R.Next(2) == 0); return; }
    else v.Images["i" + R.Next(3)] = d.AddBlob(new byte[] { (byte)R.Next(5) });
    doc.Commit(v); }
  // wie der echte Ablauf: Handy mischt PC-Stand, PC mischt Ergebnis
  static void Sync(Db pc, Db phone) { phone.Merge(Clone(pc)); pc.Merge(Clone(phone)); }
  static int Main(string[] a) {
    string err = null;
    for (int seed = 0; seed < 3000 && err == null; seed++) {
      R = new Random(seed); var pc = new Db(); var ph = new Db();
      var texts = new List<string>();
      for (int round = 0; round < 5 && err == null; round++) {
        for (int i = R.Next(8); i > 0; i--) { if (R.Next(2) == 0) Op(pc, "PC"); else Op(ph, "Handy"); }
        var before = pc.Docs.Concat(ph.Docs).SelectMany(x => x.History.Concat(new[] { x.Current })).Select(v => v.Id).Distinct().ToList();
        Sync(pc, ph);
        if (State(pc) != State(ph)) err = "Geräte verschieden, Seed " + seed;
        var after = new HashSet<string>(pc.Docs.SelectMany(x => x.History.Concat(new[] { x.Current })).Select(v => v.Id));
        if (err == null && before.Any(x => !after.Contains(x))) err = "Version verloren, Seed " + seed;
        if (err == null && pc.Docs.Any(d => d.History.Concat(new[]{d.Current}).Any(v => v.Images.Values.Any(h => !pc.Blobs.ContainsKey(h))))) err = "Bild fehlt, Seed " + seed;
        var s = State(pc); Sync(pc, ph); if (err == null && (State(pc) != s || State(ph) != s)) err = "2. Sync ändert etwas, Seed " + seed;
      }
    }
    Report("Merge: 3000 Zufallsverläufe (gleich, nichts verloren, idempotent)", err);

    err = null; R = new Random(7);
    var seedDb = new Db(); for (int i = 0; i < 40; i++) Op(seedDb, "PC"); var good = seedDb.Serialize();
    for (int i = 0; i < 20000 && err == null; i++) {
      var b = (byte[])good.Clone();
      if (i % 2 == 0) Array.Resize(ref b, R.Next(b.Length)); else for (int j = R.Next(1, 6); j > 0; j--) b[R.Next(b.Length)] ^= (byte)R.Next(1, 256);
      try { Db.Deserialize(b); } catch (IOException) { } catch (InvalidDataException) { } catch (ArgumentException e) { err = e.GetType().Name; } catch (Exception e) { err = e.GetType().Name; }
    }
    Report("Parser: 20000 beschädigte Datensätze ergeben nur saubere Fehler", err);

    err = null; R = new Random(3);
    var blob = Crypto.Encrypt(Encoding.UTF8.GetBytes("hallo welt"), "passwort123", new byte[16]);
    for (int i = 0; i < blob.Length && err == null; i++) {
      var b = (byte[])blob.Clone(); b[i] ^= 1;
      if (i >= 4 && i < 24) continue; // Iterationen/Salt: eigener Fall unten
      try { Crypto.Decrypt(b, "passwort123"); err = "Bit an Position " + i + " unbemerkt"; } catch (WrongPasswordException) { } catch (InvalidDataException) { }
    }
    for (int i = 4; i < 24 && err == null; i += 7) { var b = (byte[])blob.Clone(); b[i] ^= 1; try { Crypto.Decrypt(b, "passwort123"); err = "Kopf " + i; } catch (WrongPasswordException) { } catch (InvalidDataException) { } }
    Report("Krypto: jede Bit-Änderung wird erkannt", err);

    err = null; R = new Random(11);
    for (int i = 0; i < 20000 && err == null; i++) {
      string t = "x\n```kopieren\n\n```\n" + RandText(), v = RandText();
      int n = CopyFields.Find(t).Count; var r = CopyFields.Replace(t, 0, v);
      var want = string.Join("\n", v.Split('\n').Select(l => l == "```" ? " ```" : l).ToArray());
      if (CopyFields.Find(r)[0] != want || CopyFields.Find(r).Count != n) err = "bei Wert " + v.Replace("\n", "\\n");
    }
    Report("Kopierfelder: 20000 Zufallswerte bleiben unverändert erhalten", err);

    // Vektoren für den Vergleich mit Java
    R = new Random(23); var w = new Writer(); w.Int(3000);
    var people = new Db(); foreach (var n in new[] { "Anna", "Anna Müller", "ß", "İ" }) people.SetPerson(n, false);
    for (int i = 0; i < 3000; i++) {
      string x = RandText(), y = RandText(); w.Str(x); w.Str(y);
      w.Str(string.Join("|", x.Split('\n').SelectMany(l => people.MentionsIn(l)).ToArray()));
      w.Str(string.Join("|", CopyFields.Find(x).ToArray()));
      w.Str(CopyFields.Find(x).Count > 0 ? CopyFields.Replace(x, 0, y) : "");
      w.Str(Diff.Lines(x, y));
    }
    foreach (var n in people.People) n.Time = 5;
    w.Bytes(people.Serialize()); w.Bytes(seedDb.Serialize());
    w.Str(string.Join(",", seedDb.Docs.Select(d => d.Current.Hash).ToArray()));
    File.WriteAllBytes(a[0], w.ToArray());
    return fails;
  }
}
