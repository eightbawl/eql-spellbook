using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.Globalization; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// The program's one color: borders, lit buttons, words you can click and the damage meter. The player can pick their own.
static partial class Th {
  public static readonly Color Teal = Color.FromArgb(53, 181, 201); public static readonly Color StarGold = Color.FromArgb(224, 184, 96);
  /// Numbers a player's upgrades made better. The same bright green the game uses for macros.
  public static readonly Color Up = Color.FromArgb(0, 240, 0);
  public static Color Hue = Teal, HueInk = Teal, OnHue = Color.FromArgb(6, 33, 42), HueDim = Mix(Teal, Bg, .62f);
  public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
  static double Lin(int v) { double x = v / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); }
  static double Lum(Color c) { return .2126 * Lin(c.R) + .7152 * Lin(c.G) + .0722 * Lin(c.B); }
  /// How far apart two colors are to the eye: 1 is the same, 21 is black on white.
  public static double Apart(Color a, Color b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }
  public static bool Faint(Color c) { return Apart(c, Card) < 3; }
  /// The same color made light enough to read as small words.
  public static Color Readable(Color c) { var r = c; for (int i = 0; i < 40 && Apart(r, Cell) < 4.5; i++) r = Mix(r, Color.White, .08f); return r; }
  public static Color Over(Color c) { var d = Color.FromArgb(6, 20, 26); return Apart(c, d) >= Apart(c, Color.White) ? d : Color.White; }
  public static string Hex(Color c) { return "#" + (c.ToArgb() & 0xFFFFFF).ToString("X6"); }
  public static bool TryHex(string s, out Color c) { int v; c = Teal; if (s == null || s.Length != 7 || s[0] != '#' || !int.TryParse(s.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false; c = Color.FromArgb(255, v >> 16 & 255, v >> 8 & 255, v & 255); return true; }
  public static void Use(Color c) { Color was = Hue, ink = HueInk, on = OnHue; Hue = c; HueInk = Readable(c); OnHue = Over(c); HueDim = Mix(c, Bg, .62f); if (was == c) return;
    foreach (var f in Application.OpenForms.Cast<Form>().Where(x => !x.InvokeRequired).ToList()) Swap(f, was, ink, on); }
  static void Swap(Control p, Color was, Color ink, Color on) { if (p.BackColor == was) { p.BackColor = Hue; if (p.ForeColor == on) p.ForeColor = OnHue; } else if (p.ForeColor == ink) p.ForeColor = HueInk; p.Invalidate(); foreach (Control c in p.Controls) Swap(c, was, ink, on); }
}
/// The page in My Rules where the player picks the program's color.
class HuePage : FlowLayoutPanel {
  public static readonly KeyValuePair<string,Color>[] Ready = new[]{"Teal|35B5C9","Sky blue|5AB4F0","Royal blue|5480F0","Purple|A98BF0","Pink|F08CB8","Orange|F0A050","Yellow|F0D860","Green|6CC97C","White|E4E6EA"}.Select(x => { var q = x.Split('|'); Color c; Th.TryHex("#" + q[1], out c); return new KeyValuePair<string,Color>(q[0], c); }).ToArray();
  public Color Now; readonly Look look; readonly Label say; readonly List<Button> dots = new List<Button>();
  public bool Classic; public HuePage(Color now, bool classic) { Now = now; Classic = classic; Dock = DockStyle.Fill; FlowDirection = FlowDirection.TopDown; WrapContents = false; AutoScroll = true;
    Action<string,Color,float> note = (t, c, z) => { var l = Th.Lbl(t, c, z); l.MaximumSize = new Size(Th.Z(560), 0); l.Margin = new Padding(Th.Z(6), 0, Th.Z(4), Th.Z(10)); Controls.Add(l); };
    note("Pick the color for borders, lit buttons and the damage meter. Use whatever is easiest on your eyes.", Th.Dim, 9.5f);
    var row = new Panel { Width = Th.Z(570), Height = Th.Z(150), Margin = new Padding(Th.Z(4)) }; for (int i = 0; i < Ready.Length; i++) { var r = Ready[i]; int x = i % 5 * Th.Z(112), y = i / 5 * Th.Z(74); var b = new Button { FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = r.Value, AccessibleName = r.Key, Tag = r.Value, Cursor = Cursors.Hand, Bounds = new Rectangle(x + Th.Z(4), y, Th.Z(96), Th.Z(38)) }; b.FlatAppearance.MouseOverBackColor = b.FlatAppearance.MouseDownBackColor = r.Value; b.Click += (s, e) => Pick(r.Value); dots.Add(b); row.Controls.Add(b); var n = Th.Lbl(r.Key, Th.Dim, 9f); n.AutoSize = false; n.TextAlign = ContentAlignment.TopCenter; n.Bounds = new Rectangle(x, y + Th.Z(42), Th.Z(104), Th.Z(22)); row.Controls.Add(n); } Controls.Add(row);
    var line = new FlowLayoutPanel { AutoSize = true, WrapContents = false }; var own = Th.Btn("Pick Your Own...", false); own.Click += (s, e) => { using (var d = new ColorDialog { Color = Now, FullOpen = true, AnyColor = true }) if (d.ShowDialog(FindForm()) == DialogResult.OK) Pick(Color.FromArgb(255, d.Color)); }; var home = Th.Btn("Back to Teal", false); home.Click += (s, e) => Pick(Th.Teal); Th.Tip(own, "Choose any color you like."); Th.Tip(home, "Goes back to the color the program came with."); line.Controls.Add(own); line.Controls.Add(home); Controls.Add(line);
    say = Th.Lbl("", Th.Bad, 9.5f); say.AutoSize = false; say.Size = new Size(Th.Z(560), Th.Z(24)); say.Margin = new Padding(Th.Z(6), Th.Z(6), 0, Th.Z(4)); Controls.Add(say); note("How it will look:", Th.Dim, 9.5f); look = new Look { Size = new Size(Th.Z(560), Th.Z(120)), Margin = new Padding(Th.Z(4), 0, 0, 0) }; Controls.Add(look); Pick(now);
    note("Spell icons, in this program only. Click Save to use the ones you pick.", Th.Dim, 9.5f); Controls[Controls.Count - 1].Margin = new Padding(Th.Z(6), Th.Z(12), Th.Z(4), Th.Z(4)); var ic = new FlowLayoutPanel { AutoSize = true, WrapContents = false }; var m = Th.Btn("Modern Icons", false); var k = Th.Btn("Classic Icons", false); Action show = () => { Th.Pick(m, !Classic); Th.Pick(k, Classic); }; m.Click += (s, e) => { Classic = false; show(); }; k.Click += (s, e) => { Classic = true; show(); }; var three = new Three { Margin = new Padding(Th.Z(6), Th.Z(8), 0, 0) }; show = (Action)(() => three.Set(Classic)) + show; show(); ic.Controls.Add(m); ic.Controls.Add(k); Controls.Add(ic); Controls.Add(three); }
  /// The numbers of the player's own spell icons, to pick the samples from.
  public static int[] Pool = new int[0];
  /// Three of the player's spells, drawn with whichever icons are picked.
  class Three : Control { readonly Bitmap[][] pics = new Bitmap[2][]; int on; public Three() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); Size = new Size(Th.Z(190), Th.Z(54));
      try { var rnd = new Random(); var ids = Pool.Distinct().OrderBy(x => rnd.Next()).Take(24).ToArray(); var a = Art.Peek(ids, false); var b = Art.Peek(ids, true); var ok = Enumerable.Range(0, ids.Length).Where(i => a[i] != null && b[i] != null).Take(3).ToArray(); pics[0] = ok.Select(i => a[i]).ToArray(); pics[1] = ok.Select(i => b[i]).ToArray(); } catch { pics[0] = pics[1] = new Bitmap[0]; } if (pics[0].Length == 0) Visible = false; }
    public void Set(bool classic) { on = classic ? 1 : 0; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Th.Bg); int z = Th.Z(50); for (int i = 0; i < pics[on].Length; i++) Art.Paint(e.Graphics, pics[on][i], new Rectangle(i * (z + Th.Z(12)), Th.Z(2), z, z)); } }
  void Pick(Color c) { Now = c; look.C = c; look.Invalidate(); say.Text = Th.Faint(c) ? "This one is hard to see on dark gray. A lighter one will be easier to read." : ""; foreach (var b in dots) { bool on = ((Color)b.Tag).ToArgb() == c.ToArgb(); b.FlatAppearance.BorderSize = on ? Th.Z(3) : 1; b.FlatAppearance.BorderColor = on ? Color.White : Th.Hot; b.Text = on ? "\u2713" : ""; b.ForeColor = Th.Over(b.BackColor); b.Font = new Font("Segoe UI", 12f, FontStyle.Bold); } }
  /// A small sample of a set, two buttons and a meter row.
  class Look : Control { public Color C = Th.Teal; public Look() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); }
    protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(Th.Bg); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; var ink = Th.Readable(C); float w = Th.Z(100) / 80f; var mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
      using (var p = new Pen(C, w)) using (var big = new Font("Segoe UI", 13f, FontStyle.Bold)) using (var f = new Font("Segoe UI", 10f)) using (var sm = new Font("Segoe UI", 8.5f)) {
        Action<Rectangle,Color> box = (r, fill) => { using (var q = RoundBtn.Path(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Th.Z(7))) using (var b = new SolidBrush(fill)) { g.FillPath(b, q); g.DrawPath(p, q); } };
        var set = new Rectangle(0, 0, Th.Z(230), Th.Z(112)); box(set, Th.Card); box(new Rectangle(Th.Z(250), 0, Th.Z(130), Th.Z(34)), Th.Cell); box(new Rectangle(Th.Z(250), Th.Z(44), Th.Z(130), Th.Z(34)), C);
        TextRenderer.DrawText(g, "BATTLE", big, new Point(Th.Z(12), Th.Z(8)), Th.Ink); TextRenderer.DrawText(g, "Rename", sm, new Point(Th.Z(14), Th.Z(38)), ink); using (var b = new SolidBrush(Th.Cell)) g.FillRectangle(b, Th.Z(12), Th.Z(62), Th.Z(205), Th.Z(38)); TextRenderer.DrawText(g, "1", f, new Rectangle(Th.Z(12), Th.Z(62), Th.Z(30), Th.Z(38)), ink, mid); TextRenderer.DrawText(g, "Touch of Night", f, new Rectangle(Th.Z(44), Th.Z(62), Th.Z(170), Th.Z(38)), Th.Ink, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, "A button", f, new Rectangle(Th.Z(250), 0, Th.Z(130), Th.Z(34)), Th.Ink, mid); TextRenderer.DrawText(g, "Something new", f, new Rectangle(Th.Z(250), Th.Z(44), Th.Z(130), Th.Z(34)), Th.Over(C), mid); } } }
}
}
