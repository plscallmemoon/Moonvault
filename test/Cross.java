import de.moonvault.Core; import java.io.*; import java.nio.file.*; import java.util.*;
public class Cross {
  static String join(List<String> l) { StringBuilder s = new StringBuilder(); for (int i = 0; i < l.size(); i++) { if (i > 0) s.append('|'); s.append(l.get(i)); } return s.toString(); }
  public static void main(String[] a) throws Exception {
    byte[] data = Files.readAllBytes(Paths.get(a[0])); Core.Reader r = new Core.Reader(data); int n = r.num();
    List<String[]> cases = new ArrayList<String[]>();
    for (int i = 0; i < n; i++) cases.add(new String[]{r.str(), r.str(), r.str(), r.str(), r.str(), r.str()});
    Core.Db people = Core.Db.deserialize(r.bytes()); byte[] raw = r.bytes(); Core.Db db = Core.Db.deserialize(raw); String hashes = r.str();
    int[] bad = new int[4]; String[] ex = new String[4];
    for (String[] c : cases) {
      List<String> m = new ArrayList<String>(); for (String l : c[0].split("\n", -1)) m.addAll(people.mentionsIn(l));
      String[] got = { join(m), join(Core.copyFields(c[0])), Core.copyFields(c[0]).size() > 0 ? Core.replaceField(c[0], 0, c[1]) : "", Core.diff(c[0], c[1]) };
      for (int k = 0; k < 4; k++) if (!got[k].equals(c[k + 2])) { bad[k]++; if (ex[k] == null) ex[k] = ("Text=" + c[0] + " C#=" + c[k+2] + " Java=" + got[k]).replace("\n", "\\n"); }
    }
    String[] names = {"@-Erkennung", "Kopierfelder lesen", "Kopierfelder schreiben", "Zeilenvergleich"}; int fail = 0;
    for (int k = 0; k < 4; k++) { System.out.println((bad[k] == 0 ? "OK    " : "FAIL  ") + "C# = Java: " + names[k] + " (3000 Fälle)" + (bad[k] > 0 ? " " + bad[k] + " Abweichungen, z. B. " + ex[k] : "")); fail += bad[k] > 0 ? 1 : 0; }
    List<String> h = new ArrayList<String>(); for (Core.Doc d : db.docs) h.add(d.current.hash());
    StringBuilder s = new StringBuilder(); for (String x : h) s.append(s.length() > 0 ? "," : "").append(x);
    boolean same = s.toString().equals(hashes) && db.serialize().length == raw.length;
    System.out.println((same ? "OK    " : "FAIL  ") + "C# = Java: Hashes und Datenformat");
    Random rnd = new Random(7); String err = null;
    for (int i = 0; i < 20000 && err == null; i++) {
      byte[] b = raw.clone();
      if (i % 2 == 0) b = Arrays.copyOf(b, rnd.nextInt(b.length)); else for (int j = 1 + rnd.nextInt(5); j > 0; j--) b[rnd.nextInt(b.length)] ^= 1 + rnd.nextInt(255);
      try { Core.Db.deserialize(b); } catch (IOException e) { } catch (Throwable e) { err = e.toString(); }
    }
    System.out.println((err == null ? "OK    " : "FAIL  ") + "Java-Parser: 20000 beschädigte Datensätze" + (err == null ? "" : " " + err));
    System.exit(fail + (same ? 0 : 1) + (err == null ? 0 : 1));
  }
}
