using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Media; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace EqlSets {
/// Every window in the program is one of these, so they all get a dark title bar.
class DarkForm : Form {
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Bar(); }
  /// 20 is dark mode (19 on early Windows 10), 35 is the bar's own color and 36 its words (Windows 11). Anything older just ignores them.
  void Bar() { if (Environment.OSVersion.Platform != PlatformID.Win32NT) return; try { int on = 1, c = ColorTranslator.ToWin32(Th.Bg), t = ColorTranslator.ToWin32(Th.Ink); if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); DwmSetWindowAttribute(Handle, 35, ref c, 4); DwmSetWindowAttribute(Handle, 36, ref t, 4); } catch { } }
}
/// The program's own message box. It takes the place of the white Windows one everywhere, with the same buttons and answers.
static class MessageBox {
  public static DialogResult Show(string text, string title) { return Show(null, text, title); }
  public static DialogResult Show(string text, string title, MessageBoxButtons b, MessageBoxIcon i) { return Show(null, text, title, b, i); }
  public static DialogResult Show(IWin32Window own, string text, string title, MessageBoxButtons b = MessageBoxButtons.OK, MessageBoxIcon i = MessageBoxIcon.None, MessageBoxDefaultButton d = MessageBoxDefaultButton.Button1) {
    var c = own as Control; if (c != null && (c.IsDisposed || !c.IsHandleCreated)) { own = null; c = null; }
    using (var f = new Box(text ?? "", title ?? "", b, d, c == null)) { try { if (i == MessageBoxIcon.Warning) SystemSounds.Exclamation.Play(); else SystemSounds.Asterisk.Play(); } catch { } return own == null ? f.ShowDialog() : f.ShowDialog(own); } }
  class Box : DarkForm {
    readonly DialogResult away; readonly string said;
    static KeyValuePair<string,DialogResult>[] Of(MessageBoxButtons b) { Func<string,DialogResult,KeyValuePair<string,DialogResult>> k = (t, r) => new KeyValuePair<string,DialogResult>(t, r); switch (b) {
      case MessageBoxButtons.OKCancel: return new[]{k("OK", DialogResult.OK), k("Cancel", DialogResult.Cancel)}; case MessageBoxButtons.YesNo: return new[]{k("Yes", DialogResult.Yes), k("No", DialogResult.No)};
      case MessageBoxButtons.YesNoCancel: return new[]{k("Yes", DialogResult.Yes), k("No", DialogResult.No), k("Cancel", DialogResult.Cancel)}; case MessageBoxButtons.RetryCancel: return new[]{k("Retry", DialogResult.Retry), k("Cancel", DialogResult.Cancel)}; default: return new[]{k("OK", DialogResult.OK)}; } }
    public Box(string text, string title, MessageBoxButtons b, MessageBoxDefaultButton d, bool alone) {
      Text = title; said = title + "\r\n\r\n" + text.Replace("\r", "").Replace("\n", "\r\n"); BackColor = Th.Bg; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; ShowIcon = false; ShowInTaskbar = alone; StartPosition = alone ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent; KeyPreview = true;
      var of = Of(b); away = of[of.Length - 1].Value; int pad = Th.Z(20), gap = Th.Z(10); const TextFormatFlags how = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix; var a = Screen.PrimaryScreen.WorkingArea;
      var sz = TextRenderer.MeasureText(text, Font, new Size(Th.Z(460), 99999), how); int w = Math.Max(Th.Z(300), Math.Min(sz.Width, Th.Z(460)) + Th.Z(10)), h = sz.Height + Th.Z(8), room = a.Height * 7 / 10;
      var hold = new Panel { Location = new Point(pad, pad), Size = new Size(w + (h > room ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(h, room)), AutoScroll = h > room }; hold.Controls.Add(new Label { Text = text, UseMnemonic = false, Location = Point.Empty, Size = new Size(w, h) }); Controls.Add(hold);
      var bs = of.Select((x, n) => { var t = Th.Btn(x.Key, n == 0); t.DialogResult = x.Value; t.TabIndex = n; return t; }).ToList(); foreach (var t in bs) { int wide = Math.Max(Th.Z(88), t.PreferredSize.Width); t.AutoSize = false; t.Padding = Padding.Empty; t.Size = new Size(wide, Th.Z(34)); Controls.Add(t); }
      int row = bs.Sum(t => t.Width) + gap * (bs.Count - 1); if (row > hold.Width) hold.Width = row; int at = pad + hold.Width - row, y = hold.Bottom + Th.Z(18); foreach (var t in bs) { t.Location = new Point(at, y); at += t.Width + gap; }
      ClientSize = new Size(hold.Width + 2 * pad, y + bs[0].Height + Th.Z(16)); var first = bs[Math.Min(bs.Count - 1, d == MessageBoxDefaultButton.Button2 ? 1 : d == MessageBoxDefaultButton.Button3 ? 2 : 0)]; ActiveControl = first; AcceptButton = first; if (away == DialogResult.Cancel || bs.Count == 1) CancelButton = bs[bs.Count - 1];
      if (alone) Shown += (s, e) => Activate();
    }
    /// The X gives the safe answer: Cancel or No.
    protected override void OnFormClosing(FormClosingEventArgs e) { if (DialogResult == DialogResult.None || DialogResult == DialogResult.Cancel) DialogResult = away; base.OnFormClosing(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Control && e.KeyCode == Keys.C) { try { Clipboard.SetText(said); } catch { } e.Handled = true; } base.OnKeyDown(e); }
  }
}
class DarkStrip : ContextMenuStrip { public DarkStrip() { Renderer = new DarkMenu(); BackColor = Th.Card; ForeColor = Th.Ink; } protected override void OnOpening(System.ComponentModel.CancelEventArgs e) { foreach (ToolStripItem i in Items) { i.BackColor = Th.Card; i.ForeColor = Th.Ink; } base.OnOpening(e); } }
/// Pop-up menus in the program's own colors.
class DarkMenu : ToolStripProfessionalRenderer {
  class Shades : ProfessionalColorTable { public override Color ToolStripDropDownBackground { get { return Th.Card; } } public override Color ImageMarginGradientBegin { get { return Th.Card; } } public override Color ImageMarginGradientMiddle { get { return Th.Card; } } public override Color ImageMarginGradientEnd { get { return Th.Card; } } public override Color MenuBorder { get { return Th.Hue; } } public override Color MenuItemBorder { get { return Th.Hot; } } public override Color MenuItemSelected { get { return Th.Hot; } } public override Color MenuItemSelectedGradientBegin { get { return Th.Hot; } } public override Color MenuItemSelectedGradientEnd { get { return Th.Hot; } } public override Color SeparatorDark { get { return Th.Dim; } } public override Color SeparatorLight { get { return Th.Card; } } public override Color CheckBackground { get { return Th.Card; } } public override Color CheckSelectedBackground { get { return Th.Hot; } } }
  public DarkMenu() : base(new Shades()) { RoundedEdges = false; }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, e.Item.Enabled ? Th.Ink : Th.Dim, e.TextFormat); }
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { var z = e.Item.Size; using (var b = new SolidBrush(Th.Card)) e.Graphics.FillRectangle(b, 0, 0, z.Width, z.Height); using (var p = new Pen(Color.FromArgb(84, 90, 104))) e.Graphics.DrawLine(p, Th.Z(6), z.Height / 2, z.Width - Th.Z(6), z.Height / 2); }
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Th.Card)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { using (var b = new SolidBrush(e.Item.Selected && e.Item.Enabled ? Th.Hot : Th.Card)) e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size)); }
  protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { var r = e.ImageRectangle; e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var p = new Pen(Th.HueInk, Math.Max(2f, r.Width / 8f))) e.Graphics.DrawLines(p, new[]{new PointF(r.X + r.Width * .2f, r.Y + r.Height * .52f), new PointF(r.X + r.Width * .42f, r.Y + r.Height * .74f), new PointF(r.X + r.Width * .8f, r.Y + r.Height * .28f)}); }
}
}
