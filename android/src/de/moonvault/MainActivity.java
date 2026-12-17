package de.moonvault;

import android.app.*;
import android.content.*;
import android.database.Cursor;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.*;
import android.provider.OpenableColumns;
import android.text.*;
import android.view.*;
import android.view.inputmethod.EditorInfo;
import android.widget.*;
import java.io.*;
import java.text.SimpleDateFormat;
import java.util.*;

public class MainActivity extends Activity {
    // statisch, damit ein Neuaufbau (z. B. Design-Wechsel) nicht sperrt
    static Core.Vault vault;

    static final int IMPORT_TXT = 1, IMPORT_PACKAGE = 2, ADD_IMAGE = 3, EXPORT_TXT = 4, EXPORT_PACKAGE = 5;
    static final long LOCK_AFTER_MS = 2 * 60 * 1000;

    interface Task { Object run() throws Exception; }
    interface Done { void ok(Object result) throws Exception; }
    interface Action { void run() throws Exception; }
    interface Values { boolean ok(String[] v) throws Exception; }

    boolean dark, showTrash, busy;
    String screen = "", pendingDoc, query = "";
    byte[] pendingExport;
    long stoppedAt;
    int fails;
    Core.Doc doc;
    EditText editor;
    LinearLayout suggestions, extras;
    String fieldState;
    List<String> nameCache;
    int namesAt = -1;
    boolean updating;

    int back() { return dark ? 0xFF121212 : 0xFFFFFFFF; }
    int surface() { return dark ? 0xFF1E1E1E : 0xFFF5F5F5; }
    int fg() { return dark ? 0xFFEEEEEE : 0xFF111111; }
    int line() { return dark ? 0xFF3C3C3C : 0xFFD6D6D6; }
    int dp(int v) { return (int) (v * getResources().getDisplayMetrics().density + 0.5f); }

    @Override protected void onCreate(Bundle state) {
        dark = getPreferences(0).getBoolean("dark", false);
        setTheme(dark ? android.R.style.Theme_Material_NoActionBar : android.R.style.Theme_Material_Light_NoActionBar);
        super.onCreate(state);
        getWindow().setStatusBarColor(0xFF000000);
        getWindow().setNavigationBarColor(0xFF000000);
        if (vault == null) vault = new Core.Vault(getFilesDir());
        if (vault.db != null) showList(); else showStart();
    }
    @Override protected void onPause() {
        super.onPause();
        guard(new Action() { public void run() throws Exception { commit(); } });
    }
    @Override protected void onStop() { super.onStop(); stoppedAt = SystemClock.elapsedRealtime(); }
    @Override protected void onStart() {
        super.onStart();
        if (!busy && stoppedAt > 0 && vault.db != null && SystemClock.elapsedRealtime() - stoppedAt > LOCK_AFTER_MS) lock();
        stoppedAt = 0;
    }
    @Override public void onBackPressed() {
        if (busy) return;
        if (screen.equals("editor")) {
            guard(new Action() { public void run() throws Exception { commit(); showList(); } });
        } else if (screen.equals("history")) showEditor(doc, 0);
        else if (screen.equals("people") || screen.equals("recovering") || screen.equals("code")) showList();
        else super.onBackPressed();
    }
    void lock() {
        try { commit(); } catch (Exception e) { message(e.getMessage()); }
        vault.lock(); doc = null; editor = null; showStart();
    }

    // ---------- Bausteine ----------
    void guard(Action a) {
        try { a.run(); } catch (Exception e) { message(e.getMessage() == null ? e.toString() : e.getMessage()); }
    }
    void message(String m) {
        if (!isFinishing()) new AlertDialog.Builder(this).setMessage(m).setPositiveButton("OK", null).show();
    }
    void toast(String m) { Toast.makeText(this, m, Toast.LENGTH_SHORT).show(); }

    // Rechenintensives (Schlüsselableitung, Netzwerk) im Hintergrund
    void async(String label, final Task task, final Done done) {
        busy = true;
        final AlertDialog wait = new AlertDialog.Builder(this).setMessage(label).setCancelable(false).show();
        new Thread() {
            @Override public void run() {
                Object result = null; Exception error = null;
                try { result = task.run(); } catch (Exception e) { error = e; }
                final Object r = result; final Exception err = error;
                runOnUiThread(new Runnable() {
                    public void run() {
                        busy = false;
                        if (isFinishing()) return;
                        wait.dismiss();
                        if (err != null) message(err.getMessage() == null ? err.toString() : err.getMessage());
                        else guard(new Action() { public void run() throws Exception { done.ok(r); } });
                    }
                });
            }
        }.start();
    }

