using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Text.RegularExpressions; using System.Windows.Forms;
namespace EqlSets {
/// The 20 colors the game offers when you edit a macro, in its own order. A macro keeps the number, not the color.
static class Tints {
  public static readonly Color[] All = new[]{0xF0F0F0,0xF0B400,0x008000,0xB46400,0x000080,0xF000F0,0x808080,0xE0E0E0,0x828200,0x606060,0x000000,0x8C0000,0xA0A0A0,0xF00000,0x00F000,0xF0F000,0x0000F0,0x0064F0,0x00F0F0,0x800080}.Select(x => Color.FromArgb(255, x >> 16 & 255, x >> 8 & 255, x & 255)).ToArray();
  public static readonly string[] Names = {"white","orange","green","brown","navy","pink","gray","light gray","olive","dark gray","black","dark red","silver","red","bright green","yellow","blue","sky blue","light blue","purple"};
}
public partial class Bars {
  /// The color number the player picked for a macro, or -1 when they haven't picked one.
  public static Func<string,int> Tint = k => -1;
  /// What a macro is, the same on every loadout: the set it loads, or its name. "" for one with no name.
  string Ident(Dictionary<string,string> s) { foreach (var k in Names.Concat(R.SetName.Keys).Distinct()) if (Loads(s, k)) return k; string n; return s.TryGetValue("Name", out n) && n.Trim() != "" ? "N:" + Uri.EscapeDataString(n.Trim().ToUpperInvariant()) : ""; }
  public string IdentOf(string button) { Dictionary<string,string> s; int id = MacroId(ValueOf(button)); return id >= 0 && soc.TryGetValue(SocKey(id), out s) ? Ident(s) : ""; }
  static int ColorOf(Dictionary<string,string> s) { string v; int n; return s.TryGetValue("Color", out v) && int.TryParse(v, out n) && n >= 0 && n < Tints.All.Length ? n : 0; }
  public int ColorAt(string button) { Dictionary<string,string> s; int id = MacroId(ValueOf(button)); return id >= 0 && soc.TryGetValue(SocKey(id), out s) ? ColorOf(s) : -1; }
  /// Every macro on this loadout and the colors it has now.
  public Dictionary<string,HashSet<int>> Colors() { var d = new Dictionary<string,HashSet<int>>(); foreach (var s in soc.Values) { var k = Ident(s); if (k == "") continue; HashSet<int> h; if (!d.TryGetValue(k, out h)) d[k] = h = new HashSet<int>(); h.Add(ColorOf(s)); } return d; }
  /// Gives macros the colors the player picked. Only their Color lines may change, and that's checked. Returns which macros changed.
  public List<string> Paint() { var did = new List<string>(); var before = L.ToList(); var set = new Dictionary<int,string>(); var put = new List<KeyValuePair<int,string>>();
    foreach (var kv in soc) { string k = Ident(kv.Value); int want = k == "" ? -1 : Tint(k); if (want < 0 || want >= Tints.All.Length) continue; string had; if (kv.Value.TryGetValue("Color", out had) ? had == want.ToString() : want == 0) continue; var q = kv.Key.Split('/'); string p = "Page" + q[0] + "Button" + q[1], sec = ""; int color = -1, name = -1; for (int i = 0; i < before.Count; i++) { var l = before[i]; if (l.StartsWith("[")) sec = l; else if (sec == "[Socials]") { if (l.StartsWith(p + "Color=")) color = i; else if (l.StartsWith(p + "Name=")) name = i; } }
      if (color >= 0) set[color] = p + "Color=" + want; else if (name >= 0) put.Add(new KeyValuePair<int,string>(name, p + "Color=" + want)); else continue; kv.Value["Color"] = want.ToString(); if (!did.Contains(k)) did.Add(k); }
    foreach (var x in set) L[x.Key] = x.Value; foreach (var x in put.OrderByDescending(x => x.Key)) L.Insert(x.Key + 1, x.Value);
    var rx = new Regex(@"^Page\d+Button\d+Color=\d*$"); int a = 0, b = 0, same = 0; while (b < L.Count) { if (a < before.Count && before[a] == L[b]) { a++; b++; same++; } else if (a < before.Count && set.ContainsKey(a) && rx.IsMatch(before[a]) && rx.IsMatch(L[b])) { a++; b++; } else if (rx.IsMatch(L[b]) && put.Any(x => x.Value == L[b])) b++; else break; } if (a != before.Count || b != L.Count || same != before.Count - set.Count) throw new Exception("Safety check failed while changing macro colors. Nothing was saved."); return did; }
}
/// The little square beside a set's name that shows its macro's color in the game.
class Swatch : Control {
  Color c = Color.Gray; bool hot; public Color Shade { get { return c; } set { if (c == value) return; c = value; Invalidate(); } }
  public void Press() { OnClick(EventArgs.Empty); }
  public Swatch() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Size = new Size(Th.Z(17), Th.Z(17)); Cursor = Cursors.Hand; }
  protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); } protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(Parent == null ? Th.Card : Th.Card); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var p = RoundBtn.Path(new RectangleF(1.5f, 1.5f, Width - 4, Height - 4), Th.Z(4))) { using (var b = new SolidBrush(c)) g.FillPath(b, p); using (var n = new Pen(hot ? Th.Hue : Th.Dim, 1.3f)) g.DrawPath(n, p); } }
}
/// Pick one of the game's colors for a macro.
class TintDialog : DarkForm {
  public int Value = -1;
  public TintDialog(string name, int now, string say = null) { Text = "Macro color"; BackColor = Th.Bg; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None; ClientSize = Th.Fit(438, 236); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false; ShowIcon = false;
    var t = Th.Lbl("Pick a color for " + name + ". " + (say ?? "These are the game's own colors, and it'll be the same on every loadout."), Th.Ink, 10f); t.AutoSize = false; t.UseMnemonic = false; t.Bounds = new Rectangle(Th.Z(14), Th.Z(12), Th.Z(410), Th.Z(42)); Controls.Add(t);
    var show = new Label { Text = name, AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.FromArgb(70, 74, 84), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Bounds = new Rectangle(Th.Z(18), Th.Z(184), Th.Z(150), Th.Z(36)) }; Action<int> look = i => { show.ForeColor = i < 0 ? Th.Ink : Tints.All[i]; }; look(now); Controls.Add(show);
    for (int i = 0; i < Tints.All.Length; i++) { int n = i; var b = new Button { FlatStyle = FlatStyle.Flat, BackColor = Tints.All[i], UseVisualStyleBackColor = false, AccessibleName = Tints.Names[i], Cursor = Cursors.Hand, Bounds = new Rectangle(Th.Z(18 + i % 10 * 40), Th.Z(66 + i / 10 * 48), Th.Z(36), Th.Z(40)) }; b.FlatAppearance.BorderColor = i == now ? Th.HueInk : Th.Hot; b.FlatAppearance.BorderSize = i == now ? Th.Z(3) : 1; b.FlatAppearance.MouseOverBackColor = b.FlatAppearance.MouseDownBackColor = Tints.All[i]; b.MouseEnter += (s, e) => look(n); b.MouseLeave += (s, e) => look(now); b.Click += (s, e) => { Value = n; DialogResult = DialogResult.OK; }; Th.Tip(b, char.ToUpper(Tints.Names[i][0]) + Tints.Names[i].Substring(1)); Controls.Add(b); }
    var no = Th.Btn("Cancel", false); no.DialogResult = DialogResult.Cancel; no.Location = new Point(Th.Z(340), Th.Z(184)); Controls.Add(no); CancelButton = no; ActiveControl = no; }
}
partial class Main {
  string TintKey(string id) { return "color." + Who + "." + id; }
  int TintOf(string id) { int v; return int.TryParse(st[TintKey(id)], out v) && v >= 0 && v < Tints.All.Length ? v : -1; }
  readonly Dictionary<string,KeyValuePair<string,Dictionary<string,HashSet<int>>>> tintSeen = new Dictionary<string,KeyValuePair<string,Dictionary<string,HashSet<int>>>>(); List<int> tintOwe = new List<int>();
  /// The macros in a loadout file and their colors. Kept until the file or the set names change.
  Dictionary<string,HashSet<int>> TintsIn(int n, string file) { try { var r = Eff(n); string key = File.GetLastWriteTimeUtc(file).Ticks + "|" + string.Join("|", Rules.Keys.Select(k => r.NameOf(k)).Concat(r.SetName.Select(x => x.Key + x.Value)).ToArray()); KeyValuePair<string,Dictionary<string,HashSet<int>>> v; if (tintSeen.TryGetValue(file, out v) && v.Key == key) return v.Value; var d = new Bars(Data.L1.GetString(File.ReadAllBytes(file)), r).Colors(); tintSeen[file] = new KeyValuePair<string,Dictionary<string,HashSet<int>>>(key, d); return d; } catch { return new Dictionary<string,HashSet<int>>(); } }
  /// Loadouts where a macro doesn't have the color the player picked yet.
  void TintDue() { var l = new List<int>(); if (st.Any("color." + Who + ".", "")) foreach (var kv in LoFiles()) if (TintsIn(kv.Key, kv.Value).Any(x => { int w = TintOf(x.Key); return w >= 0 && (x.Value.Count > 1 || !x.Value.Contains(w)); })) l.Add(kv.Key); tintOwe = l; }
  /// The color a set's macro has: the one picked here, the one it has in the game, or the one a new macro gets.
  int TintNow(string id) { int w = TintOf(id); if (w >= 0) return w; HashSet<int> h; if (Lo > 0 && TintsIn(Lo, LoFile).TryGetValue(id, out h)) return h.First(); return Array.IndexOf(FourKeys, id) >= 0 ? 14 : 1; }
  void Swatches() { if (Lo == 0 || Who == "" || mine == null) return; int i = 0; foreach (var p in Four) Dyed(p, FourKeys[i++]); foreach (var kv in cp) Dyed(kv.Value, kv.Key); }
  void Dyed(SetPanel p, string id) { int n = TintNow(id); p.Dye.Shade = Tints.All[n]; p.DyeName(Tints.Names[n]); }
  void PickTint(string id, string name) { if (busy || mine == null || Lo == 0) return; using (var d = new TintDialog(name, TintNow(id))) { if (d.ShowDialog(this) != DialogResult.OK) return; st[TintKey(id)] = d.Value.ToString(); st.Save(); Owed(); Refresh2(); Swatches(); bool any = LoFiles().Any(f => TintsIn(f.Key, f.Value).ContainsKey(id)); Say(name + "'s button will be " + Tints.Names[d.Value] + " in the game." + (tintOwe.Count > 0 ? " Click Save All Loadouts to put it on " + (tintOwe.Count == 1 ? "loadout " + tintOwe[0] : "all " + tintOwe.Count + " that need it") + "." : any ? " It already is on every loadout." : " It gets that color when its button is made."), Th.Ok); } }
  /// Undoing a save also forgets the colors that save put in, so they don't come right back.
  Dictionary<string,string> TintRec(IEnumerable<string> ids) { return ids.Distinct().ToDictionary(k => TintKey(k), k => ""); }
  readonly Dictionary<string,string> undone = new Dictionary<string,string>();
  void Back(KeyValuePair<string,string> x) { if (x.Key.StartsWith("color.") && st[x.Key] != "") undone[x.Key] = st[x.Key]; st[x.Key] = x.Value; }
  /// A color that's still on another loadout from an earlier save stays picked, so the ones just undone can get it again.
  void TintBack() { string head = TintKey(""); foreach (var x in undone) if (x.Key.StartsWith(head)) { int n; string id = x.Key.Substring(head.Length); if (int.TryParse(x.Value, out n) && LoFiles().Any(f => { HashSet<int> h; return TintsIn(f.Key, f.Value).TryGetValue(id, out h) && h.Contains(n); })) st[x.Key] = x.Value; } undone.Clear(); }
  /// Saves only macro colors on one loadout. Its spell sets and buttons aren't touched.
  Kept TintSave(int n, string file) { var did = new List<string>(); var r = Eff(n); var bak = Loadout.Save(file, new List<SetList>(), BakDir, r, x => { var q = new Bars(x, r); did = q.Paint(); return q.Text; }, null, true); return new Kept { File = file, Bak = bak, New = File.ReadAllBytes(file), Rec = TintRec(did) }; }
  void TintOnly() { if (!Closed(new[]{LoFile})) { Say("Nothing was saved.", Th.HueInk); return; } try { var k = TintSave(Lo, LoFile); lastBak = k.Bak; lastFile = k.File; lastNew = k.New; many.Clear(); lastRec.Clear(); foreach (var x in k.Rec) lastRec[x.Key] = x.Value; Owed(); Say("Macro colors saved. " + Next(new[]{Lo}), Th.Ok); } catch (Exception e) { MessageBox.Show(this, e.Message, Text); } Refresh2(); }
}
}
