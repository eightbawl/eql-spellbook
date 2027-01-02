using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// A window with its own tip box.
interface ITipHost { TipBox TipPlace { get; } }
/// Something with a picture for the tip box.
interface ITipPic { Bitmap TipPic { get; } }
/// Tips for the main window show in a box at its top right. Other windows, and a main window too small for the box, still get pop-ups.
static class Rich {
  const TextFormatFlags F = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine; static readonly System.Text.RegularExpressions.Regex Num = new System.Text.RegularExpressions.Regex(@"\((instant|[\d.,]+(%| sec| min| hr( \d+ min)?)?)\)");
  /// A spell's own text, where a number in parentheses is what the player's upgrades make it.
  public static bool Is(string t) { return t.IndexOf(Mark) >= 0 || t.IndexOf("\nBefore gear: ", StringComparison.Ordinal) > 0 || t.StartsWith("Level ", StringComparison.Ordinal) && t.IndexOf("Before gear: ", StringComparison.Ordinal) > 0; }
  const char Mark = '\u0001';
  /// Puts a warning under a spell's level, or under its name. It's drawn in red.
  public static string Red(string about, string warn) { if (warn == "") return about; int k = about.IndexOf('\n'); if (k > 0 && (about.IndexOf("Level ", k, StringComparison.Ordinal) == k + 1 || about.IndexOf("Not one of", k, StringComparison.Ordinal) == k + 1)) { int e = about.IndexOf('\n', k + 1); k = e < 0 ? about.Length : e; } else if (k < 0) k = about.Length; return about.Substring(0, k) + "\n" + Mark + warn + about.Substring(k); }
  /// Writes it with those numbers in green, wrapped to the width. Returns how much room it takes.
  public static Size Draw(Graphics g, string t, Font f, Rectangle r, Color ink, Color good, bool on) { int lh = TextRenderer.MeasureText(g, "Ag", f, new Size(999, 99), F).Height, y = r.Y, wide = 0; Func<string,int> w = x => x == "" ? 0 : TextRenderer.MeasureText(g, x, f, new Size(9999, 99), F).Width; int sp = Math.Max(2, w("a b") - w("ab"));
    foreach (var line0 in t.Split('\n')) { bool red = line0.Length > 0 && line0[0] == Mark; string line = red ? line0.Substring(1) : line0; var green = new bool[line.Length + 1]; foreach (System.Text.RegularExpressions.Match m in Num.Matches(line)) for (int i = m.Index; i < m.Index + m.Length; i++) green[i] = true; int x = r.X, at = 0; foreach (var word in line.Split(' ')) { int ww = w(word); if (x > r.X && ww > 0 && x + ww > r.X + r.Width) { x = r.X; y += lh; } int from = 0; while (from < word.Length) { int to = from; while (to < word.Length && green[at + to] == green[at + from]) to++; string p = word.Substring(from, to - from); if (on) TextRenderer.DrawText(g, p, f, new Point(x, y), red ? Th.Bad : green[at + from] ? good : ink, F); x += w(p); from = to; } wide = Math.Max(wide, x - r.X); x += sp; at += word.Length + 1; } y += lh; }
    return new Size(wide, y - r.Y); }
}
static class Tips {
  static readonly HashSet<ToolTip> known = new HashSet<ToolTip>();
  static TipBox Box(Control c) { var m = c == null ? null : c.FindForm() as ITipHost; return m == null || m.TipPlace == null || !m.TipPlace.On ? null : m.TipPlace; }
  const TextFormatFlags F = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left; static Font font;
  static Size Fit(string x) { if (font == null) font = new Font("Segoe UI", 9.5f); if (Rich.Is(x)) using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) return Rich.Draw(g, x, font, new Rectangle(0, 0, Th.Z(460), 9999), Th.Ink, Th.Up, false) + new Size(Th.Z(4), 0); return TextRenderer.MeasureText(x, font, new Size(Th.Z(460), 9999), F); }
  /// Pop-ups are drawn here, because Windows ignores the colors on its own ones. The main window cancels them and uses the box.
  public static void Hook(ToolTip t) { if (!known.Add(t)) return; t.OwnerDraw = true;
    t.Popup += (s, e) => { if (Box(e.AssociatedControl) != null) { e.Cancel = true; return; } var z = Fit(t.GetToolTip(e.AssociatedControl)); e.ToolTipSize = new Size(z.Width + Th.Z(20), z.Height + Th.Z(14)); };
    t.Draw += (s, e) => { var r = e.Bounds; using (var b = new SolidBrush(Th.Card)) e.Graphics.FillRectangle(b, r); using (var p = new Pen(Th.Dim)) e.Graphics.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1); Fit(""); if (Rich.Is(e.ToolTipText)) Rich.Draw(e.Graphics, e.ToolTipText, font, new Rectangle(r.X + Th.Z(10), r.Y + Th.Z(7), r.Width - Th.Z(16), r.Height - Th.Z(10)), Th.Ink, Th.Up, true); else TextRenderer.DrawText(e.Graphics, e.ToolTipText, font, new Rectangle(r.X + Th.Z(10), r.Y + Th.Z(7), r.Width - Th.Z(16), r.Height - Th.Z(10)), Th.Ink, F); }; }
  public static void Set(ToolTip t, Control c, string text) { Hook(t); bool first = string.IsNullOrEmpty(t.GetToolTip(c)); t.SetToolTip(c, text); if (!first) return; c.MouseEnter += (s, e) => Now(c, t.GetToolTip(c)); c.MouseLeave += (s, e) => Off(c); }
  public static void Now(Control c, string text) { var b = Box(c); if (b != null) b.Say(c, text); }
  public static void Off(Control c) { var b = Box(c); if (b != null) b.Hush(c); }
}
class TipBox : Control {
  public bool On; public Func<string> Idle; public Func<Control,Bitmap> PicOf; string text = ""; Control from; Bitmap pic;
  public TipBox() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); TabStop = false; BackColor = Th.Card; Font = new Font("Segoe UI", 10f); }
  public void Say(Control c, string t) { from = c; var q = c as ITipPic; var p = q != null ? q.TipPic : PicOf != null ? PicOf(c) : null; if (text == t && pic == p) return; pic = p; text = t ?? ""; Invalidate(); }
  public void Hush(Control c) { if (from != c) return; from = null; if (text == "") return; text = ""; pic = null; Invalidate(); }
  const TextFormatFlags F = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.Left;
  protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(BackColor); var r = new Rectangle(Th.Z(10), Th.Z(7), Width - Th.Z(18), Height - Th.Z(12)); if (r.Width < 20 || r.Height < 20) return; bool big = Height >= Th.Z(215); /* a tall box gets bigger words and a bigger icon, as big as the whole tip can be */
    if (text == "") { using (var f = new Font(Font.FontFamily, big ? 11.5f : 9.5f)) TextRenderer.DrawText(g, Idle == null ? "" : Idle(), f, r, Th.Dim, F); return; }
    if (pic != null) { int s = Math.Min(Th.Z(big ? 64 : 48), r.Height), wide = s + Th.Z(10); Art.Paint(g, pic, new Rectangle(r.X, r.Y + Th.Z(2), s, s)); r.X += wide; r.Width -= wide; }
    // a spell starts with its name, and anything after a blank line is how to use it
    bool rich = Rich.Is(text); string body = text, hint = "", head = ""; int k = body.IndexOf("\n\n"); if (k > 0) { hint = body.Substring(k + 2); body = body.Substring(0, k); } k = body.IndexOf('\n'); if (k > 0 && (body.IndexOf("Level ", k, StringComparison.Ordinal) == k + 1 || body.IndexOf("Not one of", k, StringComparison.Ordinal) == k + 1 || body[k - 1] == ')')) { head = body.Substring(0, k); body = body.Substring(k + 1); } else if (k < 0 && hint != "" && body.EndsWith(")")) { head = body; body = ""; }
    for (int pass = 0; pass < 2; pass++) for (float z = big ? 13f : 10f; z >= (pass == 0 ? 9f : 8f); z -= .5f) { bool last = pass == 1 && z == 8f; using (var f = new Font(Font.FontFamily, z)) using (var b = new Font(Font.FontFamily, z + 1f, FontStyle.Bold)) using (var s = new Font(Font.FontFamily, Math.Min(11f, Math.Max(8f, z - 1f)))) {
      string h = pass == 0 ? hint : ""; Func<string,Font,int> tall = (t, q) => t == "" ? 0 : TextRenderer.MeasureText(g, t, q, new Size(r.Width, 9999), F).Height; int h1 = tall(head, b), h2 = rich ? Rich.Draw(g, body, f, new Rectangle(0, 0, r.Width - Th.Z(3), 9999), Th.Ink, Th.Up, false).Height : tall(body, f), h3 = tall(h, s), gap = h == "" ? 0 : Th.Z(5); if (h1 + h2 + gap + h3 > r.Height && !last) continue;
      if (head != "") TextRenderer.DrawText(g, head, b, new Rectangle(r.X, r.Y, r.Width, h1), Th.HueInk, F); if (rich) Rich.Draw(g, body, f, new Rectangle(r.X + Th.Z(3), r.Y + h1, r.Width - Th.Z(3), r.Height - h1), Th.Ink, Th.Up, true); else TextRenderer.DrawText(g, body, f, new Rectangle(r.X, r.Y + h1, r.Width, Math.Min(h2, r.Height - h1)), Th.Ink, F); if (h != "") TextRenderer.DrawText(g, h, s, new Rectangle(r.X, r.Y + h1 + h2 + gap, r.Width, h3), Th.Dim, F); return; } } }
}
/// Everything above the spells. The rows sit on the left, and the tip box gets what's left over on the right.
class HeadPanel : Panel {
  readonly FlowLayoutPanel[] rows; readonly TipBox box; readonly Control count; bool inside;
  public HeadPanel(TipBox b, Control c, params FlowLayoutPanel[] r) { box = b; count = c; rows = r; Dock = DockStyle.Fill; Margin = new Padding(0); Height = Th.Z(170); Controls.Add(b);
    foreach (var x in r) { x.Dock = DockStyle.None; x.AutoSize = false; x.WrapContents = true; x.Margin = new Padding(0); Controls.Add(x); foreach (Control q in x.Controls) if (q != c) { q.VisibleChanged += (s, e) => Again(); q.SizeChanged += (s, e) => Again(); } } }
  /// Springs take up a row's spare room, so what follows them ends at the right edge. Under starts at UnderAt when there is room.
  public Control[] Springs = new Control[0]; public Control Under; public int UnderAt; /* room above each row and below the last. It closes up when the window is short, so the spells stay readable */ public int[] Lead = new int[0]; Form form; int Gap(int i) { if (i >= Lead.Length) return 0; int h = form == null ? 0 : form.ClientSize.Height; double k = Math.Max(0, Math.Min(1, (h - Th.Z(780)) / (double)Th.Z(160))); return (int)(Th.Z(Lead[i]) * k); } protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); if (form != null || FindForm() == null) return; form = FindForm(); form.SizeChanged += (s, a) => PerformLayout(); PerformLayout(); } /* gaps between groups that close up when a row is too long */ public Control[] Soft = new Control[0]; readonly System.Collections.Generic.Dictionary<Control,int> low = new System.Collections.Generic.Dictionary<Control,int>(), full = new System.Collections.Generic.Dictionary<Control,int>();
  /// Lays the rows out now, and once more after Windows has caught up when something changed in the middle of it.
  bool asked; void Again() { if (!inside) { PerformLayout(); return; } if (asked || !IsHandleCreated) return; asked = true; BeginInvoke((Action)(() => { asked = false; PerformLayout(); })); }
  int Low(Control c) { int v; return low.TryGetValue(c, out v) ? v : c.Margin.Left; }
  /// The width a control is about to have. Windows sizes a button only after it shows, so its Width can still be an old one.
  static int Real(Control c) { return c.AutoSize ? Math.Max(c.PreferredSize.Width, c.MinimumSize.Width) : c.Width; }
  int Wide(Control c) { return Real(c) + Low(c) + c.Margin.Right; }
  int Need(FlowLayoutPanel r) { return r.Controls.Cast<Control>().Where(c => c != count && c.Visible).Sum(c => Wide(c)) + Th.Z(4); }
  static void Left1(Control c, int v) { if (c.Margin.Left != v) c.Margin = new Padding(v, c.Margin.Top, c.Margin.Right, c.Margin.Bottom); }
  /// Where a control starts in its row, going by the margins it has now.
  static int At(Control c) { int x = 0; foreach (Control q in c.Parent.Controls) { if (q == c) return x + c.Margin.Left; if (q.Visible) x += Real(q) + q.Margin.Horizontal; } return x; }
  void Spread(int w) { foreach (var c in Springs.Concat(new[]{Under}).Concat(Soft).Distinct().Where(c => c != null)) { if (!full.ContainsKey(c)) full[c] = c.Margin.Left; low[c] = full[c]; } foreach (var r in rows) if (Need(r) > w) foreach (var c in Soft) if (c.Parent == r) low[c] = Th.Z(4); foreach (var c in low.Keys) Left1(c, low[c]);
    foreach (var r in rows) { int spare = w - Need(r) - (count.Parent == r && count.Visible ? count.PreferredSize.Width + count.Margin.Horizontal : 0); if (spare <= 0) continue; if (Under != null && Under.Parent == r && Under.Visible) { int d = Math.Min(spare, UnderAt - At(Under)); if (d > 0) { Left1(Under, low[Under] + d); spare -= d; } } var s = Springs.Where(c => c.Parent == r && c.Visible).ToList(); for (int i = 0; i < s.Count; i++) { int d = spare / (s.Count - i); Left1(s[i], low[s[i]] + d); spare -= d; } } }
  protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); if (inside || Width < 50) return; inside = true; try { foreach (var x in full) low[x.Key] = x.Value; int gap = Th.Z(8), left = rows.Max(r => Need(r)), tip = Math.Min(Th.Z(405), Width - left - gap); bool on = tip >= Th.Z(300); if (box.On != on) { box.On = on; box.Visible = on; } bool show = !on && Need((count.Parent as FlowLayoutPanel) ?? rows[0]) + count.PreferredSize.Width + count.Margin.Horizontal <= Width; if (count.Visible != show) count.Visible = show;
      int w = on ? Width - tip - gap : Width, y = 0, at = 0; Spread(w); foreach (var r in rows) { y += Gap(at++); bool wrap = Need(r) > w; if (r.WrapContents != wrap) r.WrapContents = wrap; int h = r.GetPreferredSize(new Size(w, 0)).Height; r.SetBounds(0, y, w, h); y += h; } y += Gap(at); if (on) box.SetBounds(Width - tip - Th.Z(2), Th.Z(4), tip, y - Th.Z(4)); if (Height != y) Height = y; } finally { inside = false; } }
}
}
