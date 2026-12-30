using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Net; using System.Security.Cryptography; using System.Text; using System.Text.RegularExpressions; using System.Threading; using System.Web.Script.Serialization; using System.Windows.Forms;
namespace EqlSets {
/// Looks for a newer version on the program's GitHub page. It only asks what the newest one is, and sends nothing about the player. (Feedback.cs sends what the player types there, when they click Send.)
static class Online {
#if TEST
  const string Latest = "http://127.0.0.1:8765/latest", Files = "http://127.0.0.1:8765/dl/";
#else
  const string Latest = "https://api.github.com/repos/eightbawl/eql-spellbook/releases/latest", Files = "https://github.com/eightbawl/eql-spellbook/releases/download/";
#endif
  const string Page = "https://github.com/eightbawl/eql-spellbook/releases/latest", App = "EQL Spellbook"; const int Most = 60 * 1024 * 1024;
  class Found { public string Name, Notes, Url, Sha; public long Size; public bool Must; }
  static Found got; static Thread look; static bool asked; public static bool Waiting { get { return got != null; } } /* a newer version was found */ public static bool Restart; // Restart: the new version is in place and should be opened
  public static void Begin() { Sweep(); try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { } look = new Thread(() => { try { got = Read(Encoding.UTF8.GetString(Get(Latest, 2000000, 8000, null))); } catch { } }); look.IsBackground = true; look.Start(); }
  /// Looks again because the player asked. The answer goes to "done": "new", "same", or what went wrong.
  public static void Again(Action<string> done) { asked = false; got = null; look = new Thread(() => { string r; try { got = Read(Encoding.UTF8.GetString(Get(Latest, 2000000, 10000, null))); r = got == null ? "same" : "new"; } catch (Exception e) { r = "Couldn't check for updates. " + (e is WebException && ((WebException)e).Response != null ? "GitHub didn't answer the way it should. Try again in a few minutes." : "Check your internet connection and try again."); } done(r); }); look.IsBackground = true; look.Start(); }
  /// Looks without a word, for a program that has been left running. Only speaks up when there's something newer.
  public static void Quiet(Action<string> found) { if (look != null && look.IsAlive) return; look = new Thread(() => { try { var f = Read(Encoding.UTF8.GetString(Get(Latest, 2000000, 10000, null))); if (f != null) found(f.Name); } catch { } }); look.IsBackground = true; look.Start(); }
  /// True when the program should close, because it was updated or the player chose to quit. With no internet nothing happens.
  public static bool Ask(int wait, IWin32Window over) { if (asked || look == null) return false; if (wait > 0) look.Join(wait); if ((wait >= 0 && look.IsAlive) || got == null) return false; asked = true; using (var d = new UpdateDialog(got.Name, Update.Name, got.Notes, got.Must)) { var r = over == null ? d.ShowDialog() : d.ShowDialog(over); if (r != DialogResult.OK) return got.Must; if (d.Why == null) { Restart = true; return true; }
      MessageBox.Show("The update didn't work, so nothing was changed. You can keep using this version.\n\n" + d.Why + "\n\nYou can also download it yourself here:\n" + Page, App, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; } }
  /// The newest release, or null when this copy is already up to date.
  static Found Read(string json) { var o = new JavaScriptSerializer { MaxJsonLength = 4000000 }.Deserialize<Dictionary<string,object>>(json); Func<IDictionary<string,object>,string,string> s = (d, k) => { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; };
    var m = Regex.Match(s(o, "tag_name").Replace(",", "."), @"\d+(\.\d+)+"); Version v1; if (!m.Success || !Version.TryParse(m.Value, out v1) || v1 <= Update.Short) return null; object l; if (!o.TryGetValue("assets", out l)) return null;
    foreach (var a in ((System.Collections.IEnumerable)l).OfType<Dictionary<string,object>>()) { string u = s(a, "browser_download_url"); long size; if (!s(a, "name").EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !u.StartsWith(Files, StringComparison.OrdinalIgnoreCase) || !long.TryParse(s(a, "size"), out size) || size < 100000 || size > Most) continue;
      string body = s(o, "body").Replace("\r", ""), sha = s(a, "digest"); var must = new Regex(@"^[\W_]*required[\W_]*$", RegexOptions.IgnoreCase); var lines = body.Split('\n'); var notes = string.Join("\n", lines.Where(x => !must.IsMatch(x)).Select(x => Regex.Replace(Regex.Replace(x, @"\*\*|`|^#+\s*", ""), @"^\s*[-*]\s+", "\u2022 ")).ToArray()).Trim(); if (notes.Length > 4000) notes = notes.Substring(0, 4000) + "...";
      return new Found { Name = m.Value, Notes = notes, Url = u, Size = size, Must = lines.Any(x => must.IsMatch(x)), Sha = sha.StartsWith("sha256:") ? sha.Substring(7) : "" }; }
    return null; }
  /// Tries a plain connection first, since looking for a proxy can take a long time on some computers.
  static byte[] Get(string url, int most, int ms, Action<int> tell) { try { return Get(url, most, ms, tell, true); } catch (WebException e) { if (e.Response != null) throw; return Get(url, most, ms, tell, false); } }
  static byte[] Get(string url, int most, int ms, Action<int> tell, bool direct) { var q = (HttpWebRequest)WebRequest.Create(url); if (direct) q.Proxy = null; q.UserAgent = "EQL-Spellbook"; q.Timeout = ms; q.ReadWriteTimeout = 20000; if (tell == null) q.Accept = "application/vnd.github+json";
    using (var r = q.GetResponse()) using (var i = r.GetResponseStream()) using (var o = new MemoryStream()) { var b = new byte[32768]; int n; while ((n = i.Read(b, 0, b.Length)) > 0) { o.Write(b, 0, n); if (o.Length > most) throw new IOException("The file is bigger than it should be."); if (tell != null) tell((int)o.Length); } return o.ToArray(); } }
  /// Downloads the new version, checks it, then puts it where this one is. The old one is only moved out of the way once the new one has passed. Returns what went wrong, or null.
  public static string Install(Action<int> tell) { string me = Application.ExecutablePath, tmp = me + ".new", old = me + ".old"; var f = got; try {
      var data = Get(f.Url, Most, 20000, n => tell((int)(n * 100L / f.Size))); if (data.Length != f.Size) throw new IOException("The download didn't finish."); if (f.Sha != "") using (var h = SHA256.Create()) if (!BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").Equals(f.Sha, StringComparison.OrdinalIgnoreCase)) throw new IOException("The download was damaged.");
      File.WriteAllBytes(tmp, data); if (!Update.IsNewer(tmp)) throw new IOException("The file on the page isn't a newer version of this program.");
      if (File.Exists(old)) File.Delete(old); File.Move(me, old); try { File.Move(tmp, me); } catch { File.Move(old, me); throw; } try { File.SetAttributes(old, FileAttributes.Hidden); } catch { } return null; }
    catch (Exception e) { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } return e is UnauthorizedAccessException ? "Windows wouldn't let the program change files in its folder. Try moving it to your Desktop." : e.Message; } }
  /// Clears away the version an update replaced. It can still be closing, so this tries for a little while.
  static void Sweep() { string old = Application.ExecutablePath + ".old"; if (!File.Exists(old)) return; var t = new Thread(() => { for (int i = 0; i < 40; i++) { try { File.SetAttributes(old, FileAttributes.Normal); File.Delete(old); return; } catch { Thread.Sleep(500); } } }); t.IsBackground = true; t.Start(); }
}
class UpdateDialog : DarkForm {
  public string Why; bool working;
  public UpdateDialog(string to, string from, string notes, bool must) {
    Text = "EQL Spellbook update"; BackColor = Th.Bg; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None; ClientSize = Th.Fit(560, 440); StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
    int x = Th.Z(18), w = ClientSize.Width - 2 * x; var a = Th.Lbl("Version " + to + " is ready", Th.Ink, 14f); a.Location = new Point(x, Th.Z(14)); Controls.Add(a);
    var b = Th.Lbl("You have " + from + ". " + (must ? "You need this update to keep using the program. " : "") + "Your settings and custom sets are kept, and nothing in your game changes.", must ? Th.HueInk : Th.Dim, 9.5f); b.AutoSize = false; b.Bounds = new Rectangle(x, Th.Z(48), w, Th.Z(48)); Controls.Add(b);
    int bot = ClientSize.Height - Th.Z(58); var t = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = Th.Card, ForeColor = Th.Ink, TabStop = false, Text = (notes == "" ? "No notes for this version." : notes).Replace("\n", "\r\n"), Bounds = new Rectangle(x + Th.Z(4), Th.Z(104), w - Th.Z(4), bot - Th.Z(116)) }; Controls.Add(t);
    var say = Th.Lbl("", Th.Dim, 9.5f); say.Location = new Point(x, bot + Th.Z(12)); Controls.Add(say); var row = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Bounds = new Rectangle(ClientSize.Width - Th.Z(330), bot, Th.Z(318), Th.Z(50)) }; var ok = Th.Btn("Update Now", true); var no = Th.Btn(must ? "Close the Program" : "Not Now", false); no.DialogResult = DialogResult.Cancel; row.Controls.Add(ok); row.Controls.Add(no); Controls.Add(row); AcceptButton = ok; CancelButton = no; ActiveControl = ok;
    Th.Tip(ok, "Downloads the new version, puts it in place of this one, and opens it."); Th.Tip(no, must ? "Closes the program without updating." : "Opens the version you have. It asks again next time.");
    Action<Action> ui = go => { try { BeginInvoke(go); } catch { } }; ok.Click += (s, e) => { working = true; ok.Enabled = no.Enabled = false; say.Text = "Downloading..."; int last = -1; var th = new Thread(() => { string why = Online.Install(p => { if (p == last) return; last = p; ui(() => say.Text = "Downloading... " + Math.Min(100, p) + "%"); }); ui(() => { Why = why; working = false; DialogResult = DialogResult.OK; }); }); th.IsBackground = true; th.Start(); };
    FormClosing += (s, e) => { if (working) e.Cancel = true; };
  }
}
}
