using System; using System.IO; using System.Linq; using System.Threading; using Moonvault;
class T {
  static void Check(bool b, string m) { Console.WriteLine((b ? "OK   " : "FAIL ") + m); if (!b) Environment.Exit(1); }
  static int Main(string[] a) {
    var dir = a[0];
    var v = new Vault(dir); var code = v.SetPassword("geheim-Pässwort1", "Erstes Haustier?", "Bello  Wuff");
    var db = v.Db;
    db.SetPerson("Anna Müller", false);
    db.Create("Gemeinsam", "PC-Text\n@Anna Müller und @Tom, mail a@b.de", "PC");
    var d = db.Create("NurPC", "```kopieren\nIBAN\n```", "PC");
    d.Current.Images["x.png"] = db.AddBlob(new byte[]{1,2,3});
    v.Save(); v.Lock();
    bool wrong=false; try { v.Unlock("falsch123"); } catch (WrongPasswordException) { wrong=true; } Check(wrong, "falsches Passwort abgelehnt");
    wrong=false; try { v.Recover(code, "Katze"); } catch (WrongPasswordException) { wrong=true; } Check(wrong, "Rettung mit falscher Antwort abgelehnt");
    v.Recover(code.ToLower(), "  bello wuff "); Check(v.Password=="geheim-Pässwort1", "Rettung mit Code + Antwort");
    var idx=v.Db.MentionIndex(); Check(idx.Count==2 && idx["Anna Müller"].Count==1 && idx["Tom"].Count==1, "@-Index");
    Check(CopyFields.Find("a\n```kopieren\nx\ny\n```")[0]=="x\ny" && CopyFields.Replace("```kopieren\n```",0,"neu")=="```kopieren\nneu\n```", "Kopierfelder");
    var done = new ManualResetEvent(false); bool ok=false;
    var s = new SyncServer(v.Password, () => v.Db.Serialize(), b => { var r = v.Db.Merge(Db.Deserialize(b)); v.Save(); return r.ToString(); }, (o, m) => { ok=o; Console.WriteLine(m); done.Set(); });
    s.Start(8765); File.WriteAllText(Path.Combine(dir,"ready"),"1");
    Check(done.WaitOne(90000) && ok, "Server: Sync fertig");
    var g=v.Db.FindByName("Gemeinsam");
    Check(v.Db.Docs.Count==3 && v.Db.FindByName("NurHandy")!=null, "PC hat Handy-Datei");
    Check(g.Current.Text=="Handy-Text neuer" && g.History.Any(h=>h.Text.StartsWith("PC-Text")), "neuere Fassung gewinnt, alte im Verlauf");
    Thread.Sleep(300);
    bool closed=false; try { new System.Net.Sockets.TcpClient("127.0.0.1",8765); } catch { closed=true; } Check(closed, "Server ist nach Übertragung aus");
    File.WriteAllLines(Path.Combine(dir,"pc.txt"), v.Db.Docs.Select(x=>x.Id+" "+x.Current.Hash+" "+x.History.Count).OrderBy(x=>x,StringComparer.Ordinal));
    return 0;
  }
}
