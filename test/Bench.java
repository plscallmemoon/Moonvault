import de.moonvault.Core; import java.util.*;
public class Bench {
  interface A { void run() throws Exception; }
  static void m(String n, int reps, A a) throws Exception { for (int i = 0; i < 3; i++) a.run(); long t = System.nanoTime(); for (int i = 0; i < reps; i++) a.run(); System.out.printf("%-44s%10.2f ms%n", n, (System.nanoTime() - t) / 1e6 / reps); }
  static String words(Random r) { StringBuilder s = new StringBuilder(); for (int w = 0; w < 8; w++) { for (int c = 2 + r.nextInt(8); c > 0; c--) s.append((char)('a' + r.nextInt(26))); s.append(' '); } return s.append('\n').toString(); }
  public static void main(String[] x) throws Exception {
    Random r = new Random(1); final Core.Db db = new Core.Db();
    for (int i = 0; i < 12; i++) db.setPerson("Person" + i, false);
    for (int d = 0; d < 500; d++) {
      StringBuilder sb = new StringBuilder(); for (int l = 0; l < 100; l++) sb.append(l % 10 == 0 ? "Treffen mit @Person" + r.nextInt(12) + " am Montag\n" : words(r));
      Core.Doc doc = db.create("Datei " + d, sb.toString(), "PC");
      for (int v = 0; v < 20; v++) { Core.Version n = doc.current.edit("PC"); n.text = sb + "Version " + v; doc.commit(n); }
    }
    for (int i = 0; i < 20; i++) { byte[] b = new byte[1 << 20]; r.nextBytes(b); db.docs.get(i).current.images.put("b.png", db.addBlob(b)); }
    final byte[] plain = db.serialize(), salt = new byte[16];
    m("Schlüssel ableiten (PBKDF2, ohne Cache)", 3, new A() { public void run() throws Exception { Core.forget(); Core.master("passwort123", salt, Core.ITER); } });
    m("Serialisieren", 5, new A() { public void run() { db.serialize(); } });
    m("Verschlüsseln", 5, new A() { public void run() throws Exception { Core.encrypt(plain, "passwort123", salt); } });
    final Core.Db other = Core.Db.deserialize(plain);
    m("Zusammenführen beim Sync (500 Dateien)", 3, new A() { public void run() { db.merge(other); } });
    m("@-Index (bisher bei JEDEM Tastendruck nach @)", 5, new A() { public void run() { db.mentionIndex(); } });
  }
}