    LinearLayout column() { LinearLayout l = new LinearLayout(this); l.setOrientation(LinearLayout.VERTICAL); return l; }
    LinearLayout.LayoutParams wide() { return new LinearLayout.LayoutParams(-1, -2); }
    GradientDrawable box(int fill, int border) {
        GradientDrawable g = new GradientDrawable(); g.setColor(fill); g.setStroke(dp(1), border); g.setCornerRadius(dp(8)); return g;
    }
    TextView label(String text, int size, boolean bold) {
        TextView t = new TextView(this); t.setText(text); t.setTextSize(size); t.setTextColor(fg()); t.setPadding(0, dp(4), 0, dp(4));
        if (bold) t.setTypeface(Typeface.DEFAULT_BOLD);
        return t;
    }
    Button button(String text, boolean primary, final Action a) {
        Button b = new Button(this); b.setText(text); b.setAllCaps(false);
        b.setBackground(box(primary ? fg() : back(), primary ? fg() : line()));
        b.setTextColor(primary ? back() : fg()); b.setStateListAnimator(null);
        b.setMinHeight(dp(44)); b.setMinimumHeight(dp(44)); b.setPadding(dp(14), 0, dp(14), 0);
        b.setOnClickListener(new View.OnClickListener() { public void onClick(View v) { guard(a); } });
        return b;
    }
    void add(ViewGroup parent, View v) {
        LinearLayout.LayoutParams p = parent instanceof LinearLayout && ((LinearLayout) parent).getOrientation() == LinearLayout.HORIZONTAL
                ? new LinearLayout.LayoutParams(-2, -2) : wide();
        p.setMargins(dp(3), dp(3), dp(3), dp(3)); parent.addView(v, p);
    }
    LinearLayout buttonBar(View... views) {
        LinearLayout row = new LinearLayout(this);
        for (View v : views) add(row, v);
        return row;
    }
    View scrollRow(View row) { HorizontalScrollView h = new HorizontalScrollView(this); h.addView(row); return h; }
    EditText input(String hint, boolean secret) {
        EditText e = new EditText(this); e.setHint(hint); e.setTextColor(fg()); e.setHintTextColor(0xFF888888);
        e.setBackground(box(surface(), line())); e.setPadding(dp(12), dp(10), dp(12), dp(10));
        e.setInputType(secret ? InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD : InputType.TYPE_CLASS_TEXT);
        return e;
    }
    LinearLayout page(String name) {
        screen = name;
        LinearLayout root = column(); root.setBackgroundColor(back()); root.setPadding(dp(10), dp(8), dp(10), dp(8));
        setContentView(root);
        return root;
    }
    LinearLayout scrolling(ViewGroup root) {
        ScrollView s = new ScrollView(this); LinearLayout c = column(); s.addView(c);
        root.addView(s, new LinearLayout.LayoutParams(-1, 0, 1)); return c;
    }
    void ask(String title, String[] hints, String[] preset, boolean[] secret, final Values done) {
        LinearLayout c = column(); c.setPadding(dp(18), dp(8), dp(18), 0);
        final EditText[] boxes = new EditText[hints.length];
        for (int i = 0; i < hints.length; i++) {
            add(c, label(hints[i], 14, false));
            boxes[i] = input("", secret != null && secret[i]);
            if (preset != null) boxes[i].setText(preset[i]);
            add(c, boxes[i]);
        }
        ScrollView s = new ScrollView(this); s.addView(c);
        final AlertDialog d = new AlertDialog.Builder(this).setTitle(title).setView(s)
                .setPositiveButton("OK", null).setNegativeButton("Abbrechen", null).show();
        d.getButton(AlertDialog.BUTTON_POSITIVE).setOnClickListener(new View.OnClickListener() {
            public void onClick(View v) {
                guard(new Action() { public void run() throws Exception {
                    String[] r = new String[boxes.length];
                    for (int i = 0; i < r.length; i++) r[i] = boxes[i].getText().toString();
                    if (done.ok(r)) d.dismiss();
                } });
            }
        });
    }
    void confirm(String text, final Action yes) {
        new AlertDialog.Builder(this).setMessage(text).setNegativeButton("Nein", null)
                .setPositiveButton("Ja", new DialogInterface.OnClickListener() {
                    public void onClick(DialogInterface d, int w) { guard(yes); }
                }).show();
    }
    void copy(String text) {
        ((android.content.ClipboardManager) getSystemService(CLIPBOARD_SERVICE)).setPrimaryClip(ClipData.newPlainText("Moonvault", text));
        toast("Kopiert");
    }

