// Startet den echten SyncServer aus Moonvault.exe ohne Oberfläche
using System; using System.IO; using System.Linq; using System.Threading; using Moonvault;
class H {
  static int Main(string[] a) {
    var v = new Vault(a[0]); v.SetPassword(a[2], "q", "a");
    v.Db.Create("Geheim", "KLARTEXTMARKER-4711 @Anna", "PC");
    var done = new ManualResetEvent(false);
    var s = new SyncServer(v.Password, () => v.Db.Serialize(), b => { var r = v.Db.Merge(Db.Deserialize(b)); v.Save(); return r.ToString(); },
      (ok, m) => { Console.WriteLine("DONE " + ok + " " + m + " docs=" + v.Db.Docs.Count); Console.Out.Flush(); done.Set(); });
    s.Start(int.Parse(a[1])); Console.WriteLine("READY"); Console.Out.Flush();
    return done.WaitOne(240000) ? 0 : 1;
  }
}
