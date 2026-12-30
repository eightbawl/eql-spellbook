using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Net; using System.Text; using System.Threading; using System.Windows.Forms;
namespace EqlSets {
/// Sends what the player typed to the feedback form. Nothing is sent until they click Send, and the window shows all of it.
static class Feedback {
#if TEST
  const string Form = "http://127.0.0.1:8765/form/";
#else
  const string Form = "https://docs.google.com/forms/d/e/1FAIpQLSdw8tbn6dmC6XZiBgOK5vjZH5ibTXFFgDaBEY5qeyEgQ2sP7Q/";
#endif
  /// The form's own numbers for its questions: kind, message, version, classes and level, used most, how to reach them.
  static readonly string[] Ask = {"150069638", "1932404017", "752288860", "1053611816", "1636354910", "1479672929"};
  /// These have to match the choices on the form, letter for letter.
  public static readonly string[] Kinds = {"Something isn't working", "I have an idea", "I have a question", "I just want to say something"};
  public static Func<string> Playing = () => "";
  static string Pack(string[] v) { return string.Join("&", v.Select((x, i) => x == "" ? null : "entry." + Ask[i] + "=" + Uri.EscapeDataString(x)).Where(x => x != null).ToArray()); }
  /// The form's web page with these answers filled in, for when sending doesn't work.
  public static string Page(string[] v) { return Form + "viewform?usp=pp_url&" + Pack(v); }
  /// True once the form has taken it. "sure" is false when it may have gone through anyway.
  public static bool Send(string[] v, out bool sure) { sure = true; try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { } var data = Encoding.ASCII.GetBytes(Pack(v) + "&fvv=1&pageHistory=0");
    for (int k = 0; k < 2; k++) { bool out1 = false; try { var q = (HttpWebRequest)WebRequest.Create(Form + "formResponse"); if (k == 0) q.Proxy = null; q.Method = "POST"; q.ContentType = "application/x-www-form-urlencoded"; q.UserAgent = "EQL-Spellbook"; q.Timeout = 15000; q.ReadWriteTimeout = 15000; q.ServicePoint.Expect100Continue = false; q.ContentLength = data.Length;
        using (var s = q.GetRequestStream()) s.Write(data, 0, data.Length); out1 = true; using (var r = (HttpWebResponse)q.GetResponse()) using (var t = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { string b = t.ReadToEnd(); /* when an answer is refused, the form comes back to be filled in again */ return r.StatusCode == HttpStatusCode.OK && r.ResponseUri.AbsolutePath.EndsWith("/formResponse") && b.IndexOf("<form", StringComparison.OrdinalIgnoreCase) < 0; } }
      catch (WebException e) { if (e.Response != null) return false; if (out1) { sure = false; return false; } } catch { return false; } } // only tries again when nothing had gone out yet
    return false; }
}
class FeedbackDialog : DarkForm {
  readonly List<RadioButton> kind = new List<RadioButton>(); readonly TextBox msg, most, reach; readonly CheckBox play; readonly Label say; readonly Button send, no; bool busy, sent; readonly string who = "";
  static TextBox Box(int x, int y, int w, int h, int max) { return new TextBox { Multiline = h > 0, ScrollBars = h > 0 ? ScrollBars.Vertical : ScrollBars.None, AcceptsReturn = h > 0, MaxLength = max, BackColor = Th.Card, ForeColor = Th.Ink, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10.5f), Bounds = new Rectangle(x, y, w, h > 0 ? h : Th.Z(28)) }; }
  Label Put(string t, Color c, float z, int x, int y) { var l = Th.Lbl(t, c, z); l.UseMnemonic = false; l.Location = new Point(x, y); Controls.Add(l); return l; }
  public FeedbackDialog() {
    Text = "Send Feedback"; BackColor = Th.Bg; ForeColor = Th.Ink; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.None; ClientSize = Th.Fit(600, 572); StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false; ShowIcon = false; int x = Th.Z(20), w = ClientSize.Width - 2 * x, y = Th.Z(14);
    Put("What kind of feedback is this?", Th.Ink, 11.5f, x - Th.Z(2), y); y += Th.Z(30); for (int i = 0; i < Feedback.Kinds.Length; i++) { var r = new RadioButton { Text = Feedback.Kinds[i], AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 10.5f), ForeColor = Th.Ink, Location = new Point(x + i % 2 * Th.Z(250), y + i / 2 * Th.Z(28)) }; r.CheckedChanged += (s, e) => Look(); kind.Add(r); Controls.Add(r); } y += Th.Z(68);
    Put("Tell me about it", Th.Ink, 11.5f, x - Th.Z(2), y); y += Th.Z(28); msg = Box(x, y, w, Th.Z(150), 4000); msg.TextChanged += (s, e) => Look(); Controls.Add(msg); y += Th.Z(162);
    try { who = Feedback.Playing(); } catch { } play = new CheckBox { Text = "Include my classes and level:  " + who, AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 10f), Checked = false, Visible = who != "", Location = new Point(x, y) }; Controls.Add(play); y += Th.Z(34);
    Put("What part of the program do you use the most? (optional)", Th.Ink, 10f, x - Th.Z(2), y); y += Th.Z(24); most = Box(x, y, w, 0, 200); Controls.Add(most); y += Th.Z(40);
    Put("How can I reach you, if you'd like a reply? (optional)", Th.Ink, 10f, x - Th.Z(2), y); y += Th.Z(24); reach = Box(x, y, w, 0, 200); Controls.Add(reach); Th.Tip(reach, "A Discord name works best. Leave it blank if you don't need a reply."); y += Th.Z(42);
    var n = Put("This sends what you see here and your version, " + EqlSets.Update.Name + ". Nothing else, and not until you click Send.", Th.Dim, 9f, x - Th.Z(2), y); n.AutoSize = false; n.Size = new Size(w, Th.Z(36));
    int bot = ClientSize.Height - Th.Z(54); say = Put("", Th.Dim, 9.5f, x - Th.Z(2), bot + Th.Z(9)); say.AutoSize = false; say.Size = new Size(Th.Z(330), Th.Z(24)); var row = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Bounds = new Rectangle(ClientSize.Width - Th.Z(230), bot, Th.Z(216), Th.Z(48)) }; send = Th.Btn("Send", true); no = Th.Btn("Cancel", false); no.DialogResult = DialogResult.Cancel; row.Controls.Add(send); row.Controls.Add(no); Controls.Add(row); CancelButton = no; Th.Tip(send, "Sends this to the person who makes the program."); send.Click += (s, e) => Go();
    FormClosing += (s, e) => { if (busy) { e.Cancel = true; return; } if (!sent && msg.Text.Trim() != "" && MessageBox.Show(this, "You haven't sent this yet. Close it anyway?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { e.Cancel = true; DialogResult = DialogResult.None; } }; Look();
  }
  void Look() { bool k = kind.Any(r => r.Checked), m = msg.Text.Trim() != ""; send.Enabled = !busy && k && m; if (!busy) say.Text = k && m ? "" : k ? "Type your message to turn on Send." : "Pick one at the top to turn on Send."; }
  string[] Values() { return new[]{kind.First(r => r.Checked).Text, msg.Text.Trim(), EqlSets.Update.Name, play.Checked ? who : "", most.Text.Trim(), reach.Text.Trim()}; }
  void Go() { var v = Values(); busy = true; Look(); no.Enabled = false; say.Text = "Sending..."; var t = new Thread(() => { bool sure, ok = Feedback.Send(v, out sure); try { BeginInvoke((Action)(() => Done(v, ok, sure))); } catch { } }); t.IsBackground = true; t.Start(); }
  void Done(string[] v, bool ok, bool sure) { busy = false; no.Enabled = true; Look(); if (ok) { sent = true; MessageBox.Show(this, "Sent. Thank you!", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); Close(); return; }
    if (MessageBox.Show(this, (sure ? "It couldn't be sent from here." : "The connection dropped, so I can't tell if it was sent.") + "\n\nOpen the feedback page in your browser instead? What you typed will be filled in, and you click Submit there.", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
    string u = Feedback.Page(v); bool cut = u.Length > 1900; try { if (cut) { Clipboard.SetText(v[1]); var z = (string[])v.Clone(); z[1] = ""; u = Feedback.Page(z); } System.Diagnostics.Process.Start(u); sent = true; if (cut) MessageBox.Show(this, "Your message was too long to fill in, so it's been copied. Click \"Tell me about it\" on the page and press Ctrl+V.", Text); Close(); } catch (Exception x) { MessageBox.Show(this, x.Message, Text); } }
}
}