    // ---------- Anmeldung ----------
    void showStart() {
        if (!vault.exists()) { showSetup("Moonvault einrichten", false); return; }
        LinearLayout c = scrolling(page("login"));
        add(c, label("Moonvault", 30, true));
        final EditText pw = input("Passwort", true);
        pw.setImeOptions(EditorInfo.IME_ACTION_DONE);
        add(c, pw);
        add(c, button("Entsperren", true, new Action() { public void run() {
            final String p = pw.getText().toString();
            async("Entsperre …", new Task() { public Object run() throws Exception {
                try { vault.unlock(p); }
                catch (Core.WrongPassword e) { Thread.sleep(Math.min(++fails, 10) * 700L); throw new Exception("Falsches Passwort."); }
                return null;
            } }, new Done() { public void ok(Object r) { fails = 0; showList(); } });
        } }));
        add(c, button("Passwort vergessen", false, new Action() { public void run() throws Exception {
            ask("Wiederherstellen", new String[]{"Wiederherstellungscode", vault.question()}, null, null, new Values() {
                public boolean ok(final String[] v) {
                    async("Prüfe …", new Task() { public Object run() throws Exception {
                        try { vault.recover(v[0], v[1]); }
                        catch (Core.WrongPassword e) { Thread.sleep(Math.min(++fails, 10) * 700L); throw new Exception("Code oder Antwort ist falsch."); }
                        return null;
                    } }, new Done() { public void ok(Object r) { showSetup("Neues Passwort festlegen", true); } });
                    return true;
                }
            });
        } }));
    }
    void showSetup(String title, final boolean recovering) {
        LinearLayout c = scrolling(page(recovering ? "recovering" : "setup"));
        add(c, label(title, 24, true));
        add(c, label("Nimm dasselbe Passwort wie auf dem PC, sonst klappt der Sync nicht.", 14, false));
        final EditText pw = input("Passwort (mind. 8 Zeichen)", true), pw2 = input("Passwort wiederholen", true);
        final EditText q = input("Sicherheitsfrage", false), a = input("Antwort", false);
        q.setText("Wie hieß dein erstes Haustier?");
        for (EditText e : new EditText[]{pw, pw2, q, a}) add(c, e);
        add(c, button("Speichern", true, new Action() { public void run() {
            final String p = pw.getText().toString(), question = q.getText().toString().trim(), answer = a.getText().toString();
            if (p.length() < 8) message("Das Passwort braucht mindestens 8 Zeichen.");
            else if (!p.equals(pw2.getText().toString())) message("Die Passwörter sind verschieden.");
            else if (question.length() == 0 || answer.trim().length() == 0) message("Bitte Sicherheitsfrage und Antwort ausfüllen.");
            else async("Verschlüssele …", new Task() { public Object run() throws Exception { return vault.setPassword(p, question, answer); } },
                    new Done() { public void ok(Object r) { showCode((String) r); } });
        } }));
    }
    void showCode(final String code) {
        LinearLayout c = scrolling(page("code"));
        add(c, label("Wiederherstellungscode", 22, true));
        add(c, label("Notiere ihn an einem sicheren Ort. Bei vergessenem Passwort brauchst du ihn ZUSAMMEN mit der Antwort auf die Sicherheitsfrage. Er wird nur jetzt angezeigt.", 15, false));
        TextView t = label(code, 20, true); t.setTypeface(Typeface.MONOSPACE); t.setTextIsSelectable(true); add(c, t);
        add(c, button("Kopieren", false, new Action() { public void run() { copy(code); } }));
        add(c, button("Ich habe ihn notiert", true, new Action() { public void run() { showList(); } }));
    }

