using System; using System.Drawing; using System.Runtime.InteropServices; using System.Windows.Forms;
namespace EqlSets {
/// Monitors can each have their own scaling, like 150% on one and 100% on the other. The damage meter asks Windows for real pixels and
/// sizes itself for the monitor it's on. The other windows leave that to Windows. On an older Windows this does nothing.
static class Dpi {
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; } [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
  [StructLayout(LayoutKind.Sequential)] struct INFO { public int Size; public RECT All, Work; public int Flags; }
  [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c); [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref RECT r, int how); [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT p, int how); [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref INFO i); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r); [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr h, int kind, out int x, out int y);
  static readonly bool Win = Environment.OSVersion.Platform == PlatformID.Win32NT;
  [ThreadStatic] static bool real;
  /// From here on, this thread works in real pixels.
  public static void Real() { if (!Win) return; foreach (int c in new[]{-4, -3}) try { if (SetThreadDpiAwarenessContext((IntPtr)c) != IntPtr.Zero) { real = true; return; } } catch { return; } }
  /// Does something the way the program's other windows do it, then goes back to real pixels.
  public static void Plain(Action a) { if (!real) { a(); return; } var was = SetThreadDpiAwarenessContext((IntPtr)(-2)); real = false; try { a(); } finally { SetThreadDpiAwarenessContext(was); real = true; } }
  /// One monitor, as this thread sees it. Scale is 1 at 100% and 1.5 at 150%.
  public class Mon { public IntPtr H; public Rectangle All, Work; public float Scale; }
  static Rectangle To(RECT r) { return Rectangle.FromLTRB(r.L, r.T, r.R, r.B); }
  /// What a monitor is like now, or null when it's gone.
  public static Mon Look(IntPtr h) {
    if (!Win) { int n = (int)h - 1; var all = Fake(); return n < 0 || n >= all.Length ? null : all[n]; }
    var i = new INFO { Size = Marshal.SizeOf(typeof(INFO)) }; if (h == IntPtr.Zero || !GetMonitorInfo(h, ref i)) return null; var m = new Mon { H = h, All = To(i.All), Work = To(i.Work), Scale = Th.Scale }; if (real) try { int x, y; if (GetDpiForMonitor(h, 0, out x, out y) == 0 && x > 0) m.Scale = Math.Max(1f, x / 96f); } catch { } return m; }
  static Mon[] Fake() {
#if TEST
    if (Environment.GetEnvironmentVariable("TWO") != null) { var b = Screen.PrimaryScreen.Bounds; int w = b.Width / 2; var l = new Rectangle(b.X, b.Y, w, b.Height); var r = new Rectangle(b.X + w, b.Y, b.Width - w, b.Height); return new[]{new Mon { H = (IntPtr)1, All = l, Work = l, Scale = 1.5f }, new Mon { H = (IntPtr)2, All = r, Work = r, Scale = 1f }}; }
#endif
    var s = Screen.AllScreens; var o = new Mon[s.Length]; for (int i = 0; i < s.Length; i++) o[i] = new Mon { H = (IntPtr)(i + 1), All = s[i].Bounds, Work = s[i].WorkingArea, Scale = Th.Scale }; return o; }
  /// The monitor that most of this is on, or the nearest one.
  public static Mon Of(Rectangle r) { if (Win) { var q = new RECT { L = r.X, T = r.Y, R = r.Right, B = r.Bottom }; return Look(MonitorFromRect(ref q, 2)); } var c = new Point(r.X + r.Width / 2, r.Y + r.Height / 2); return Of(c); }
  public static Mon Of(Point p) { if (Win) return Look(MonitorFromPoint(new POINT { X = p.X, Y = p.Y }, 2)); Mon best = null; long d = long.MaxValue; foreach (var m in Fake()) { long x = Math.Max(0, Math.Max(m.All.X - p.X, p.X - m.All.Right + 1)), y = Math.Max(0, Math.Max(m.All.Y - p.Y, p.Y - m.All.Bottom + 1)); if (x * x + y * y < d) { d = x * x + y * y; best = m; } } return best; }
  /// Where a window is, as this thread sees it.
  public static Rectangle Box(IntPtr h, Rectangle or) { RECT r; if (!Win || !GetWindowRect(h, out r)) return or; return To(r); }
  /// A place that was saved the old way, in the main window's pixels, turned into real ones.
  public static Point Turn(Rectangle r) { if (!real) return r.Location; Mon a = null; Plain(() => a = Of(r)); var b = a == null ? null : Look(a.H); if (b == null || a.All.Width < 1 || a.All.Height < 1) return r.Location; return new Point(b.All.X + (int)Math.Round((r.X - a.All.X) * (double)b.All.Width / a.All.Width), b.All.Y + (int)Math.Round((r.Y - a.All.Y) * (double)b.All.Height / a.All.Height)); }
}
static partial class Th { /// How much Windows enlarges the main window's text: 1 at 100%, 1.5 at 150%.
  public static float Scale { get { Z(1); return k; } } }
}
