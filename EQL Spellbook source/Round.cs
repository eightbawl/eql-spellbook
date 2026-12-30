using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Windows.Forms;
namespace EqlSets {
/// The program's button: gray with a colored outline and rounded corners. Solid color with a dot means there's something new to it.
class RoundBtn : Button {
  static readonly Color DimInk = Color.FromArgb(125, 130, 140); bool hot, down, lit; public bool Lit { get { return lit; } set { if (lit == value) return; lit = value; Invalidate(); } }
  public RoundBtn() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true); FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; }
  protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
  protected override void OnMouseLeave(EventArgs e) { hot = down = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) down = true; Invalidate(); base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
  protected override void OnEnabledChanged(EventArgs e) { if (!Enabled) hot = down = false; Invalidate(); base.OnEnabledChanged(e); }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
  public static GraphicsPath Path(RectangleF r, float c) { var p = new GraphicsPath(); float d = Math.Min(c * 2, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; Control q = Parent; while (q != null && q.BackColor.A < 255) q = q.Parent; g.Clear(q == null ? Th.Bg : q.BackColor); if (Width < 4 || Height < 4) return;
    var fill = !Enabled ? Th.Card : down ? Th.Mix(BackColor, Color.Black, .18f) : hot ? Th.Mix(BackColor, Color.White, .11f) : BackColor; float w = Math.Max(1.25f, Th.Z(100) / 100f * 1.25f), rad = Th.Z(Height < Th.Z(29) ? 6 : 7); g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    using (var p = Path(new RectangleF(w / 2 + .3f, w / 2 + .3f, Width - w - .6f, Height - w - .6f), rad)) { using (var b = new SolidBrush(fill)) g.FillPath(b, p); using (var n = new Pen(Enabled ? Th.Hue : Th.HueDim, w)) g.DrawPath(n, p); }
    if (lit && Enabled) { float d = Th.Z(6); using (var b = new SolidBrush(Th.OnHue)) g.FillEllipse(b, Width - d - Th.Z(7), Th.Z(6), d, d); }
    if (Focused && ShowFocusCues && Enabled) using (var p = Path(new RectangleF(w + Th.Z(2), w + Th.Z(2), Width - 2 * w - Th.Z(4), Height - 2 * w - Th.Z(4)), rad - 2)) using (var n = new Pen(Th.Dim, 1) { DashStyle = DashStyle.Dot }) g.DrawPath(n, p);
    g.SmoothingMode = SmoothingMode.None; g.PixelOffsetMode = PixelOffsetMode.Default; var f = TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | (UseMnemonic ? TextFormatFlags.HidePrefix : TextFormatFlags.NoPrefix); TextRenderer.DrawText(g, Text, Font, new Rectangle(1, 0, Width - 2, Height), Enabled ? ForeColor : DimInk, fill, f); }
}
}
