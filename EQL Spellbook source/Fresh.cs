using System; using System.Diagnostics; using System.IO; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Sets the player's settings aside so the program starts like new, and brings them back. Game files are never touched here.
static class FreshStart {
  static string Dir { get { return Settings.Dir; } } static string Aside { get { return Settings.Dir + " - mine"; } } static string Tried { get { return Settings.Dir + " - last fresh start"; } }
  public static bool On { get { return Directory.Exists(Aside); } }
  /// Asks first, then closes this copy and starts another that does the swap once this one is gone.
  public static void Ask(IWin32Window w) { bool on = On; var a = MessageBox.Show(w, on ? "Bring back your own settings and custom sets?\n\nAnything you set up during this fresh start is put away. The program closes and opens again." : "Start like it's the first time you've opened this program?\n\nYour settings and custom sets are set aside, not deleted. To get them back, click Bring My Settings Back on this same screen.\n\nYour game files stay as they are, and Save This Loadout still changes your real loadout.\n\nThe program closes and opens again.", on ? "Bring My Settings Back" : "Start fresh", MessageBoxButtons.OKCancel, MessageBoxIcon.Question); if (a != DialogResult.OK) return;
    try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, (on ? "--back " : "--fresh ") + Process.GetCurrentProcess().Id) { UseShellExecute = false }); } catch (Exception e) { MessageBox.Show(w, "Couldn't start over: " + e.Message + "\n\nNothing was changed.", "EQL Spellbook"); return; } Application.Exit(); }
  /// Runs at startup, before any settings are read.
  public static void Swap() { var q = Environment.GetCommandLineArgs(); int i = Array.FindIndex(q, x => x == "--fresh" || x == "--back"), id; if (i < 0) return; bool back = q[i] == "--back";
    try { if (i + 1 < q.Length && int.TryParse(q[i + 1], out id)) { Process p = null; try { p = Process.GetProcessById(id); } catch { } if (p != null && !p.WaitForExit(20000)) throw new Exception("The other window didn't close in time."); }
      if (back) { if (!On) return; if (Directory.Exists(Dir)) { if (Directory.Exists(Tried)) Directory.Delete(Tried, true); Directory.Move(Dir, Tried); } try { Directory.Move(Aside, Dir); } catch { if (!Directory.Exists(Dir) && Directory.Exists(Tried)) Directory.Move(Tried, Dir); throw; } }
      else { if (On) return; if (Directory.Exists(Dir)) Directory.Move(Dir, Aside); } }
    catch (Exception e) { MessageBox.Show((back ? "Your settings couldn't be brought back: " : "Couldn't start fresh: ") + e.Message + "\n\nNothing was lost. Close the program and try again.", "EQL Spellbook"); } }
}
}
