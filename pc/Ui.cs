using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Moonvault
{
    static class Theme
    {
        public static bool Dark;
        static string File_ { get { return Path.Combine(Program.Dir, "design.txt"); } }
        public static void Load() { try { Dark = File.ReadAllText(File_) == "dunkel"; } catch (IOException) { } }
        public static void Toggle() { Dark = !Dark; File.WriteAllText(File_, Dark ? "dunkel" : "hell"); }
        public static Color Back { get { return Dark ? Color.FromArgb(18, 18, 18) : Color.White; } }
        public static Color Surface { get { return Dark ? Color.FromArgb(30, 30, 30) : Color.FromArgb(245, 245, 245); } }
        public static Color Text { get { return Dark ? Color.FromArgb(238, 238, 238) : Color.FromArgb(17, 17, 17); } }
        public static Color Line { get { return Dark ? Color.FromArgb(60, 60, 60) : Color.FromArgb(214, 214, 214); } }

        public static void Apply(Control c)
        {
            c.ForeColor = Text;
            var b = c as Button;
            if (b != null)
            {
                bool primary = "primary".Equals(b.Tag);
                b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = primary ? Text : Line;
                b.BackColor = primary ? Text : Back; b.ForeColor = primary ? Back : Text;
            }
            else if (c is TextBox || c is ListBox || c is ComboBox) c.BackColor = Surface;
            else c.BackColor = Back;
            foreach (Control k in c.Controls) Apply(k);
        }
    }

    static class Ui
    {
        public static Button Button(string text, Action click, bool primary = false)
        {
            var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(0, 32), Margin = new Padding(3), Padding = new Padding(6, 0, 6, 0) };
            if (primary) b.Tag = "primary";
            b.Click += (s, e) =>
            {
                try { click(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Moonvault", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            return b;
        }
        public static Form Dialog(string title, int w, int h)
        {
            return new Form { Text = title, ClientSize = new Size(w, h), StartPosition = FormStartPosition.CenterScreen, Font = new Font("Segoe UI", 10f), MinimizeBox = false, MaximizeBox = false };
        }
        // Einfaches Formular: liefert die Eingaben oder null bei Abbruch
        public static string[] Ask(string title, string[] labels, string[] values = null, bool[] secret = null)
        {
            using (var f = Dialog(title, 440, labels.Length * 62 + 60))
            {
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                var boxes = new TextBox[labels.Length];
                for (int i = 0; i < labels.Length; i++)
                {
                    f.Controls.Add(new Label { Text = labels[i], Left = 16, Top = 10 + i * 62, Width = 408, Height = 22, UseMnemonic = false });
                    boxes[i] = new TextBox { Left = 16, Top = 34 + i * 62, Width = 408 };
                    if (values != null) boxes[i].Text = values[i];
                    if (secret != null && secret[i]) boxes[i].UseSystemPasswordChar = true;
                    f.Controls.Add(boxes[i]);
                }
                var ok = new Button { Text = "OK", Tag = "primary", Left = 324, Top = labels.Length * 62 + 16, Width = 100, Height = 32, DialogResult = DialogResult.OK };
                var no = new Button { Text = "Abbrechen", Left = 214, Top = ok.Top, Width = 100, Height = 32, DialogResult = DialogResult.Cancel };
                f.Controls.Add(ok); f.Controls.Add(no); f.AcceptButton = ok; f.CancelButton = no;
                Theme.Apply(f);
                return f.ShowDialog() == DialogResult.OK ? boxes.Select(b => b.Text).ToArray() : null;
            }
        }
        public static void Info(string text) { MessageBox.Show(text, "Moonvault"); }
        public static bool Confirm(string text) { return MessageBox.Show(text, "Moonvault", MessageBoxButtons.YesNo) == DialogResult.Yes; }
    }

    static class Program
    {
        public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Moonvault");

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var vault = new Vault(Dir);
            Theme.Load();
            while (true)
            {
                try { if (!(vault.Exists ? Login(vault) : SetupPassword(vault, "Moonvault einrichten"))) return; }
                catch (Exception e) { Ui.Info(e.Message); return; }
                var main = new MainForm(vault);
                Application.Run(main);
                if (!main.Locked) return;
                vault.Lock();
            }
        }

        public static bool SetupPassword(Vault v, string title)
        {
            var values = new[] { "", "", "Wie hieß dein erstes Haustier?", "" };
            while (true)
            {
                var r = Ui.Ask(title, new[] { "Passwort (mind. 8 Zeichen, auf PC und Handy gleich)", "Passwort wiederholen", "Sicherheitsfrage", "Antwort" },
                    values, new[] { true, true, false, false });
                if (r == null) return false;
                values = r;
                if (r[0].Length < 8) Ui.Info("Das Passwort braucht mindestens 8 Zeichen.");
                else if (r[0] != r[1]) Ui.Info("Die Passwörter sind verschieden.");
                else if (r[2].Trim().Length == 0 || r[3].Trim().Length == 0) Ui.Info("Bitte Sicherheitsfrage und Antwort ausfüllen.");
                else { ShowCode(v.SetPassword(r[0], r[2].Trim(), r[3])); return true; }
            }
        }
        static void ShowCode(string code)
        {
            using (var f = Ui.Dialog("Wiederherstellungscode", 460, 190))
            {
                f.Controls.Add(new Label { Left = 16, Top = 12, Width = 428, Height = 66, Text = "Notiere diesen Code an einem sicheren Ort. Bei vergessenem Passwort brauchst du ihn ZUSAMMEN mit der Antwort auf die Sicherheitsfrage. Er wird nur jetzt angezeigt." });
                var box = new TextBox { Left = 16, Top = 88, Width = 428, ReadOnly = true, Text = code, Font = new Font("Consolas", 12f) };
                f.Controls.Add(box);
                var copy = Ui.Button("Kopieren", () => Clipboard.SetText(code)); copy.Location = new Point(16, 140); f.Controls.Add(copy);
                var ok = Ui.Button("Ich habe ihn notiert", () => f.Close(), true); ok.Location = new Point(270, 140); f.Controls.Add(ok);
                Theme.Apply(f); f.ShowDialog();
            }
        }
        static bool Login(Vault v)
        {
            int fails = 0;
            while (true)
            {
                string pw = null; var choice = DialogResult.Cancel;
                using (var f = Ui.Dialog("Moonvault entsperren", 400, 160))
                {
                    f.FormBorderStyle = FormBorderStyle.FixedDialog;
                    f.Controls.Add(new Label { Text = "Passwort", Left = 16, Top = 14, Width = 360 });
                    var box = new TextBox { Left = 16, Top = 42, Width = 368, UseSystemPasswordChar = true };
                    var ok = new Button { Text = "Entsperren", Tag = "primary", Left = 274, Top = 100, Width = 110, Height = 32, DialogResult = DialogResult.OK };
                    var forgot = new Button { Text = "Passwort vergessen", Left = 16, Top = 100, Width = 160, Height = 32, DialogResult = DialogResult.Retry };
                    f.Controls.Add(box); f.Controls.Add(ok); f.Controls.Add(forgot); f.AcceptButton = ok;
                    Theme.Apply(f); choice = f.ShowDialog(); pw = box.Text;
                }
                try
                {
                    if (choice == DialogResult.OK) { v.Unlock(pw); return true; }
                    if (choice != DialogResult.Retry) return false;
                    var r = Ui.Ask("Wiederherstellen", new[] { "Wiederherstellungscode", v.Question });
                    if (r == null) continue;
                    v.Recover(r[0], r[1]);
                    if (SetupPassword(v, "Neues Passwort festlegen")) return true;
                    v.Lock();
                }
                catch (WrongPasswordException)
                {
                    System.Threading.Thread.Sleep(Math.Min(++fails, 10) * 700);
                    Ui.Info(choice == DialogResult.Retry ? "Code oder Antwort ist falsch." : "Falsches Passwort.");
                }
            }
        }
    }

    class MainForm : Form
    {
        readonly Vault vault;
        Db Db { get { return vault.Db; } }
        public bool Locked;
        Doc doc;
        bool loading;
        readonly ListBox list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None };
        readonly TextBox search = new TextBox { Dock = DockStyle.Top };
        readonly CheckBox trash = new CheckBox { Dock = DockStyle.Bottom, Text = "Papierkorb anzeigen" };
        readonly TextBox editor = new TextBox { Dock = DockStyle.Fill, Multiline = true, AcceptsTab = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, MaxLength = 0, HideSelection = false };
        readonly Label title = new Label { Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 14f, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false };
        readonly Label status = new Label { Dock = DockStyle.Bottom, Height = 24, Text = "Tipp: @ für Personen, / für ein Kopierfeld, Strg+S speichert", UseMnemonic = false };
        readonly FlowLayoutPanel side = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 300, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6) };
        readonly ListBox popup = new ListBox { Visible = false, Width = 280, Height = 130, IntegralHeight = false };
        int tokenStart = -1, namesAt = -1;
        List<string> nameCache;
        string tokenKind, fieldState;

        class Item { public Doc Doc; public override string ToString() { return (Doc.Current.Deleted ? "🗑 " : "") + Doc.Current.Name; } }
        class Choice { public string Label, Value; public override string ToString() { return Label; } }

        public MainForm(Vault v)
        {
            vault = v;
            Text = "Moonvault"; ClientSize = new Size(1180, 720); MinimumSize = new Size(900, 500);
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 10f); KeyPreview = true;

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
            bar.Controls.AddRange(new Control[] {
                Ui.Button("⟳ Sync", Sync, true), Ui.Button("+ Neu", NewDoc), Ui.Button("Speichern", () => Commit()),
                Ui.Button("TXT Import", ImportTxt), Ui.Button("TXT Export", ExportTxt),
                Ui.Button("Paket Import", ImportPackage), Ui.Button("Paket Export", ExportPackage),
                Ui.Button("Bild", AddImage), Ui.Button("Verlauf", ShowHistory), Ui.Button("Personen @", ShowPeople),
                Ui.Button("Umbenennen", Rename), Ui.Button("Löschen", Delete),
                Ui.Button("Hell / Dunkel", () => { Theme.Toggle(); ApplyTheme(); }), Ui.Button("Passwort ändern", ChangePassword),
                Ui.Button("Sperren", () => { Commit(); Locked = true; Close(); }) });

            var left = new Panel { Dock = DockStyle.Left, Width = 240, Padding = new Padding(8) };
            left.Controls.Add(list); left.Controls.Add(search); left.Controls.Add(trash);
            var center = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 4, 8, 4) };
            editor.Font = new Font("Consolas", 11.5f);
            center.Controls.Add(editor); center.Controls.Add(title); center.Controls.Add(status);
            // Reihenfolge ist wichtig: das Fill-Element zuerst
            Controls.Add(center); Controls.Add(side); Controls.Add(left); Controls.Add(bar);
            Controls.Add(popup);

            search.TextChanged += (s, e) => RefreshList();
            trash.CheckedChanged += (s, e) => RefreshList();
            list.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                var it = list.SelectedItem as Item;
                if (it == null || it.Doc == doc) return;
                Commit(); Open(it.Doc);
            };
            editor.TextChanged += (s, e) => { if (!loading) { UpdatePopup(); if (FieldState() != fieldState) BuildSide(); } };
            editor.KeyDown += EditorKey;
            editor.MouseDown += (s, e) => popup.Visible = false;
            popup.MouseClick += (s, e) => Accept();
            KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; Commit(); } };
            FormClosing += (s, e) =>
            {
                try { if (!Locked) Commit(); }
                catch (Exception ex) { e.Cancel = !Ui.Confirm("Speichern fehlgeschlagen: " + ex.Message + "\nTrotzdem schließen?"); }
            };
            RefreshList();
            Open(Visible_().FirstOrDefault());
            ApplyTheme();
        }

        void ApplyTheme() { Theme.Apply(this); BuildSide(); }

        IEnumerable<Doc> Visible_()
        {
            string q = search.Text.Trim();
            return Db.Docs.Where(d => d.Current.Deleted == trash.Checked)
                .Where(d => q.Length == 0 || (d.Current.Name + "\n" + d.Current.Text).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0)
                .OrderBy(d => d.Current.Name, StringComparer.CurrentCultureIgnoreCase);
        }
        void RefreshList()
        {
            bool was = loading; loading = true;
            list.Items.Clear();
            foreach (var d in Visible_())
            {
                int i = list.Items.Add(new Item { Doc = d });
                if (d == doc) list.SelectedIndex = i;
            }
            loading = was;
        }
        void Open(Doc d)
        {
            doc = d; loading = true; popup.Visible = false; nameCache = null;
            editor.Text = d == null ? "" : d.Current.Text.Replace("\n", "\r\n");
            editor.ReadOnly = d == null || d.Current.Deleted;
            title.Text = d == null ? "Keine Datei – lege mit „+ Neu“ eine an" : d.Current.Name + (d.Current.Deleted ? "  (gelöscht – über Verlauf wiederherstellen)" : "");
            editor.Select(0, 0);
            loading = false;
            RefreshList(); BuildSide();
        }
        string EditorText { get { return editor.Text.Replace("\r\n", "\n"); } }

        // Speichert nur dann eine neue Version, wenn sich der Hash ändert
        void Commit()
        {
            if (doc == null || doc.Current.Deleted || EditorText == doc.Current.Text) return;
            var v = doc.Current.Edit("PC"); v.Text = EditorText;
            doc.Commit(v); vault.Save();
            status.Text = "Gespeichert " + DateTime.Now.ToString("HH:mm:ss") + " · Hash " + v.Hash.Substring(0, 12);
        }
        void Need()
        {
            if (doc == null || doc.Current.Deleted) throw new InvalidOperationException("Bitte zuerst eine Datei auswählen.");
        }
        void Show_(Doc d) { trash.Checked = false; search.Text = ""; Open(d); }

        void NewDoc()
        {
            var r = Ui.Ask("Neue Datei", new[] { "Name" }, new[] { "Notiz " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") });
            if (r == null || r[0].Trim().Length == 0) return;
            Commit(); var d = Db.Create(r[0].Trim(), "", "PC"); vault.Save(); Show_(d);
        }
        void Rename()
        {
            Need(); Commit();
            var r = Ui.Ask("Umbenennen", new[] { "Neuer Name" }, new[] { doc.Current.Name });
            if (r == null || r[0].Trim().Length == 0) return;
            var other = Db.FindByName(r[0].Trim());
            if (other != null && other != doc) throw new InvalidOperationException("Diesen Namen gibt es schon.");
            var v = doc.Current.Edit("PC"); v.Name = r[0].Trim(); doc.Commit(v); vault.Save(); Open(doc);
        }
        void Delete()
        {
            Need(); Commit();
            if (!Ui.Confirm("„" + doc.Current.Name + "“ in den Papierkorb legen?")) return;
            var v = doc.Current.Edit("PC"); v.Deleted = true; doc.Commit(v); vault.Save();
            Open(Visible_().FirstOrDefault());
        }

        static string ReadText(string path)
        {
            var bytes = File.ReadAllBytes(path);
            string s;
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) s = Encoding.Unicode.GetString(bytes);
            else try { s = new UTF8Encoding(false, true).GetString(bytes); }
            catch (ArgumentException) { s = Encoding.GetEncoding(1252).GetString(bytes); }
            return s.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n');
        }
        void ImportTxt()
        {
            using (var f = new OpenFileDialog { Filter = "Textdateien|*.txt;*.md", Multiselect = true })
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                Commit(); Doc last = null;
                foreach (var p in f.FileNames) last = Db.Import(Path.GetFileNameWithoutExtension(p), ReadText(p), "PC");
                vault.Save(); Show_(last);
            }
        }
        string SavePath(string ext, string filter)
        {
            string name = doc.Current.Name;
            foreach (var c in "\\/:*?\"<>|") name = name.Replace(c, '_');
            using (var f = new SaveFileDialog { Filter = filter, FileName = name + ext })
                return f.ShowDialog() == DialogResult.OK ? f.FileName : null;
        }
        void ExportTxt()
        {
            Need(); Commit();
            var p = SavePath(".txt", "Textdatei|*.txt");
            if (p == null) return;
            File.WriteAllText(p, doc.Current.Text.Replace("\n", "\r\n"), new UTF8Encoding(true));
            status.Text = "Exportiert (unverschlüsselt, ohne Bilder): " + p;
        }
        void ExportPackage()
        {
            Need(); Commit();
            var p = SavePath(".snp", "Moonvault-Paket|*.snp");
            if (p == null) return;
            File.WriteAllBytes(p, Crypto.Encrypt(Db.ExportPackage(doc), vault.Password, Crypto.Random(16)));
            status.Text = "Verschlüsseltes Paket gespeichert: " + p;
        }
        void ImportPackage()
        {
            using (var f = new OpenFileDialog { Filter = "Moonvault-Paket|*.snp|Alle Dateien|*.*" })
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                Commit();
                var d = Db.ImportPackage(Crypto.Decrypt(File.ReadAllBytes(f.FileName), vault.Password), "PC");
                vault.Save(); Show_(d);
            }
        }
        void AddImage()
        {
            Need();
            using (var f = new OpenFileDialog { Filter = "Bilder|*.png;*.jpg;*.jpeg;*.gif;*.bmp" })
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                if (new FileInfo(f.FileName).Length > 10 * 1024 * 1024) throw new InvalidOperationException("Bild ist größer als 10 MB.");
                var data = File.ReadAllBytes(f.FileName);
                string stem = Path.GetFileNameWithoutExtension(f.FileName).Replace('(', '_').Replace(')', '_').Replace('[', '_').Replace(']', '_');
                string ext = Path.GetExtension(f.FileName), name = stem + ext;
                for (int i = 2; doc.Current.Images.ContainsKey(name); i++) name = stem + "_" + i + ext;
                int pos = editor.SelectionStart;
                editor.Text = editor.Text.Insert(pos, "![" + name + "](bild:" + name + ")");
                var v = doc.Current.Edit("PC"); v.Text = EditorText; v.Images[name] = Db.AddBlob(data);
                doc.Commit(v); vault.Save(); BuildSide();
            }
        }

        string FieldState() { return string.Join("\u0001", CopyFields.Find(EditorText).ToArray()) + "\u0002" + CopyFields.Find(EditorText).Count; }

        // Rechte Spalte: Kopierfelder und Bilder
        void BuildSide()
        {
            side.SuspendLayout();
            foreach (Control c in side.Controls.Cast<Control>().ToArray()) c.Dispose();
            side.Controls.Clear();
            fieldState = FieldState();
            side.Controls.Add(new Label { Text = "Kopierfelder", Width = 260, Font = new Font("Segoe UI", 11f, FontStyle.Bold) });
            var fields = CopyFields.Find(EditorText);
            if (fields.Count == 0) side.Controls.Add(new Label { Text = "Tippe / im Text.", Width = 260 });
            for (int i = 0; i < fields.Count; i++)
            {
                int index = i;
                var box = new TextBox { Multiline = true, Width = 265, Height = 70, ScrollBars = ScrollBars.Vertical, Text = fields[i].Replace("\n", "\r\n"), ReadOnly = editor.ReadOnly };
                box.TextChanged += (s, e) =>
                {
                    loading = true;
                    editor.Text = CopyFields.Replace(EditorText, index, box.Text.Replace("\r\n", "\n")).Replace("\n", "\r\n");
                    fieldState = FieldState(); loading = false;
                };
                side.Controls.Add(box);
                side.Controls.Add(Ui.Button("📋 Kopieren", () =>
                {
                    if (box.Text.Length > 0) Clipboard.SetText(box.Text);
                    status.Text = "In die Zwischenablage kopiert.";
                }, true));
            }
            if (doc != null && doc.Current.Images.Count > 0)
            {
                side.Controls.Add(new Label { Text = "Bilder", Width = 260, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Margin = new Padding(3, 14, 3, 3) });
                foreach (var pair in doc.Current.Images)
                {
                    string name = pair.Key;
                    Bitmap bmp;
                    try { using (var ms = new MemoryStream(Db.Blobs[pair.Value])) using (var img = Image.FromStream(ms)) bmp = new Bitmap(img); }
                    catch (Exception) { side.Controls.Add(new Label { Text = name + " (nicht darstellbar)", Width = 260 }); continue; }
                    var pic = new PictureBox { Width = 265, Height = 150, SizeMode = PictureBoxSizeMode.Zoom, Image = bmp, Cursor = Cursors.Hand };
                    pic.Disposed += (s, e) => bmp.Dispose();
                    pic.Click += (s, e) =>
                    {
                        using (var f = Ui.Dialog(name, 900, 650))
                        {
                            f.MaximizeBox = true;
                            f.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = bmp });
                            Theme.Apply(f); f.ShowDialog();
                        }
                    };
                    side.Controls.Add(pic);
                    side.Controls.Add(new Label { Text = name, Width = 265, UseMnemonic = false });
                    if (!doc.Current.Deleted) side.Controls.Add(Ui.Button("Bild entfernen", () =>
                    {
                        editor.Text = editor.Text.Replace("![" + name + "](bild:" + name + ")", "");
                        var v = doc.Current.Edit("PC"); v.Text = EditorText; v.Images.Remove(name);
                        doc.Commit(v); vault.Save(); BeginInvoke(new Action(BuildSide));
                    }));
                }
            }
            Theme.Apply(side);
            side.ResumeLayout();
        }

        // ---------- @ und / ----------
        void UpdatePopup()
        {
            popup.Visible = false;
            if (editor.ReadOnly) return;
            string t = editor.Text;
            int caret = Math.Min(editor.SelectionStart, t.Length);
            var choices = new List<Choice>();
            if (caret > 0 && t[caret - 1] == '/' && (caret == 1 || char.IsWhiteSpace(t[caret - 2])))
            {
                tokenStart = caret - 1; tokenKind = "/";
                choices.Add(new Choice { Label = "📋 Kopierfeld einfügen" });
            }
            else
            {
                int at = caret > 0 ? t.LastIndexOf('@', caret - 1) : -1;
                if (at < 0 || caret - at > 31 || (at > 0 && char.IsLetterOrDigit(t[at - 1]))) return;
                string q = t.Substring(at + 1, caret - at - 1);
                if (q.Contains("\n") || q.StartsWith(" ") || q.Contains("@")) return;
                tokenStart = at; tokenKind = "@";
                if (nameCache == null || namesAt != at)
                {
                    namesAt = at;
                    nameCache = Db.MentionIndex().Where(p => Db.People.Any(x => !x.Deleted && string.Equals(x.Name, p.Key, StringComparison.OrdinalIgnoreCase))
                        || p.Value.Any(m => m.Doc != doc)).Select(p => p.Key).ToList();
                }
                var names = nameCache;
                foreach (var n in names.Where(n => n.StartsWith(q, StringComparison.CurrentCultureIgnoreCase)).Take(8))
                    choices.Add(new Choice { Label = "@" + n, Value = n });
                bool exact = choices.Any(c => string.Equals(c.Value, q, StringComparison.OrdinalIgnoreCase));
                // Neu anlegen nur für ein einzelnes Wort; Namen mit Leerzeichen über „Personen @“
                if (q.Length > 0 && !exact && q.All(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-'))
                    choices.Add(new Choice { Label = "+ „" + q + "“ als Person merken", Value = q });
            }
            if (choices.Count == 0) return;
            popup.Items.Clear(); popup.Items.AddRange(choices.ToArray()); popup.SelectedIndex = 0;
            var p0 = editor.GetPositionFromCharIndex(Math.Max(0, caret - 1));
            var pt = PointToClient(editor.PointToScreen(new Point(p0.X, p0.Y + editor.Font.Height + 4)));
            popup.Location = new Point(Math.Max(0, Math.Min(pt.X, ClientSize.Width - popup.Width)), Math.Max(0, Math.Min(pt.Y, ClientSize.Height - popup.Height)));
            popup.Visible = true; popup.BringToFront();
        }
        void EditorKey(object s, KeyEventArgs e)
        {
            if (!popup.Visible) return;
            if (e.KeyCode == Keys.Down) popup.SelectedIndex = Math.Min(popup.SelectedIndex + 1, popup.Items.Count - 1);
            else if (e.KeyCode == Keys.Up) popup.SelectedIndex = Math.Max(popup.SelectedIndex - 1, 0);
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab) Accept();
            else if (e.KeyCode == Keys.Escape) popup.Visible = false;
            else { if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right) popup.Visible = false; return; }
            e.SuppressKeyPress = true; e.Handled = true;
        }
        void Accept()
        {
            var c = popup.SelectedItem as Choice;
            if (c == null) return;
            popup.Visible = false;
            int caret = editor.SelectionStart;
            if (caret < tokenStart) return;
            loading = true;
            editor.Select(tokenStart, caret - tokenStart);
            if (tokenKind == "@")
            {
                editor.SelectedText = "@" + c.Value + " ";
                Db.SetPerson(c.Value, false); vault.Save(); nameCache = null;
                loading = false; editor.Focus();
            }
            else
            {
                string before = editor.Text.Substring(0, tokenStart);
                int index = CopyFields.Find(before.Replace("\r\n", "\n")).Count;
                string lead = before.Length == 0 || before.EndsWith("\n") ? "" : "\r\n";
                editor.SelectedText = lead + CopyFields.Open + "\r\n" + CopyFields.Close + "\r\n";
                loading = false; BuildSide();
                var boxes = side.Controls.OfType<TextBox>().ToList();
                if (index < boxes.Count) boxes[index].Focus();
            }
        }

        // ---------- Verlauf ----------
        void ShowHistory()
        {
            if (doc == null) return;
            Commit();
            var d = doc;
            var versions = new List<DocVersion>(d.History) { d.Current };
            versions.Reverse();
            using (var f = Ui.Dialog("Verlauf – " + d.Current.Name, 1000, 620))
            {
                f.MaximizeBox = true;
                var lb = new ListBox { Dock = DockStyle.Left, Width = 360, IntegralHeight = false, HorizontalScrollbar = true };
                foreach (var v in versions)
                    lb.Items.Add(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(v.Time).ToLocalTime().ToString("dd.MM.yy HH:mm:ss") + "  " + v.Device + "  " + v.Hash.Substring(0, 8)
                        + (v == d.Current ? "  ● aktuell" : v.Hash == d.Current.Hash ? "  = identisch" : "") + (v.Deleted ? "  🗑" : ""));
                var text = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 10.5f) };
                lb.SelectedIndexChanged += (s, e) =>
                {
                    var v = versions[lb.SelectedIndex];
                    string head = "SHA-256 gewählt:  " + v.Hash + "\nSHA-256 aktuell:  " + d.Current.Hash + "\n"
                        + (v.Hash == d.Current.Hash ? "Hashes gleich: Inhalt identisch" : "Hashes verschieden: Inhalt weicht ab") + "\n"
                        + "Name: " + v.Name + "   Bilder: " + string.Join(", ", v.Images.Keys.ToArray()) + "\n\n"
                        + "Vergleich ( -  nur in alter Fassung,  +  nur in aktueller ):\n\n";
                    text.Text = (head + Diff.Lines(v.Text, d.Current.Text)).Replace("\n", "\r\n");
                    text.Select(0, 0);
                };
                var restore = Ui.Button("Gewählte Version wiederherstellen", () =>
                {
                    if (lb.SelectedIndex < 0) return;
                    var old = versions[lb.SelectedIndex];
                    var v = old.Edit("PC"); v.Deleted = false; v.Time = Math.Max(Db.Now(), d.Current.Time + 1);
                    var clash = Db.FindByName(v.Name);
                    if (clash != null && clash != d) v.Name = Db.FreeName(v.Name);
                    if (!d.Commit(v)) { Ui.Info("Diese Version ist bereits aktuell."); return; }
                    vault.Save(); f.Close();
                }, true);
                restore.Dock = DockStyle.Bottom;
                f.Controls.Add(text); f.Controls.Add(lb); f.Controls.Add(restore);
                Theme.Apply(f); lb.SelectedIndex = 0; f.ShowDialog();
            }
            if (!d.Current.Deleted) Show_(d); else Open(d);
        }

        // ---------- Personen ----------
        void ShowPeople()
        {
            Commit();
            Mention target = null;
            using (var f = Ui.Dialog("Personen und Erwähnungen", 960, 560))
            {
                f.MaximizeBox = true;
                var names = new ListBox { Dock = DockStyle.Left, Width = 280, IntegralHeight = false };
                var hits = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
                var keys = new List<string>(); var current = new List<Mention>();
                SortedDictionary<string, List<Mention>> idx = null;
                Action fill = () =>
                {
                    idx = Db.MentionIndex(); keys.Clear(); names.Items.Clear(); hits.Items.Clear(); current.Clear();
                    foreach (var p in idx) { keys.Add(p.Key); names.Items.Add("@" + p.Key + "  (" + p.Value.Count + ")"); }
                };
                names.SelectedIndexChanged += (s, e) =>
                {
                    hits.Items.Clear(); current.Clear();
                    if (names.SelectedIndex < 0) return;
                    foreach (var m in idx[keys[names.SelectedIndex]].OrderByDescending(x => x.Doc.Current.Time))
                    {
                        current.Add(m); hits.Items.Add(m.Doc.Current.Name + "  · Zeile " + m.Line + ":  " + m.Text);
                    }
                };
                hits.DoubleClick += (s, e) => { if (hits.SelectedIndex >= 0) { target = current[hits.SelectedIndex]; f.Close(); } };
                var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
                bar.Controls.Add(Ui.Button("+ Person", () =>
                {
                    var r = Ui.Ask("Neue Person", new[] { "Name (Leerzeichen erlaubt)" });
                    if (r == null) return;
                    Db.SetPerson(r[0], false); vault.Save(); fill();
                }, true));
                bar.Controls.Add(Ui.Button("Aus Liste entfernen", () =>
                {
                    if (names.SelectedIndex < 0) return;
                    Db.SetPerson(keys[names.SelectedIndex], true); vault.Save(); fill();
                }));
                bar.Controls.Add(new Label { AutoSize = true, Margin = new Padding(8, 10, 3, 3), Text = "Doppelklick öffnet die Textstelle. Namen, die noch im Text stehen, bleiben sichtbar." });
                f.Controls.Add(hits); f.Controls.Add(names); f.Controls.Add(bar);
                fill(); Theme.Apply(f); f.ShowDialog();
            }
            if (target == null) return;
            Show_(target.Doc);
            int pos = 0; var lines = editor.Lines;
            for (int i = 0; i < target.Line - 1 && i < lines.Length; i++) pos += lines[i].Length + 2;
            editor.Focus();
            if (target.Line - 1 < lines.Length) editor.Select(Math.Min(pos, editor.TextLength), lines[target.Line - 1].Length);
            editor.ScrollToCaret();
        }

        void ChangePassword()
        {
            Commit();
            var r = Ui.Ask("Passwort ändern", new[] { "Aktuelles Passwort" }, null, new[] { true });
            if (r == null) return;
            if (r[0] != vault.Password) throw new InvalidOperationException("Das aktuelle Passwort ist falsch.");
            if (Program.SetupPassword(vault, "Neues Passwort")) Ui.Info("Geändert. Setze auf dem Handy dasselbe Passwort, sonst klappt der Sync nicht.");
        }

        // ---------- Sync ----------
        static string Addresses()
        {
            var l = new List<string>();
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in n.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                        l.Add(a.Address + ":" + SyncServer.DefaultPort + "   (" + n.Name + ")");
            }
            return string.Join("\r\n", l.ToArray());
        }
        void Sync()
        {
            Commit();
            using (var f = Ui.Dialog("Sync", 480, 270))
            {
                var info = new Label { Left = 16, Top = 12, Width = 448, Height = 44, Text = "Server läuft. Tippe auf dem Handy auf „Sync“ und gib diese Adresse ein (gleiches WLAN):" };
                var ips = new TextBox { Left = 16, Top = 62, Width = 448, Height = 90, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Text = Addresses(), Font = new Font("Consolas", 11f) };
                var state = new Label { Left = 16, Top = 162, Width = 448, Height = 56, Text = "Warte auf das Handy …", UseMnemonic = false };
                var close = new Button { Left = 344, Top = 224, Width = 120, Height = 32, Text = "Abbrechen", DialogResult = DialogResult.Cancel };
                f.Controls.AddRange(new Control[] { info, ips, state, close }); f.CancelButton = close;
                Theme.Apply(f);
                bool open = true;
                var server = new SyncServer(vault.Password,
                    () => (byte[])Invoke(new Func<byte[]>(() => Db.Serialize())),
                    data => (string)Invoke(new Func<string>(() =>
                    {
                        if (!open) throw new InvalidOperationException("Sync abgebrochen");
                        var res = Db.Merge(Db.Deserialize(data)); vault.Save(); return res.ToString();
                    })),
                    (ok, msg) => BeginInvoke(new Action(() =>
                    {
                        if (!open) return;
                        state.Text = (ok ? "✔ " : "✖ ") + msg + "\nDer Server ist aus."; close.Text = "Schließen";
                    })));
                f.Shown += (s, e) =>
                {
                    try { server.Start(SyncServer.DefaultPort); }
                    catch (SocketException ex) { state.Text = "Server konnte nicht starten: " + ex.Message; }
                };
                f.ShowDialog(this);
                open = false; server.Stop();
            }
            Open(doc != null && Db.Docs.Contains(doc) && !doc.Current.Deleted ? doc : Visible_().FirstOrDefault());
        }
    }
}
