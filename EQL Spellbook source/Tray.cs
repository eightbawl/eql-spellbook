using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace EqlSets {
/// Minimize puts the program away with an icon by the clock. X still closes it.
partial class Main {
  NotifyIcon tray;
  // ---- a program left running looks for a new version every hour ----
#if TEST
  const int Every = 15000;
#else
  const int Every = 60 * 60 * 1000;
#endif
  string ready = ""; bool updTip; void AutoCheck() { var t = new System.Windows.Forms.Timer { Interval = Every }; t.Tick += (s, e) => Online.Quiet(v => Ui(() => Heard(v))); t.Start(); FormClosed += (s, e) => t.Dispose(); }
  /// One small message by the clock for each new version, or a line at the bottom when the window is open. Nothing installs until it's clicked.
  void Heard(string v) { if (ready == v) return; ready = v; if (Visible) { ReadyNote(); return; } if (tray == null) return; updTip = true; tray.Text = "EQL Spellbook: version " + v + " is ready"; tray.ShowBalloonTip(8000, "EQL Spellbook " + v + " is ready", "Click here to see what's new and update.", ToolTipIcon.None); }
  void ReadyNote() { if (ready != "") Say("Version " + ready + " is ready. Click Settings, then What's New, to get it.", Th.HueInk); }
  /// The minimize button, and minimizing from the taskbar. The window is hidden as it stands, so it comes back the same size. With one of its own windows open, it minimizes the usual way.
  protected override void WndProc(ref Message m) { if (m.Msg == 0x112 && ((long)m.WParam & 0xFFF0) == 0xF020 && CanFocus && Environment.OSVersion.Platform == PlatformID.Win32NT && (meterIn || PutAway())) { if (meterIn) ShrinkNow(false); return; } base.WndProc(ref m); }
  bool PutAway() { try { Placed(); Remember(); Stash(); st.Save();
      if (tray == null) { var m = new ContextMenuStrip { ShowImageMargin = false, BackColor = Th.Card, ForeColor = Th.Ink, Font = new Font("Segoe UI", 9.5f), Renderer = new DarkMenu() }; m.Items.Add("Open", null, (s, a) => BringBack()); m.Items.Add("Close", null, (s, a) => Close()); foreach (ToolStripItem i in m.Items) i.ForeColor = Th.Ink; tray = new NotifyIcon { Icon = Icon, Text = "EQL Spellbook", ContextMenuStrip = m }; tray.MouseClick += (s, a) => { if (a.Button == MouseButtons.Left) BringBack(); }; tray.BalloonTipClicked += (s, a) => { bool u = updTip; BringBack(); if (u) Newer(); }; FormClosed += (s, a) => { tray.Visible = false; tray.Dispose(); }; }
      tray.Visible = true; Hide(); if (st["staytold"] == "") { st["staytold"] = "1"; st.Save(); updTip = false; tray.ShowBalloonTip(6000, "EQL Spellbook is still running", "Click this icon to open it. Right-click it to close it.", ToolTipIcon.None); } return true; } catch { BringBack(); return false; } }
  void Plain() { if (!Visible) Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; if (tray != null) tray.Visible = false; One.Up(this); ReadyNote(); }
  class DarkMenu : ToolStripProfessionalRenderer { protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { using (var b = new SolidBrush(e.Item.Selected ? Color.FromArgb(62, 68, 82) : Th.Card)) e.Graphics.FillRectangle(b, new Rectangle(Point.Empty, e.Item.Size)); } protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Th.Card)) e.Graphics.FillRectangle(b, e.AffectedBounds); } }
}
}
