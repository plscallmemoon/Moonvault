import de.moonvault.Core;
import java.io.*; import java.util.*;
public class Client {
  static void check(boolean b, String m) { System.out.println((b ? "OK   " : "FAIL ") + m); if (!b) System.exit(1); }
  public static void main(String[] a) throws Exception {
    final Core.Vault v = new Core.Vault(new File(a[0]));
    v.setPassword("geheim-Pässwort1", "q", "a");
    while (!new File(a[1], "ready").exists()) Thread.sleep(100);
    Thread.sleep(50);
    v.db.create("Gemeinsam", "Handy-Text neuer", "Handy");
    v.db.create("NurHandy", "hallo @Tom 😀", "Handy");
    try { Core.sync("127.0.0.1:8765", "falsches-pw", null); check(false, "falsches PW"); }
    catch (IOException e) { check(e.getMessage().contains("stimmen nicht"), "Java: falsches Passwort abgelehnt"); }
    Core.sync("127.0.0.1:8765", v.password(), new Core.Merger() { public byte[] mergeAndExport(byte[] s) throws Exception {
      System.out.println("Handy: " + v.db.merge(Core.Db.deserialize(s))); v.save(); return v.db.serialize(); } });
    check(v.db.docs.size()==3 && v.db.mentionIndex().get("Anna Müller").size()==0 , "Merge-Ergebnis (PC-Fassung liegt im Verlauf)");
    check(v.db.blobs.size()==1, "Bild übertragen");
    List<String> l = new ArrayList<String>(); for (Core.Doc d : v.db.docs) l.add(d.id+" "+d.current.hash()+" "+d.history.size());
    Collections.sort(l); PrintWriter p = new PrintWriter(a[0]+"/handy.txt"); for (String x : l) p.println(x); p.close();
  }
}
