using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms;
namespace EqlSets {
/// An empty panel that grows or shrinks between the meter and the main window, so they look like one window.
class Ghost : Form {
  public Ghost(Rectangle r) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Th.Bg; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); Bounds = r; }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x20; return p; } }
  protected override void WndProc(ref Message m) { if (m.Msg == 0x2E0) return; base.WndProc(ref m); }
  protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Th.Bg); using (var p = new Pen(Th.Hue, 3)) e.Graphics.DrawRectangle(p, 1, 1, Width - 3, Height - 3); }
}
/// Taking turns with the main window, and following the mouse.
partial class MeterWin {
  /// Swap1: only one of the two shows at a time.
  public volatile bool Swap1, Stream; public bool StartBlank { set { blank = value; } } public Action Opened = () => { }, Return = () => { }; Ghost ghost; bool sawMain; DateTime carried;
  public void Do(Action a) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); } catch { } }
  void Open1() { Opened(); }
  /// Off only hides the meter. A new window can be slow to show on a second monitor, and this way it's already there the next time.
  bool parked, late; public Action Parked = () => { }; public void Off() { if (parked) return; parked = true; carry = setup = tucked = blank = false; pressed = moved = sizing = sliding = false; grab = null; tick.Stop(); Gone(); if (past != null && !past.IsDisposed) past.Close(); if (moteWin != null && !moteWin.IsDisposed) moteWin.Close(); if (motes != null) motes.Save(); GiveBack(); Hide(); Parked(); }
  public void Again(bool empty) { parked = tucked = false; blank = empty; late = true; tick.Start(); if (!empty) { Watch1(); Draw(Quiet); if (!Visible) Show(); Draw(Quiet); } BeginInvoke((Action)Beat); Opened(); }
  Rectangle Rest() { return new Rectangle(Place(ht), new Size(wd, ht)); }
  void Fly(Rectangle a, Func<Rectangle> to, Action mid, Action end) { if (ghost != null) ghost.Close(); blank = true; Draw(Quiet); ghost = new Ghost(a); ghost.Show(); ghost.Update(); mid(); var w = Stopwatch.StartNew(); const double Ms = 210; var t = new System.Windows.Forms.Timer { Interval = 12 };
    t.Tick += (s, e) => { double q = Math.Min(1, w.ElapsedMilliseconds / Ms), k = 1 - Math.Pow(1 - q, 3); var z = to(); Func<int,int,int> m1 = (x, y) => (int)Math.Round(x + (y - x) * k); if (ghost != null && !ghost.IsDisposed) ghost.Bounds = new Rectangle(m1(a.X, z.X), m1(a.Y, z.Y), Math.Max(8, m1(a.Width, z.Width)), Math.Max(8, m1(a.Height, z.Height))); if (q < 1) return; t.Dispose(); end(); }; t.Start(); }
  void Gone() { if (ghost != null) { ghost.Close(); ghost = null; } }
  /// The meter grows into the main window. Show brings that one up, then the meter hides behind it.
  public void Grow(IntPtr main, Rectangle or, Action show) { setup = false; Fly(Rest(), () => Dpi.Box(main, or), () => { }, show); }
  public void Tuck() { tucked = true; sawMain = false; Hide(); blank = false; Gone(); }
  /// The main window shrinks into the meter, where the meter was, or to the mouse.
  public void Shrink(IntPtr main, Rectangle or, bool mouse, Action hide, Action done) { var a = Dpi.Box(main, or); tucked = false; Fly(a, () => { if (mouse) AtMouse(); return Rest(); }, () => { if (!Visible) Show(); hide(); }, () => { blank = false; Draw(Quiet); Gone(); if (mouse) Carry1(); done(); }); }
  public void Untuck() { tucked = blank = false; if (!Visible) Show(); Draw(Quiet); }
  /// Puts the top of the meter under the mouse, on whichever monitor that is.
  void AtMouse() { var c = Cursor.Position; on = Dpi.Of(c) ?? on; Fit1(on.Scale); var b = on.All; want = new Point(Math.Max(b.X, Math.Min(c.X - wd / 2, b.Right - wd)), Math.Max(b.Y, Math.Min(c.Y - Z(16), b.Bottom - ht))); }
  /// The meter sticks to the mouse until the next click puts it down.
  public void Carry1() { setup = false; tucked = blank = false; if (!Visible) Show(); if (Win) Through(false); carried = DateTime.UtcNow; if (carry) return; carry = true; float was = scale; AtMouse(); goal = want; Draw(Quiet); goal = null; var t = new System.Windows.Forms.Timer { Interval = 12 };
    t.Tick += (s, e) => { if (!carry || IsDisposed) { t.Dispose(); return; } was = scale; AtMouse(); if (scale != was) { goal = want; Draw(Quiet); goal = null; } else if (Location != want) Location = want; if ((DateTime.UtcNow - carried).TotalSeconds > 20) { carry = false; Kept(); Draw(Quiet); } }; t.Start(); }
  static readonly Dictionary<int,bool> games = new Dictionary<int,bool>();
  /// While the main window is up in the meter's place, a click back into the game brings the meter back.
  void Peek() { if (!Win) return; var f = GetForegroundWindow(); if (f == IntPtr.Zero) return; int pid; GetWindowThreadProcessId(f, out pid); if (pid == Pid) { sawMain = true; return; } if (!sawMain) return; bool g; if (!games.TryGetValue(pid, out g)) { try { using (var p = Process.GetProcessById(pid)) g = p.ProcessName.Equals("eqgame", StringComparison.OrdinalIgnoreCase); } catch { g = false; } games[pid] = g; } if (g) { sawMain = false; Return(); } }
}
partial class Main {
  Button meterBtn, backBtn; MeterWin meterWin; PetSense petSense; bool meterUp, meterIn, flying, meterCarry; DateTime flipped = DateTime.MinValue;
  /// Only the meter or this window shows at a time. It starts on with one monitor, and off with more.
  bool SwapOn { get { if (st["swap"] == "") { st["swap"] = Screen.AllScreens.Length == 1 ? "1" : "0"; st.Save(); } return st["swap"] == "1" && st["stream"] != "1"; } }
  Button MeterButton() { meterBtn = Th.Btn("Damage Meter", false); meterBtn.Enabled = false; meterBtn.Click += (s, e) => MeterToggle(); MeterLit(); Th.Tip(meterBtn, "Opens a small window that shows your damage while you fight. It stays on top of the game. This button is lit while the meter is on.\nIt counts you, your pets and monsters you charm, all in one row. Click a row to see what did the damage, and click a pet to see what it did.\nClick this again, or the X on the meter, to close it. If the meter swaps places with this page, this goes back to the meter.\nThe game's log has to be on: type  /log on  in game."); return meterBtn; }
  Button BackButton() { backBtn = Th.Btn("Bring Meter Back", false); backBtn.Enabled = false; backBtn.Click += (s, e) => MeterHere(); Th.Tip(backBtn, "Can't find the meter? This brings it to your mouse, and it follows until you click to put it down.\nIt turns the meter on if it's off."); backBtn.SizeChanged += (s, e) => { if (meterBtn.MinimumSize.Width != backBtn.Width) meterBtn.MinimumSize = new Size(backBtn.Width, 0); }; backBtn.Margin = new Padding(Th.Z(4), Th.Z(4), Th.Z(4), Th.Z(3)); return backBtn; }
  /// Lit while the meter is on, and dark like the other buttons while it's off.
  void MeterLit() { var b = meterUp ? Th.Hue : Th.Cell; var i = meterUp ? Th.OnHue : Th.Ink; if (meterBtn.BackColor != b) meterBtn.BackColor = b; if (meterBtn.ForeColor != i) meterBtn.ForeColor = i; }
  void MeterToggle() { if ((DateTime.UtcNow - flipped).TotalMilliseconds < 330 || flying) return; flipped = DateTime.UtcNow; if (!meterUp) { MeterOpen(false); return; } if (SwapOn) { ShrinkNow(false); return; } var w = meterWin; if (w != null) w.Do(w.Off); }
  void MeterHere() { if (flying) return; if (!meterUp) { flipped = DateTime.UtcNow; MeterOpen(true); return; } if (meterWin == null) { meterCarry = true; return; } if (SwapOn) ShrinkNow(true); else { var w = meterWin; w.Do(w.Carry1); } }
  void MeterOpen(bool carry) { if (mine == null || all == null) return; meterUp = true; meterCarry = carry; MeterLit(); MeterFeed(); if (meterWin != null) { var old1 = meterWin; bool empty = SwapOn || carry; old1.Do(() => old1.Again(empty)); return; } if (petSense == null) petSense = new PetSense(all, Path.Combine(dir, "spells_us_str.txt"));
    int n; bool swap = SwapOn, st1 = st["swap"] == "1", onAir = st["stream"] == "1"; float wide = 0, high = 0; var at = Point.Empty; Rectangle old = Rectangle.Empty; var q = st["meter.spot"].Split(','); var inv = System.Globalization.CultureInfo.InvariantCulture; int x, y; float a, b; if (q.Length == 4 && int.TryParse(q[0], out x) && int.TryParse(q[1], out y) && float.TryParse(q[2], System.Globalization.NumberStyles.Float, inv, out a) && float.TryParse(q[3], System.Globalization.NumberStyles.Float, inv, out b)) { at = new Point(x, y); wide = a; high = Math.Max(0, Math.Min(4000, b)); }
    else { bool mx; if (Where1.Read(st["meter.at"], out old, out mx)) { wide = old.Width / Th.Scale; high = int.TryParse(st["meter.tall"], out n) ? Math.Max(0, Math.Min(4000, n)) / Th.Scale : 0; } }
    int see = int.TryParse(st["meter.see"], out n) ? Math.Max(0, Math.Min(100, n)) : 15, size1 = int.TryParse(st["meter.zoom"], out n) && n >= 80 ? Math.Min(175, n) : 100; bool every = st["meter.group"] == "1", noSk = st["meter.noskills"] == "1"; string ding0 = st["meter.dingsaid"], said = st["meter.skillsaid"], pastAt = st["past.at"]; var sense = petSense; bool loot = st["meter.page"] == "loot"; string moteAt1 = st["motes.size"], motePick = st["motes.pick"]; MeterWin.MainAt = Handle;
    Action off = () => { bool show = SwapOn && !Visible || meterIn; meterUp = meterIn = flying = meterCarry = false; MeterLit(); if (show && !IsDisposed) Plain(); }, over = () => { meterWin = null; off(); };
    var t = new Thread(() => { try { Dpi.Real(); Application.ThreadException += (s, e) => MessageBox.Show("The damage meter hit a problem:\n\n" + e.Exception.Message, "EQL Spellbook"); if (old.Width > 0) at = Dpi.Turn(old); FightsWin.At = pastAt; MoteWin.At = moteAt1; if (motePick != "") MoteWin.Pick = motePick; var w = new MeterWin(sense, at, wide, high, see, every, size1) { NoSkills = noSk, SkillsSeen = said, DingSaid = ding0, Swap1 = st1, Stream = onAir, StartBlank = swap || carry, Looting = loot };
        w.Keep = (k, v) => Ui(() => { bool hid = k == "stream" && v == "1" && SwapOn && !Visible; st[k] = v; st.Save(); if (hid) Plain(); }); w.Home = () => Ui(BringBack); w.Away = () => Ui(() => { if (CanFocus) PutAway(); }); w.Return = () => Ui(() => ShrinkNow(false)); w.Shut = () => Ui(over); w.Parked = () => Ui(off); w.Opened = () => Ui(() => { meterWin = w; if (SwapOn) ShrinkNow(meterCarry); else if (meterCarry) w.Do(w.Carry1); meterCarry = false; }); Application.Run(w); }
      catch (Exception e) { string msg = e.Message; Ui(() => { over(); Say("The damage meter couldn't open: " + msg, Th.Bad); }); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); }
  /// This window shrinks into the meter.
  void ShrinkNow(bool mouse) { var w = meterWin; if (flying || w == null || !meterUp || Visible && !CanFocus) return; if (!Visible) { meterIn = false; if (mouse) w.Do(w.Carry1); else w.Do(w.Untuck); return; } flying = true; var h = Handle; var r = Bounds; w.Do(() => w.Shrink(h, r, mouse, () => Ui(() => PutAway()), () => Ui(() => { flying = meterIn = false; }))); }
  /// Brings this window up, right where it was left. When the two take turns, the meter grows into it.
  public void BringBack() { var w = meterWin; if (flying) return; if (w == null || !meterUp || meterIn || !SwapOn) { Plain(); return; } if (Visible && WindowState != FormWindowState.Minimized) { Plain(); meterIn = true; w.Do(w.Tuck); return; }
    if (WindowState == FormWindowState.Normal && !Where1.Seen(Bounds, Th.Z(30))) Bounds = Where1.Into(Bounds); flying = true; var h = Handle; var r = Bounds; w.Do(() => w.Grow(h, r, () => Ui(() => { Plain(); meterIn = true; flying = false; w.Do(w.Tuck); }))); }
  protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e); Where1.Home(this); } protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); Where1.Home(this); }
  /// Remembers where this window is.
  void Placed() { if (WindowState != FormWindowState.Minimized) st["win.at"] = Where1.Of(this); }
  /// The meter reads the log of the character picked here.
  void MeterFeed() { MeterWin.MoteFile = Who == "" ? "" : Path.Combine(Settings.Dir, "motes." + Who + ".txt"); string t = Who == "" ? "" : Alias.Playing(dir, Who); var l = Who == "" ? new List<string>() : Alias.Tags(Who); MeterWin.Main1 = Alias.Name(Who); MeterWin.Names = string.Join("|", l.Select(Alias.Name).ToArray()); MeterWin.Logs = string.Join("|", l.Select(x => Alias.LogOf(dir, x)).ToArray()); MeterWin.Me = Alias.Name(t); MeterWin.LogFile = t == "" ? "" : Alias.LogOf(dir, t); }
}
}