    // ---------- Liste ----------
    void showList() {
        doc = null; editor = null;
        LinearLayout root = page("list");
        add(root, label(showTrash ? "Papierkorb" : "Moonvault", 24, true));
        add(root, scrollRow(buttonBar(
                button("⟳ Sync", true, new Action() { public void run() { askSync(); } }),
                button("+ Neu", false, new Action() { public void run() { newDoc(); } }),
                button("TXT Import", false, new Action() { public void run() { pick(IMPORT_TXT, "*/*"); } }),
                button("Paket Import", false, new Action() { public void run() { pick(IMPORT_PACKAGE, "*/*"); } }),
                button("Personen @", false, new Action() { public void run() { showPeople(); } }))));
        add(root, scrollRow(buttonBar(
                button("Hell / Dunkel", false, new Action() { public void run() {
                    getPreferences(0).edit().putBoolean("dark", !dark).apply(); recreate(); } }),
                button(showTrash ? "Zu den Dateien" : "Papierkorb", false, new Action() { public void run() { showTrash = !showTrash; showList(); } }),
                button("Passwort ändern", false, new Action() { public void run() { changePassword(); } }),
                button("Sperren", false, new Action() { public void run() { lock(); } }))));
        final EditText search = input("Suchen …", false);
        search.setText(query); add(root, search);
        final LinearLayout items = scrolling(root);
        final Runnable fill = new Runnable() {
            public void run() {
                items.removeAllViews();
                List<Core.Doc> docs = new ArrayList<Core.Doc>();
                String s = query.toLowerCase();
                for (Core.Doc d : vault.db.docs)
                    if (d.current.deleted == showTrash && (d.current.name + "\n" + d.current.text).toLowerCase().contains(s)) docs.add(d);
                Collections.sort(docs, new Comparator<Core.Doc>() {
                    public int compare(Core.Doc a, Core.Doc b) { return a.current.name.compareToIgnoreCase(b.current.name); }
                });
                for (final Core.Doc d : docs) {
                    Button b = button(d.current.name, false, new Action() { public void run() { showEditor(d, 0); } });
                    b.setGravity(Gravity.CENTER_VERTICAL | Gravity.LEFT);
                    add(items, b);
                }
                if (docs.isEmpty()) add(items, label("Keine Dateien.", 15, false));
            }
        };
        search.addTextChangedListener(new Watch() { public void afterTextChanged(Editable e) { query = e.toString(); fill.run(); } });
        fill.run();
    }
    abstract static class Watch implements TextWatcher {
        public void beforeTextChanged(CharSequence s, int a, int b, int c) { }
        public void onTextChanged(CharSequence s, int a, int b, int c) { }
    }
    void newDoc() {
        String name = "Notiz " + new SimpleDateFormat("yyyy-MM-dd HH-mm-ss", Locale.GERMANY).format(new Date());
        ask("Neue Datei", new String[]{"Name"}, new String[]{name}, null, new Values() {
            public boolean ok(String[] v) throws Exception {
                if (v[0].trim().length() == 0) return false;
                Core.Doc d = vault.db.create(v[0].trim(), "", "Handy"); vault.save(); showTrash = false; showEditor(d, 0); return true;
            }
        });
    }
    void changePassword() {
        ask("Passwort ändern", new String[]{"Aktuelles Passwort"}, null, new boolean[]{true}, new Values() {
            public boolean ok(String[] v) {
                if (!v[0].equals(vault.password())) { message("Das aktuelle Passwort ist falsch."); return false; }
                showSetup("Neues Passwort", true); return true;
            }
        });
    }

