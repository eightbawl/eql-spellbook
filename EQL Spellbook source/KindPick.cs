using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Picks what kind of spell goes in a gem. Click for one kind, or hold Ctrl and click to add a second one that's used when the first isn't there.
class KindPick : Control {
  public readonly List<string> Items = new List<string>(); int a, b = -1; bool hot; KindDrop drop; DateTime shut;
  /// How many choices at the top stand for "no kind", so they can't be one of two.
  public const int Alone = 2;
  public KindPick() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.ComboBox; Font = new Font("Segoe UI", 10f); }
  public int SelectedIndex { get { return a; } set { a = value; b = -1; Tell(); } }
  public event EventHandler SelectedIndexChanged; void Tell() { Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); }
  public int Second { get { return b; } set { b = a >= Alone && value >= Alone && value != a ? value : -1; Tell(); } }
  /// What a click on a row does. Returns true when the list should close.
  public bool Hit(int i, bool ctrl) { if (i < 0 || i >= Items.Count) return false; if (!ctrl || i < Alone) { SelectedIndex = i; return true; } if (a < Alone) SelectedIndex = i; else if (i == a) { if (b >= 0) { a = b; b = -1; } else a = 0; Tell(); } else if (i == b) Second = -1; else Second = i; return false; }
  static string Short(string s) { string c = CatOf(s), u = SubOf(s); return u == "" || u == "Any" || u == "Misc" ? c : u; }
  /// "Direct Damage: Fire" is a category and a subcategory. Pet ones have a colon of their own, so only the first counts.
  public static string CatOf(string s) { int i = s.IndexOf(": "); return i < 0 ? s : s.Substring(0, i); } public static string SubOf(string s) { int i = s.IndexOf(": "); return i < 0 ? "" : s.Substring(i + 2); }
  public override string Text { get { return Items.Count == 0 ? "" : b < 0 ? Items[a] : Short(Items[a]) + ", then " + Short(Items[b]); } set { } }
  protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(hot || drop != null ? Th.Hot : Th.Cell); using (var p = new Pen(Focused || drop != null ? Th.Hue : Color.FromArgb(84, 90, 104))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); int w = Th.Z(20); var r = new Rectangle(Th.Z(6), 0, Width - w - Th.Z(8), Height); var f = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine; var t = Text; if (b >= 0 && TextRenderer.MeasureText(g, t, Font, new Size(9999, 99), f).Width > r.Width) t = t.Replace(", then ", " / "); float z = Font.Size; var q = new Font(Font.FontFamily, z);
    while (z > 7.5f && TextRenderer.MeasureText(g, t, q, new Size(9999, 99), f).Width > r.Width) { z -= .5f; q.Dispose(); q = new Font(Font.FontFamily, z); } TextRenderer.DrawText(g, t, q, r, a == 0 ? Th.Dim : Th.Ink, f | TextFormatFlags.EndEllipsis); q.Dispose(); int x = Width - w / 2 - Th.Z(3), y = Height / 2, s = Th.Z(4); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var br = new SolidBrush(Th.Dim)) g.FillPolygon(br, new[]{new Point(x - s, y - s / 2), new Point(x + s, y - s / 2), new Point(x, y + s / 2 + 1)}); }
  protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); } protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
  protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k); }
  protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button != MouseButtons.Left) return; Focus(); if ((DateTime.Now - shut).TotalMilliseconds > 250) Open(); }
  protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.F4 || e.Alt && e.KeyCode == Keys.Down) { e.Handled = true; Open(); } else if (e.KeyCode == Keys.Down && a < Items.Count - 1) { e.Handled = true; SelectedIndex = a + 1; } else if (e.KeyCode == Keys.Up && a > 0) { e.Handled = true; SelectedIndex = a - 1; } }
  void Open() { if (drop != null || Items.Count == 0) return; var area = Screen.FromControl(this).WorkingArea; var at = PointToScreen(new Point(0, Height)); var f = new KindDrop(this, area.Height - Th.Z(40)); drop = f; int x = Math.Max(area.Left, Math.Min(at.X, area.Right - f.Width)), y = at.Y + f.Height <= area.Bottom ? at.Y : Math.Max(area.Top, area.Bottom - f.Height); if (y < at.Y && y + f.Height > at.Y - Height) { x = at.X + Width + 2 + f.Width <= area.Right ? at.X + Width + 2 : Math.Max(area.Left, at.X - f.Width - 2); }
    f.Location = new Point(x, y); f.FormClosed += (s, e) => { drop = null; shut = DateTime.Now; if (!IsDisposed) Invalidate(); }; Invalidate(); f.Show(FindForm()); }
  protected override void Dispose(bool on) { if (on && drop != null) drop.Close(); base.Dispose(on); }
}
/// The window the lists open in: categories on the left, and the subcategories of the one pointed at on the right. It closes when anything else is clicked.
class KindDrop : DarkForm, IMessageFilter {
  readonly KindRows cats, subs; readonly KindPick own; readonly List<string> names; bool done;
  public KindDrop(KindPick o, int most) { own = o; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; BackColor = Color.FromArgb(84, 90, 104); KeyPreview = true; names = o.Items.Select(KindPick.CatOf).Distinct().ToList();
    int row = Th.Z(22), head = Th.Z(26), w1 = Th.Z(176), w2 = Th.Z(196), tall = Math.Min(most - head, Math.Max(names.Count, 14) * row); ClientSize = new Size(w1 + w2 + 3, tall + head + 2);
    var tip = new Label { Text = "Ctrl+click to add a second", ForeColor = Th.HueInk, BackColor = Th.Card, AutoSize = false, Bounds = new Rectangle(1, 1, w1 + w2 + 1, head), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9f) };
    cats = new KindRows { Bounds = new Rectangle(1, head + 1, w1, tall), AccessibleName = "Category" }; subs = new KindRows { Bounds = new Rectangle(w1 + 2, head + 1, w2, tall), AccessibleName = "Subcategory" };
    cats.No = i => { int p = Mark(k => KindPick.CatOf(own.Items[k]) == names[i]); return Subs(names[i]).Count == 0 && At(names[i]) < KindPick.Alone ? 0 : p; }; cats.Dull = i => { int k = At(names[i]); return k >= 0 && k < KindPick.Alone; }; cats.Slant = true; cats.More = i => Subs(names[i]).Count > 0; subs.No = i => { int k = At(Cat, (string)subs.Items[i]); return Mark(x => x == k); };
    foreach (var n in names) cats.Items.Add(n); cats.SelectedIndexChanged += (s, e) => Fill(); cats.Take = (i, c) => { if (Subs(names[i]).Count > 0) { subs.Focus(); if (subs.SelectedIndex < 0) subs.SelectedIndex = 0; } else Hit(At(names[i]), c); }; subs.Take = (i, c) => Hit(At(Cat, (string)subs.Items[i]), c); cats.Out = subs.Out = Shut; cats.Side = d => { if (d > 0 && subs.Items.Count > 0) { subs.Focus(); if (subs.SelectedIndex < 0) subs.SelectedIndex = 0; } }; subs.Side = d => { if (d < 0) cats.Focus(); };
    Controls.Add(tip); Controls.Add(cats); Controls.Add(subs); cats.SelectedIndex = names.IndexOf(KindPick.CatOf(own.Items[own.SelectedIndex])); ActiveControl = cats; }
  string Cat { get { return cats.SelectedIndex < 0 ? "" : names[cats.SelectedIndex]; } }
  List<string> Subs(string c) { return own.Items.Where(x => KindPick.CatOf(x) == c && KindPick.SubOf(x) != "").Select(KindPick.SubOf).ToList(); }
  int At(string c, string u = "") { return own.Items.IndexOf(u == "" ? c : c + ": " + u); }
  int Mark(Func<int,bool> is1) { return is1(own.SelectedIndex) ? 1 : own.Second >= 0 && is1(own.Second) ? 2 : 0; }
  void Fill() { subs.BeginUpdate(); subs.Items.Clear(); foreach (var x in Subs(Cat)) subs.Items.Add(x); subs.EndUpdate(); }
  void Hit(int i, bool ctrl) { bool end = own.Hit(i, ctrl); cats.Invalidate(); subs.Invalidate(); if (end) Shut(); }
  void Shut() { if (done) return; done = true; Application.RemoveMessageFilter(this); Hide(); Close(); }
  protected override void OnShown(EventArgs e) { base.OnShown(e); if (!done) Application.AddMessageFilter(this); Activate(); cats.Focus(); }
  protected override void OnFormClosed(FormClosedEventArgs e) { done = true; Application.RemoveMessageFilter(this); base.OnFormClosed(e); }
  /// A click anywhere outside the lists closes them, and so does Esc.
  public bool PreFilterMessage(ref Message m) { if (done) return false; bool press = m.Msg == 0x201 || m.Msg == 0x204 || m.Msg == 0xA1 || m.Msg == 0xA4; if (press && !Bounds.Contains(Cursor.Position)) { BeginInvoke((Action)Shut); return false; } if (m.Msg == 0x100 && (int)m.WParam == 0x1B) { BeginInvoke((Action)Shut); return true; } return false; }
  protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!done && IsHandleCreated) BeginInvoke((Action)(() => { if (!done && Form.ActiveForm == null) Shut(); })); }
  protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape) { Shut(); return true; } return base.ProcessCmdKey(ref m, k); }
}
/// One of the two lists. A 1 and a 2 mark the picks, and an arrow means there are subcategories.
class KindRows : ListBox {
  public Func<int,int> No; public Func<int,bool> Dull, More; public Action<int,bool> Take; public Action Out; public Action<int> Side;
  public KindRows() { DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = Th.Z(22); BorderStyle = BorderStyle.None; BackColor = Th.Card; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); IntegralHeight = false; }
  protected override void OnDrawItem(DrawItemEventArgs e) { if (e.Index < 0 || e.Index >= Items.Count) return; bool at = (e.State & DrawItemState.Selected) != 0, dull = Dull != null && Dull(e.Index); int no = No == null ? 0 : No(e.Index); using (var b = new SolidBrush(at ? Th.Hot : Th.Card)) e.Graphics.FillRectangle(b, e.Bounds); var f = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
    if (no > 0) TextRenderer.DrawText(e.Graphics, no.ToString(), Font, new Rectangle(e.Bounds.X + Th.Z(4), e.Bounds.Y, Th.Z(18), e.Bounds.Height), Th.HueInk, f); int arrow = More != null && More(e.Index) ? Th.Z(16) : 0; TextRenderer.DrawText(e.Graphics, (string)Items[e.Index], Font, new Rectangle(e.Bounds.X + Th.Z(20), e.Bounds.Y, e.Bounds.Width - Th.Z(22) - arrow, e.Bounds.Height), no > 0 ? Th.HueInk : dull ? Th.Dim : Th.Ink, f);
    if (arrow > 0) { int x = e.Bounds.Right - Th.Z(12), y = e.Bounds.Y + e.Bounds.Height / 2, s = Th.Z(4); e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var br = new SolidBrush(at ? Th.Ink : Th.Dim)) e.Graphics.FillPolygon(br, new[]{new Point(x, y - s), new Point(x + s, y), new Point(x, y + s)}); } }
  /// Heading right toward the other list doesn't change the category on the way.
  public bool Slant; Point last; protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int dx = e.X - last.X, dy = Math.Abs(e.Y - last.Y); last = e.Location; if (Slant && dx > 0 && dx * 2 >= dy && SelectedIndex >= 0 && More(SelectedIndex)) return; int i = IndexFromPoint(e.Location); if (i >= 0 && i < Items.Count && i != SelectedIndex) SelectedIndex = i; }
  bool down; protected override void OnMouseDown(MouseEventArgs e) { down = e.Button == MouseButtons.Left; base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left && down) Go(IndexFromPoint(e.Location)); }
  void Go(int i) { if (i < 0 || i >= Items.Count) return; Take(i, (ModifierKeys & Keys.Control) != 0); }
  protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
  protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; Go(SelectedIndex); return; } if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Left) { e.Handled = true; Side(e.KeyCode == Keys.Right ? 1 : -1); return; } if (e.KeyCode == Keys.Escape) { e.Handled = true; Out(); return; } base.OnKeyDown(e); }
}
}
