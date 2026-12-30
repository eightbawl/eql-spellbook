using System; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Remembers where windows were left, and keeps them where they can be reached.
static class Where1 {
  public static string Text(Rectangle r, bool max) { return r.X + "," + r.Y + "," + r.Width + "," + r.Height + (max ? ",max" : ""); }
  public static bool Read(string s, out Rectangle r, out bool max) { r = Rectangle.Empty; max = false; var q = (s ?? "").Split(','); int x, y, w, h; if (q.Length < 4 || !int.TryParse(q[0], out x) || !int.TryParse(q[1], out y) || !int.TryParse(q[2], out w) || !int.TryParse(q[3], out h) || w < 50 || h < 20) return false; r = new Rectangle(x, y, w, h); max = q.Length > 4; return true; }
  /// Enough of the top strip shows on some monitor to grab it.
  public static bool Seen(Rectangle r, int high) { return Screen.AllScreens.Any(s => { var i = Rectangle.Intersect(s.Bounds, new Rectangle(r.X, r.Y, r.Width, high)); return i.Width >= Th.Z(30) && i.Height >= Th.Z(12); }); }
  /// The same window moved just far enough to be fully on the nearest monitor.
  public static Rectangle Into(Rectangle r) { var a = Screen.FromRectangle(r).WorkingArea; int w = Math.Min(r.Width, a.Width), h = Math.Min(r.Height, a.Height); return new Rectangle(Math.Max(a.X, Math.Min(r.X, a.Right - w)), Math.Max(a.Y, Math.Min(r.Y, a.Bottom - h)), w, h); }
  /// Puts a window back where it was. With nothing saved, it opens where it always did.
  public static void Back(Form f, string s) { Rectangle r; bool max; if (!Read(s, out r, out max)) return; if (r.Width < f.MinimumSize.Width) r.Width = f.MinimumSize.Width; if (r.Height < f.MinimumSize.Height) r.Height = f.MinimumSize.Height; if (!Seen(r, Th.Z(30))) r = Into(r); f.StartPosition = FormStartPosition.Manual; f.Bounds = r; if (max) f.WindowState = FormWindowState.Maximized; }
  public static string Of(Form f) { return Text(f.WindowState == FormWindowState.Normal ? f.Bounds : f.RestoreBounds, f.WindowState == FormWindowState.Maximized); }
}
}