    // ---------- Editor ----------
    void commit() throws Exception {
        if (!screen.equals("editor") || doc == null || editor == null || vault.db == null || doc.current.deleted) return;
        String text = editor.getText().toString();
        if (text.equals(doc.current.text)) return;
        Core.Version v = doc.current.edit("Handy"); v.text = text;
        doc.commit(v); vault.save();
    }
    void showEditor(final Core.Doc d, int jumpToLine) {
        doc = d; nameCache = null;
        final boolean deleted = d.current.deleted;
        LinearLayout root = page("editor");
        add(root, label(d.current.name + (deleted ? " (gelöscht)" : ""), 20, true));
        LinearLayout bar = buttonBar(button("Verlauf", false, new Action() { public void run() throws Exception { commit(); showHistory(); } }));
        if (!deleted) {
            add(bar, button("Speichern", true, new Action() { public void run() throws Exception {
                commit(); toast("Gespeichert · " + doc.current.hash().substring(0, 12)); } }));
            add(bar, button("Bild", false, new Action() { public void run() throws Exception { commit(); pick(ADD_IMAGE, "image/*"); } }));
            add(bar, button("TXT Export", false, new Action() { public void run() throws Exception {
                commit(); pendingExport = ("﻿" + doc.current.text.replace("\n", "\r\n")).getBytes("UTF-8");
                create(EXPORT_TXT, "text/plain", doc.current.name + ".txt"); } }));
            add(bar, button("Paket Export", false, new Action() { public void run() throws Exception {
                commit(); pendingExport = Core.encrypt(vault.db.exportPackage(doc), vault.password(), Core.random(16));
                create(EXPORT_PACKAGE, "application/octet-stream", doc.current.name + ".snp"); } }));
            add(bar, button("Umbenennen", false, new Action() { public void run() throws Exception { commit(); rename(); } }));
            add(bar, button("Löschen", false, new Action() { public void run() throws Exception {
                commit();
                confirm("In den Papierkorb legen?", new Action() { public void run() throws Exception {
                    Core.Version v = doc.current.edit("Handy"); v.deleted = true; doc.commit(v); vault.save(); showList(); } });
            } }));
        }
        add(root, scrollRow(bar));

        editor = new EditText(this);
        editor.setText(d.current.text); editor.setGravity(Gravity.TOP | Gravity.LEFT); editor.setTextColor(fg());
        editor.setBackground(box(surface(), line())); editor.setPadding(dp(12), dp(10), dp(12), dp(10));
        editor.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_MULTI_LINE | InputType.TYPE_TEXT_FLAG_CAP_SENTENCES);
        editor.setHint("@ für Personen, / für ein Kopierfeld"); editor.setHintTextColor(0xFF888888);
        if (deleted) editor.setKeyListener(null);
        root.addView(editor, new LinearLayout.LayoutParams(-1, 0, 3));
        suggestions = new LinearLayout(this);
        root.addView(scrollRow(suggestions), wide());
        ScrollView s = new ScrollView(this); extras = column(); s.addView(extras);
        root.addView(s, new LinearLayout.LayoutParams(-1, 0, 2));
        editor.addTextChangedListener(new Watch() {
            public void afterTextChanged(Editable e) {
                if (updating) return;
                suggest();
                if (!state().equals(fieldState)) buildExtras();
            }
        });
        buildExtras();
        if (jumpToLine > 0) {
            String[] lines = d.current.text.split("\n", -1);
            int pos = 0;
            for (int i = 0; i < jumpToLine - 1 && i < lines.length; i++) pos += lines[i].length() + 1;
            if (jumpToLine <= lines.length) { editor.requestFocus(); editor.setSelection(pos, pos + lines[jumpToLine - 1].length()); }
        }
    }
    String state() {
        List<String> f = Core.copyFields(editor.getText().toString());
        return f.size() + "\u0002" + TextUtils.join("\u0001", f);
    }
    void rename() {
        ask("Umbenennen", new String[]{"Neuer Name"}, new String[]{doc.current.name}, null, new Values() {
            public boolean ok(String[] v) throws Exception {
                String n = v[0].trim();
                if (n.length() == 0) return false;
                Core.Doc other = vault.db.findByName(n);
                if (other != null && other != doc) { message("Diesen Namen gibt es schon."); return false; }
                Core.Version ver = doc.current.edit("Handy"); ver.name = n; doc.commit(ver); vault.save(); showEditor(doc, 0); return true;
            }
        });
    }

    // Kopierfelder und Bilder unter dem Text
    void buildExtras() {
        extras.removeAllViews();
        fieldState = state();
        List<String> fields = Core.copyFields(editor.getText().toString());
        for (int i = 0; i < fields.size(); i++) {
            final int index = i;
            add(extras, label("Kopierfeld " + (i + 1), 13, true));
            final EditText f = input("Inhalt eingeben", false);
            f.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_MULTI_LINE);
            f.setText(fields.get(i));
            if (doc.current.deleted) f.setKeyListener(null);
            f.addTextChangedListener(new Watch() {
                public void afterTextChanged(Editable e) {
                    updating = true;
                    editor.setText(Core.replaceField(editor.getText().toString(), index, e.toString()));
                    fieldState = state(); updating = false;
                }
            });
            add(extras, f);
            add(extras, button("📋 Kopieren", true, new Action() { public void run() { copy(f.getText().toString()); } }));
        }
        for (final Map.Entry<String, String> img : doc.current.images.entrySet()) {
            final String name = img.getKey();
            final byte[] data = vault.db.blobs.get(img.getValue());
            add(extras, label(name, 13, true));
            final Bitmap bmp = data == null ? null : decode(data, 1200);
            if (bmp != null) {
                ImageView v = new ImageView(this); v.setImageBitmap(bmp); v.setAdjustViewBounds(true); v.setMaxHeight(dp(180));
                v.setOnClickListener(new View.OnClickListener() { public void onClick(View x) {
                    ImageView big = new ImageView(MainActivity.this); big.setImageBitmap(bmp); big.setAdjustViewBounds(true);
                    new AlertDialog.Builder(MainActivity.this).setView(big).setPositiveButton("Schließen", null).show();
                } });
                add(extras, v);
            } else add(extras, label("(nicht darstellbar)", 13, false));
            if (!doc.current.deleted) add(extras, button("Bild entfernen", false, new Action() { public void run() throws Exception {
                Core.Version ver = doc.current.edit("Handy");
                ver.text = editor.getText().toString().replace("![" + name + "](bild:" + name + ")", "");
                ver.images.remove(name); doc.commit(ver); vault.save(); showEditor(doc, 0);
            } }));
        }
    }
    static Bitmap decode(byte[] data, int max) {
        BitmapFactory.Options o = new BitmapFactory.Options(); o.inJustDecodeBounds = true;
        BitmapFactory.decodeByteArray(data, 0, data.length, o);
        o.inSampleSize = 1;
        while (o.outWidth / o.inSampleSize > max || o.outHeight / o.inSampleSize > max) o.inSampleSize *= 2;
        o.inJustDecodeBounds = false;
        return BitmapFactory.decodeByteArray(data, 0, data.length, o);
    }

    // ---------- @ und / : Vorschlagsleiste ----------
    void suggest() {
        suggestions.removeAllViews();
        final String t = editor.getText().toString();
        final int caret = editor.getSelectionStart();
        if (caret <= 0 || doc.current.deleted) return;
        if (t.charAt(caret - 1) == '/' && (caret == 1 || Character.isWhitespace(t.charAt(caret - 2)))) {
            add(suggestions, button("📋 Kopierfeld einfügen", true, new Action() { public void run() { insertField(caret - 1); } }));
            return;
        }
        final int at = t.lastIndexOf('@', caret - 1);
        if (at < 0 || caret - at > 31 || (at > 0 && Character.isLetterOrDigit(t.charAt(at - 1)))) return;
        String q = t.substring(at + 1, caret);
        if (q.contains("\n") || q.startsWith(" ")) return;
        if (nameCache == null || namesAt != at) {
            namesAt = at; nameCache = new ArrayList<String>();
            for (Map.Entry<String, List<Core.Mention>> p : vault.db.mentionIndex().entrySet()) {
                boolean show = false;
                for (Core.Person x : vault.db.people) if (!x.deleted && x.name.equalsIgnoreCase(p.getKey())) show = true;
                for (Core.Mention m : p.getValue()) if (m.doc != doc) show = true;
                if (show) nameCache.add(p.getKey());
            }
        }
        int count = 0; boolean exact = false;
        for (String name : nameCache) {
            if (!name.toLowerCase().startsWith(q.toLowerCase()) || count >= 8) continue;
            if (name.equalsIgnoreCase(q)) exact = true;
            chip("@" + name, name, at, caret); count++;
        }
        // Neu anlegen nur für ein einzelnes Wort; Namen mit Leerzeichen über „Personen @“
        if (!exact && q.matches("[\\p{L}\\p{N}_-]+"))
            chip("+ „" + q + "“ merken", q, at, caret);
    }
    void chip(String title, final String name, final int at, final int caret) {
        add(suggestions, button(title, false, new Action() { public void run() throws Exception {
            updating = true;
            editor.getText().replace(at, caret, "@" + name + " ");
            updating = false;
            vault.db.setPerson(name, false); vault.save(); nameCache = null; suggestions.removeAllViews();
        } }));
    }
    void insertField(int slash) {
        String before = editor.getText().toString().substring(0, slash);
        int index = Core.copyFields(before).size();
        String lead = before.length() == 0 || before.endsWith("\n") ? "" : "\n";
        updating = true;
        editor.getText().replace(slash, slash + 1, lead + Core.OPEN + "\n" + Core.CLOSE + "\n");
        updating = false;
        suggestions.removeAllViews(); buildExtras();
        int seen = 0;
        for (int i = 0; i < extras.getChildCount(); i++)
            if (extras.getChildAt(i) instanceof EditText && seen++ == index) extras.getChildAt(i).requestFocus();
    }

    // ---------- Verlauf ----------
    void showHistory() {
        LinearLayout root = page("history");
        add(root, label("Verlauf: " + doc.current.name, 20, true));
        add(root, label("Antippen zeigt Hash- und Zeilenvergleich mit der aktuellen Fassung.", 13, false));
        LinearLayout c = scrolling(root);
        List<Core.Version> versions = new ArrayList<Core.Version>(doc.history);
        versions.add(doc.current);
        Collections.reverse(versions);
        SimpleDateFormat f = new SimpleDateFormat("dd.MM.yy HH:mm:ss", Locale.GERMANY);
        for (final Core.Version v : versions) {
            String hash = v.hash();
            String mark = v == doc.current ? "  ● aktuell" : hash.equals(doc.current.hash()) ? "  = identisch" : "";
            add(c, button(f.format(new Date(v.time)) + "  " + v.device + "\n" + hash.substring(0, 12) + mark + (v.deleted ? "  🗑" : ""),
                    false, new Action() { public void run() { showVersion(v); } }));
        }
    }
    void showVersion(final Core.Version v) {
        String a = v.hash(), b = doc.current.hash();
        TextView t = label("SHA-256 gewählt:\n" + a + "\nSHA-256 aktuell:\n" + b + "\n"
                + (a.equals(b) ? "Hashes gleich: Inhalt identisch" : "Hashes verschieden: Inhalt weicht ab")
                + "\nName: " + v.name + "\nBilder: " + TextUtils.join(", ", v.images.keySet())
                + "\n\n( -  nur alt,  +  nur aktuell )\n" + Core.diff(v.text, doc.current.text), 12, false);
        t.setTypeface(Typeface.MONOSPACE); t.setPadding(dp(16), dp(10), dp(16), dp(10)); t.setTextIsSelectable(true);
        ScrollView s = new ScrollView(this); s.addView(t);
        new AlertDialog.Builder(this).setView(s).setNegativeButton("Schließen", null)
                .setPositiveButton("Wiederherstellen", new DialogInterface.OnClickListener() {
                    public void onClick(DialogInterface d, int w) {
                        guard(new Action() { public void run() throws Exception {
                            Core.Version n = v.edit("Handy"); n.deleted = false;
                            n.time = Math.max(System.currentTimeMillis(), doc.current.time + 1);
                            Core.Doc clash = vault.db.findByName(n.name);
                            if (clash != null && clash != doc) n.name = vault.db.freeName(n.name);
                            if (!doc.commit(n)) { message("Diese Version ist bereits aktuell."); return; }
                            vault.save(); showTrash = false; showEditor(doc, 0);
                        } });
                    }
                }).show();
    }

    // ---------- Personen ----------
    void showPeople() {
        LinearLayout root = page("people");
        add(root, label("Personen @", 24, true));
        add(root, button("+ Person", true, new Action() { public void run() {
            ask("Neue Person", new String[]{"Name (Leerzeichen erlaubt)"}, null, null, new Values() {
                public boolean ok(String[] v) throws Exception { vault.db.setPerson(v[0], false); vault.save(); showPeople(); return true; }
            });
        } }));
        LinearLayout c = scrolling(root);
        for (final Map.Entry<String, List<Core.Mention>> p : vault.db.mentionIndex().entrySet()) {
            add(c, label("@" + p.getKey() + "  (" + p.getValue().size() + ")", 18, true));
            for (final Core.Mention m : p.getValue()) {
                Button b = button(m.doc.current.name + " · Zeile " + m.line + "\n" + m.text, false,
                        new Action() { public void run() { showEditor(m.doc, m.line); } });
                b.setGravity(Gravity.LEFT | Gravity.CENTER_VERTICAL);
                add(c, b);
            }
            add(c, button("@" + p.getKey() + " aus Liste entfernen", false, new Action() { public void run() {
                confirm("Aus der Liste entfernen? Namen, die im Text stehen, bleiben sichtbar.", new Action() {
                    public void run() throws Exception { vault.db.setPerson(p.getKey(), true); vault.save(); showPeople(); } });
            } }));
        }
    }

    // ---------- Sync ----------
    void askSync() {
        final SharedPreferences prefs = getPreferences(0);
        ask("Sync: Drücke zuerst am PC auf „Sync“", new String[]{"Adresse vom PC, z. B. 192.168.178.20:8765"},
                new String[]{prefs.getString("server", "")}, null, new Values() {
            public boolean ok(String[] v) {
                String a = v[0].trim().replace("http://", "").replace("/", "");
                if (a.length() == 0) return false;
                if (a.indexOf(':') < 0) a += ":8765";
                prefs.edit().putString("server", a).apply();
                final String address = a;
                final Core.Vault current = vault;
                final String[] summary = new String[1];
                async("Synchronisiere …", new Task() { public Object run() throws Exception {
                    Core.sync(address, current.password(), new Core.Merger() {
                        public byte[] mergeAndExport(byte[] server) throws Exception {
                            summary[0] = current.db.merge(Core.Db.deserialize(server)).toString();
                            current.save();
                            return current.db.serialize();
                        }
                    });
                    return null;
                } }, new Done() { public void ok(Object r) { showList(); message("Sync abgeschlossen: " + summary[0]); } });
                return true;
            }
        });
    }

    // ---------- Dateien ----------
    void pick(int request, String type) {
        pendingDoc = doc == null ? null : doc.id;
        Intent i = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE); i.setType(type);
        startActivityForResult(i, request);
    }
    void create(int request, String type, String name) {
        Intent i = new Intent(Intent.ACTION_CREATE_DOCUMENT);
        i.addCategory(Intent.CATEGORY_OPENABLE); i.setType(type);
        i.putExtra(Intent.EXTRA_TITLE, name.replaceAll("[\\\\/:*?\"<>|]", "_"));
        startActivityForResult(i, request);
    }
    String fileName(Uri uri) {
        Cursor c = getContentResolver().query(uri, new String[]{OpenableColumns.DISPLAY_NAME}, null, null, null);
        try { if (c != null && c.moveToFirst() && c.getString(0) != null) return c.getString(0); }
        finally { if (c != null) c.close(); }
        return "Import";
    }
    static String readText(byte[] b) throws Exception {
        String s;
        if (b.length >= 2 && b[0] == -1 && b[1] == -2) s = new String(b, "UTF-16LE");
        else try { s = java.nio.charset.Charset.forName("UTF-8").newDecoder().decode(java.nio.ByteBuffer.wrap(b)).toString(); }
        catch (java.nio.charset.CharacterCodingException e) { s = new String(b, "windows-1252"); }
        if (s.startsWith("﻿")) s = s.substring(1);
        return s.replace("\r\n", "\n").replace('\r', '\n');
    }
    @Override protected void onActivityResult(final int request, int result, final Intent data) {
        if (result != RESULT_OK || data == null || data.getData() == null) return;
        // erst nach onStart ausführen, damit die Zeitsperre zuerst greift
        getWindow().getDecorView().post(new Runnable() { public void run() {
            guard(new Action() { public void run() throws Exception { handleFile(request, data.getData()); } });
        } });
    }
    void handleFile(int request, Uri uri) throws Exception {
        if (vault.db == null) { message("Moonvault war gesperrt. Bitte entsperren und noch einmal versuchen."); return; }
        if (request == EXPORT_TXT || request == EXPORT_PACKAGE) {
            if (pendingExport == null) return;
            OutputStream o = getContentResolver().openOutputStream(uri);
            try { o.write(pendingExport); } finally { o.close(); }
            pendingExport = null;
            toast(request == EXPORT_TXT ? "Exportiert (unverschlüsselt, ohne Bilder)" : "Verschlüsseltes Paket gespeichert");
            return;
        }
        byte[] bytes = Core.readAll(getContentResolver().openInputStream(uri));
        String name = fileName(uri);
        if (request == IMPORT_TXT) {
            if (name.toLowerCase().endsWith(".txt") || name.toLowerCase().endsWith(".md")) name = name.substring(0, name.lastIndexOf('.'));
            Core.Doc d = vault.db.importText(name, readText(bytes), "Handy");
            vault.save(); showTrash = false; showEditor(d, 0);
        } else if (request == IMPORT_PACKAGE) {
            Core.Doc d = vault.db.importPackage(Core.decrypt(bytes, vault.password()), "Handy");
            vault.save(); showTrash = false; showEditor(d, 0);
        } else if (request == ADD_IMAGE) {
            if (bytes.length > 10 * 1024 * 1024) throw new IOException("Bild ist größer als 10 MB.");
            Core.Doc d = null;
            for (Core.Doc x : vault.db.docs) if (x.id.equals(pendingDoc)) d = x;
            if (d == null || d.current.deleted) return;
            String clean = name.replaceAll("[()\\[\\]]", "_"), unique = clean;
            for (int i = 2; d.current.images.containsKey(unique); i++) unique = i + "_" + clean;
            Core.Version v = d.current.edit("Handy");
            v.text = v.text + (v.text.length() == 0 || v.text.endsWith("\n") ? "" : "\n") + "![" + unique + "](bild:" + unique + ")";
            v.images.put(unique, vault.db.addBlob(bytes));
            d.commit(v); vault.save(); showEditor(d, 0);
        }
    }
}
