using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Asks what to do when the player already has something with the same name.
class ClashDialog : DarkForm {
  public int Choice = -1; public string NewName;
  public ClashDialog(string title, string text, string[] gems, string note, string yes, string nameLabel, string no, Func<string,string> check) {
    Text = title; BackColor = Th.Bg; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false; ShowIcon = false; int y = Th.Z(16), x = Th.Z(18), w = Th.Z(500);
    Func<Label,int> put = l => { int h = TextRenderer.MeasureText(l.Text, l.Font, new Size(w - Th.Z(8), 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Th.Z(6); l.AutoSize = false; l.UseMnemonic = false; l.Size = new Size(w, h); l.Location = new Point(x, y); Controls.Add(l); return h; };
    y += put(Th.Lbl(text, Th.Ink, 10.5f)) + Th.Z(10);
    if (gems != null) { var box = new Panel { BackColor = Th.Card, Location = new Point(x, y), Size = new Size(w, Th.Z(7 * 22 + 12)) }; for (int i = 0; i < 14; i++) { var l = Th.Lbl((i + 1) + "   " + (gems[i] ?? "empty"), gems[i] == null ? Th.Dim : Th.Ink, 9.5f); l.UseMnemonic = false; l.Location = new Point(Th.Z(12 + (i % 2) * 245), Th.Z(6 + (i / 2) * 22)); box.Controls.Add(l); } Controls.Add(box); y += box.Height + Th.Z(10); }
    if (note != "") y += put(Th.Lbl(note, Th.Dim, 9.5f)) + Th.Z(12);
    var err = Th.Lbl("", Th.Bad, 9f); TextBox tb = null; Action<Button,int> add = (b, c) => { b.Location = new Point(x, y); b.Click += (s, e) => { Choice = c; DialogResult = DialogResult.OK; }; Controls.Add(b); y += b.PreferredSize.Height + Th.Z(8); };
    if (nameLabel != null) { y += put(Th.Lbl(nameLabel, Th.Ink, 10f)) + Th.Z(4); if (check != null) { tb = new TextBox { MaxLength = 12, Width = Th.Z(190), CharacterCasing = CharacterCasing.Upper, Location = new Point(x + Th.Z(2), y + Th.Z(5)) }; Controls.Add(tb); } var use = Th.Btn(check != null ? "Use This Name" : "Keep Both", true); use.Location = new Point(check != null ? x + Th.Z(204) : x, y); use.Click += (s, e) => { if (check != null) { var m = check(tb.Text.Trim()); if (m != null) { err.Text = m; tb.Focus(); return; } NewName = tb.Text.Trim(); } Choice = 1; DialogResult = DialogResult.OK; }; Controls.Add(use); y += use.PreferredSize.Height + Th.Z(4); err.AutoSize = false; err.Size = new Size(w, Th.Z(34)); err.Location = new Point(x, y); Controls.Add(err); y += Th.Z(36); if (tb != null) { ActiveControl = tb; AcceptButton = use; } }
    var r = new FlowLayoutPanel { Location = new Point(x - Th.Z(4), y), Size = new Size(w + Th.Z(8), Th.Z(46)), WrapContents = false }; var by = Th.Btn(yes, false); by.Click += (s, e) => { Choice = 0; DialogResult = DialogResult.OK; }; var bn = Th.Btn(no, false); bn.Click += (s, e) => { Choice = 2; DialogResult = DialogResult.OK; }; var bc = Th.Btn("Cancel", false); bc.DialogResult = DialogResult.Cancel; r.Controls.Add(by); r.Controls.Add(bn); r.Controls.Add(bc); Controls.Add(r); CancelButton = bc; y += Th.Z(52); ClientSize = new Size(w + 2 * x, y);
    Th.Tip(bc, "Stops here. Nothing is saved.");
  }
}
partial class Main {
  string Rec(int lo, string key) { return "saved." + Who + "." + lo + "." + key; }
  string Theirs(int lo, string key) { return "theirs." + Who + "." + lo + "." + key; }
  /// Rules for one loadout. Old names don't apply where the player chose to keep their own set.
  Rules Eff(int lo) { var r = Eff(); r.Me = Who.Split('_')[0]; r.Lo = lo; r.Al = Alias.Any(Who); r.OldNames.RemoveAll(o => { int i = o.IndexOf(' '); if (i < 0) return true; string t = st[Theirs(lo, o.Substring(0, i))]; return t != "" && t.Equals(o.Substring(i + 1), StringComparison.OrdinalIgnoreCase); }); return r; }
  /// Everything that would clash with what the player already has. Returns false if they cancel.
  bool Clashes(List<SetList> sets, HashSet<string> noBtn, Dictionary<string,int[]> spots) {
    foreach (var s in sets.ToList()) { var c = customs.FirstOrDefault(q => q.Key == s.Name); string key = s.Name;
      for (int guard = 0; guard < 6; guard++) { var text = Data.L1.GetString(File.ReadAllBytes(LoFile)); Dictionary<string,string> z; var have = Loadout.Read(text, out z); var r = Eff(Lo); string name = r.NameOf(key);
        // 1. a spell set with this name that this program didn't save, or that was changed in the game
        var at = c != null ? null : r.Find(key, have.Keys); if (at != null) { var now = string.Join(",", have[at]); var neu = string.Join(",", s.G.Select(p => p == null ? "-1" : p.S.Id.ToString()).ToArray()); string was = st[Rec(Lo, key)];
          if (!batch && now != was && now != neu && have[at].Any(g => g != "-1")) { bool first = was == "", old = r.IsOld(key, at); var gems = have[at].Select(g => { int id; if (!int.TryParse(g, out id) || id < 1) return null; var sp = all == null ? null : all.FirstOrDefault(q => q.Id == id); return sp == null ? "spell " + id : sp.Name; }).ToArray();
            using (var d = new ClashDialog("You already have a " + at + " set", first ? "Loadout " + Lo + " already has a spell set called " + at + ", and this program has no record of saving it. This is what's in it:" : "The " + at + " set in loadout " + Lo + " has been changed in the game since this program last saved it. This is what's in it now:", gems, "Replacing it puts the new spells in its place. A backup is made first.", "Replace it", !first ? null : old ? "Or keep yours, and add the new one as " + name + ":" : "Or keep yours, and give the new one a different name:", "Don't save this set", old ? (Func<string,string>)null : v => FreshName(v, key, have.Keys))) {
              if (d.ShowDialog(this) != DialogResult.OK) return false; if (d.Choice == 2) { sets.Remove(s); break; } if (d.Choice == 1) { st[Theirs(Lo, key)] = at; if (!old) Fresh(key, d.NewName); st.Save(); continue; } } } }
        // 2. a macro with this name that does something else
        int[] w; spots.TryGetValue(key, out w); if (w != null && !noBtn.Contains(key)) { var bars = new Bars(text, r); var o = bars.Where(key) != null || bars.HasMacro(key) ? null : bars.Other(name, key); if (o != null && st["macrook." + Who + "." + key] != name) { int k = MacroAsk(name, o, v => c != null ? NameCheck(v, key, c.All) : FreshName(v, key, have.Keys)); if (k < 0) return false; if (k == 2) noBtn.Add(key); else if (k == 0) { st["macrook." + Who + "." + key] = name; } else { if (c != null) { NewName(c, picked); KeepCustoms(); } else Fresh(key, picked); continue; } } }
        break; } }
    return true; }
  string picked;
  int MacroAsk(string name, string lines, Func<string,string> check) { using (var d = new ClashDialog("You already have a " + name + " macro", "You already have a macro called " + name + " that does something else:\n\n" + lines, null, "It won't be changed either way. If you keep both, you'll have two called " + name + ".", "Keep both", "Give the new one a different name:", "Don't add the button", check)) { if (d.ShowDialog(this) != DialogResult.OK) return -1; picked = d.NewName; return d.Choice; } }
  string FreshName(string v, string key, IEnumerable<string> have) { var m = NameCheck(v, key, true); if (m != null) return m; var h = have.FirstOrDefault(x => x.StartsWith(v, StringComparison.OrdinalIgnoreCase) || v.StartsWith(x, StringComparison.OrdinalIgnoreCase)); return h == null ? null : h.Equals(v, StringComparison.OrdinalIgnoreCase) ? "This loadout already has a set called " + h + " too. Pick another name." : v + " starts the same way as your " + h + " set, so the game could load the wrong one. Pick another name."; }
  /// Gives one of the program's own sets a new name without touching a set the player made.
  void Fresh(string key, string v) { string was = rules.NameOf(key); if (v == Rules.Default(key)) rules.SetName.Remove(key); else rules.SetName[key] = v; if (st.Any("saved." + Who + ".", "." + key)) { var o = key + " " + was; rules.OldNames.Remove(o); rules.OldNames.Add(o); } rules.InUse = true; SaveRules(); Titles(); }
  Dictionary<string,string> lastRec = new Dictionary<string,string>();
  /// Remember what was saved, so the program knows its own sets from the player's.
  void Record(List<SetList> sets) { lastRec.Clear(); try { Dictionary<string,string> z; var have = Loadout.Read(Data.L1.GetString(File.ReadAllBytes(LoFile)), out z); var r = Eff(Lo); foreach (var s in sets) { var at = r.Find(s.Name, have.Keys); if (at == null) continue; var k = Rec(Lo, s.Name); lastRec[k] = st[k]; st[k] = string.Join(",", have[at]); } if (B != null) { var fk = ForKey(Lo); lastRec[fk] = st[fk]; var fl = "forlv." + Who + "." + Lo; lastRec[fl] = st[fl]; MadeFor(Lo, B.Cls, B.Level); } st.Save(); } catch { } }
}
}
