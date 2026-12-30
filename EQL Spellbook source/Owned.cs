using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Drawing2D; using System.IO; using System.Linq; using System.Text.RegularExpressions; using System.Windows.Forms;
namespace EqlSets {
/// Reads the file the game makes for /outputfile inventory, and says which effects the player's exaltations and activated items cover.
public static class Gear {
  // which items cast or carry each effect, from eqlwiki.com. Journeyman's Boots are left out on purpose: every run speed spell beats them
  static readonly string[] Table = {
    "Arch Shielding|Tri-Plated Golden Hackle Hammer", "Bramblecoat|Spiky Splintmail|Jaundiced Bone Breastplate", "Chill Sight|Eye of Innoruuk|Bangle of the Invoker|Icicle Bracelet|Sage's Bracelet|Sorcerer's Wristband",
    "Deadeye|Fright Forged Helm|Blood Ember Helm|Atramentous Shield|Harvester|Icicle Tunic", "Elemental Armor|Diamond Encrusted Staff|Icicle Pantaloons|Pants of the Invoker|Sage's Pantaloons|Sorcerer's Pantaloons",
    "Firefist|Golden Star Slippers|Grand Master's Slippers|Silver Moon Slippers|White Lotus Slippers", "Grim Aura|Shrunken Goblin Skull Earring|Reaper's Ring|Sword of Pain",
    "Invisibility|Cobalt Greaves|Beguiler's Slippers|Dazzling Slippers|Illusionist's Slippers|Resplendent Slippers", "Invisible to undead|Boots of the Bonecaster|Plague Bearer's Boots|Rotting Boots|Warlock's Boots", "Lesser Shielding|Cobalt Vambraces",
    "Levitate|Pegasus Feather Cloak|Elder Spiritist's Boots", "Major Shielding|Blood Ember Breastplate",
    "Night vision|Crown of Rile|Crown of Hatred|Mrylokar's Helm|Twisted Nature Crown|Crazy Cleric Helm|Sly Summoners Crown|Ebony Headband|Rune Crafter's Bracer|Spirit Caller's Bracer|Spirit Weaver's Bracer|Wolf Caller's Bracer|Wily Warlock Crown|Amulet of the Sphinx Eye|Eyepatch of the Shadows|Left Eye of Xygoz|Maleficent Crown|Mempo of Likato|Mischievous Dazzler Crown|Monkey Hide Helm|Shamanistic Shenannigan Helm|Shield of the Stalwart Seas|Sphinx Heart Amulet",
    "See invisible|Bracer of the Hidden|Ayill's Aged Stone Shield|Bile Etched Obsidian Choker|Choker of Majdd|Faceguard of Bentos the Hero|Fingerbone Hoop|Halo of the Enlightened|Living Thunder Earring|Qeynos Badge of Honor|Ravenscale Mask|Sabertooth Amulet|Tobrin's Mystical Eyepatch|Ton Po's Eye Patch",
    "Spirit of Wolf|Black Fur Boots|Blood Orchid Katana|Nature Walker's Boots|Rowyl's Boots of Nature|Sandals of Harmony|Woven Grass Boots", "Vampiric Embrace|Blood Ember Vambraces",
    "Water breathing|Ancient Fishing Pole|Bowl of Watery Protection|Fishbone Earring|Greaves of the Deep Sea|Helm of the Deep Sea|Imbued Shield of Paineel|Knotted Turtlebone Ring|Lodizal Shell Shield|Net of the Deep Sea|Orb of the Deep Sea|Ornately Runed Shell Necklace|Rebreather|Shield of Prexus|Singing Steel Gauntlets|Sleeves of the Kelpmaidens|Staff of the Waterwalker"};
  public static readonly string[] Names = Table.Select(x => x.Split('|')[0]).ToArray();
  static string Flat(string s) { return Regex.Replace(s.Replace('`', '\''), @"\s+\+\d+$", "").Trim().ToLowerInvariant(); }
  static readonly Dictionary<string,string> Of = Table.SelectMany(x => { var q = x.Split('|'); return q.Skip(1).Select(i => new[]{Flat(i), q[0]}); }).ToDictionary(x => x[0], x => x[1]);
  public static string Items(string effect) { return string.Join(", ", Table.First(x => x.StartsWith(effect + "|")).Split('|').Skip(1).OrderBy(x => x).ToArray()); }
  /// Every effect in the file, with the items that give it. Only exaltations and the Activated tab count, because a plain item might just be in the bank.
  public static Dictionary<string,List<string>> Read(string[] lines) { var r = new Dictionary<string,List<string>>(); foreach (var l in lines) { var q = l.Split('\t'); if (q.Length < 2) continue; string n = q[1].Trim(); if (n.EndsWith("(Exaltation)", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 12).Trim(); else if (q[0].Trim() != "Activated") continue; string e; if (!Of.TryGetValue(Flat(n), out e)) continue; if (!r.ContainsKey(e)) r[e] = new List<string>(); n = Regex.Replace(n, @"\s+\+\d+$", ""); if (!r[e].Contains(n)) r[e].Add(n); } return r; }
}
/// A drop-down with a tick box on every line. It stays open while things are ticked.
class TickPick : Control {
  public readonly string[] Items; public readonly HashSet<string> On = new HashSet<string>(); public Func<string,string> About = x => ""; bool hot; TickDrop drop; DateTime shut; public event EventHandler Changed;
  public TickPick(string[] items) { Items = items; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.ComboBox; Font = new Font("Segoe UI", 10f); }
  public void Flip(int i) { if (i < 0 || i >= Items.Length) return; if (!On.Remove(Items[i])) On.Add(Items[i]); Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
  public override string Text { get { return On.Count == 0 ? "None picked" : On.Count + " picked"; } set { } }
  protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(hot || drop != null ? Th.Hot : Th.Cell); using (var p = new Pen(Focused || drop != null ? Th.Hue : Color.FromArgb(84, 90, 104))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); int w = Th.Z(20); TextRenderer.DrawText(g, Text, Font, new Rectangle(Th.Z(6), 0, Width - w - Th.Z(8), Height), On.Count == 0 ? Th.Dim : Th.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding); int x = Width - w / 2 - Th.Z(3), y = Height / 2, s = Th.Z(4); g.SmoothingMode = SmoothingMode.AntiAlias; using (var br = new SolidBrush(Th.Dim)) g.FillPolygon(br, new[]{new Point(x - s, y - s / 2), new Point(x + s, y - s / 2), new Point(x, y + s / 2 + 1)}); }
  protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); } protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
  protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); } protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
  protected override bool IsInputKey(Keys k) { return k == Keys.Down || k == Keys.Enter || base.IsInputKey(k); }
  protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button != MouseButtons.Left) return; Focus(); if ((DateTime.Now - shut).TotalMilliseconds > 250) Open(); }
  protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.F4 || e.KeyCode == Keys.Down) { e.Handled = true; Open(); } }
  void Open() { if (drop != null) return; var area = Screen.FromControl(this).WorkingArea; int row = Th.Z(24), foot = Th.Z(46), want = Items.Length * row, high = Math.Min(want, area.Height - foot - 10), w = Width; var f = new TickDrop(this, new Size(w, high), foot); drop = f; var at = PointToScreen(new Point(0, Height)); bool fits = at.Y + f.Height <= area.Bottom; int side = at.X + Width + 2 + f.Width <= area.Right ? at.X + Width + 2 : at.X - f.Width - 2; f.Location = fits ? at : new Point(Math.Max(area.Left, side), Math.Max(area.Top, area.Bottom - f.Height - 2)); f.FormClosed += (s, e) => { drop = null; shut = DateTime.Now; if (!IsDisposed) Invalidate(); }; Invalidate(); f.Show(FindForm()); }
  protected override void Dispose(bool on) { if (on && drop != null) drop.Close(); base.Dispose(on); }
}
/// The window the ticks are in. It closes when anything else is clicked. The line at the bottom says which items count.
class TickDrop : DarkForm, IMessageFilter {
  readonly TickRows rows; readonly Label foot; bool done;
  public TickDrop(TickPick own, Size z, int h) { FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; BackColor = Color.FromArgb(84, 90, 104); ClientSize = new Size(z.Width + 2, z.Height + h + 2); KeyPreview = true;
    foot = new Label { ForeColor = Th.Dim, BackColor = Th.Bg, AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Bounds = new Rectangle(1, z.Height + 1, z.Width, h), Padding = new Padding(Th.Z(6), Th.Z(4), Th.Z(6), Th.Z(2)), Font = new Font("Segoe UI", 8.75f) }; rows = new TickRows(own) { Bounds = new Rectangle(1, 1, z.Width, z.Height) }; rows.Done = Shut; rows.Over = i => foot.Text = i < 0 ? "" : own.About(own.Items[i]); Controls.Add(rows); Controls.Add(foot); ActiveControl = rows; }
  void Shut() { if (done) return; done = true; Application.RemoveMessageFilter(this); Hide(); Close(); }
  protected override void OnShown(EventArgs e) { base.OnShown(e); if (!done) Application.AddMessageFilter(this); Activate(); rows.Focus(); }
  protected override void OnFormClosed(FormClosedEventArgs e) { done = true; Application.RemoveMessageFilter(this); base.OnFormClosed(e); }
  public bool PreFilterMessage(ref Message m) { if (done) return false; bool press = m.Msg == 0x201 || m.Msg == 0x204 || m.Msg == 0xA1 || m.Msg == 0xA4; if (press && !Bounds.Contains(Cursor.Position)) { BeginInvoke((Action)Shut); return false; } if (m.Msg == 0x100 && (int)m.WParam == 0x1B) { BeginInvoke((Action)Shut); return true; } return false; }
  protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!done && IsHandleCreated) BeginInvoke((Action)(() => { if (!done && Form.ActiveForm == null) Shut(); })); }
  protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape) { Shut(); return true; } return base.ProcessCmdKey(ref m, k); }
}
class TickRows : ListBox {
  readonly TickPick own; public Action Done; public Action<int> Over = i => { };
  public TickRows(TickPick k) { own = k; DrawMode = DrawMode.OwnerDrawFixed; ItemHeight = Th.Z(24); BorderStyle = BorderStyle.None; BackColor = Th.Card; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); IntegralHeight = false; foreach (var s in k.Items) Items.Add(s); }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SelectedIndex = 0; }
  protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Over(SelectedIndex); }
  protected override void OnDrawItem(DrawItemEventArgs e) { if (e.Index < 0) return; var g = e.Graphics; var r = e.Bounds; bool at = (e.State & DrawItemState.Selected) != 0, on = own.On.Contains(own.Items[e.Index]); using (var b = new SolidBrush(at ? Th.Hot : Th.Card)) g.FillRectangle(b, r); var was = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias; int s = Th.Z(15); var k = new Rectangle(r.X + Th.Z(7), r.Y + (r.Height - s) / 2, s, s); using (var p = RoundBtn.Path(k, Th.Z(3))) { if (on) using (var b = new SolidBrush(Th.Hue)) g.FillPath(b, p); using (var n = new Pen(on ? Th.Hue : Th.Dim, 1.4f)) g.DrawPath(n, p); } if (on) using (var n = new Pen(Th.OnHue, s / 7f)) g.DrawLines(n, new[]{new PointF(k.X + s * .22f, k.Y + s * .52f), new PointF(k.X + s * .42f, k.Y + s * .72f), new PointF(k.X + s * .78f, k.Y + s * .28f)}); g.SmoothingMode = was; TextRenderer.DrawText(g, own.Items[e.Index], Font, new Rectangle(r.X + Th.Z(30), r.Y, r.Width - Th.Z(32), r.Height), Th.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis); }
  protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = IndexFromPoint(e.Location); if (i >= 0 && i < Items.Count && i != SelectedIndex) SelectedIndex = i; }
  bool down; protected override void OnMouseDown(MouseEventArgs e) { down = e.Button == MouseButtons.Left; base.OnMouseDown(e); }
  protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left && down && ClientRectangle.Contains(e.Location)) { own.Flip(IndexFromPoint(e.Location)); Invalidate(); } }
  protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = e.SuppressKeyPress = true; own.Flip(SelectedIndex); Invalidate(); return; } base.OnKeyDown(e); }
}
partial class Main {
  string ownStamp = "";
  /// Ticks what the newest inventory file shows. It only ever adds ticks, and leaves out any the player took off.
  void Owned() { if (mine == null || Who == "" || dir == "") return; try { var f = Alias.Newest(dir, Who, "-Inventory.txt"); if (f == null || f.Length < 40 || (DateTime.UtcNow - f.LastWriteTimeUtc).TotalSeconds < 2) return; string stamp = Who + "/" + f.Name + "/" + f.LastWriteTimeUtc.Ticks + "/" + f.Length; if (stamp == ownStamp) return; var l = File.ReadAllLines(f.FullName, Data.L1); ownStamp = stamp; var had = Gear.Read(l); ItemsHad = had; var news = had.Keys.Where(k => !rules.Owns(k) && !rules.OwnOff.Contains(k)).OrderBy(x => x).ToList(); if (news.Count == 0) return; foreach (var k in news) rules.SetOwn(k, true); if (!firstRun) SaveRules(); Say("Ticked in Exaltations Owned: " + string.Join(", ", news.ToArray()) + ". Click Suggest All Spells to use " + (news.Count == 1 ? "it." : "them."), Th.Ok); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  /// The player's own items for each effect, for showing in the list.
  public static Dictionary<string,List<string>> ItemsHad = new Dictionary<string,List<string>>();
}
}
