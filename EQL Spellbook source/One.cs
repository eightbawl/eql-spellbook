using System; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms;
namespace EqlSets {
/// Keeps the program to one open window. Opening it again brings up the one that's already open.
static class One {
  const string Key = "Local\\EQLSpellbook."; static Mutex mine; static bool held; static EventWaitHandle bell;
  [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr h); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int how); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  static bool Get(int ms) { try { held = mine.WaitOne(ms); } catch (AbandonedMutexException) { held = true; } return held; }
  /// True when this copy may open. The short wait covers a copy that is just closing.
  public static bool Take() { if (Environment.OSVersion.Platform != PlatformID.Win32NT) return true;
    try { mine = new Mutex(false, Key + "Open"); bell = new EventWaitHandle(false, EventResetMode.AutoReset, Key + "Show"); if (Get(700)) { bell.Reset(); return true; }
      // a newer download must not be hidden behind the older copy that is still open
      Version v; string was = Settings.Load()["exever"]; if (Version.TryParse(was, out v) && Update.Newer(v)) { while (MessageBox.Show("An older EQL Spellbook is still running. Close it, then click Retry to use version " + Update.Name + ".\n\nIf you don't see its window, right-click its icon by the clock and click Close.", "EQL Spellbook", MessageBoxButtons.RetryCancel, MessageBoxIcon.Information) == DialogResult.Retry) if (Get(1500)) return true; }
      try { AllowSetForegroundWindow(-1); } catch { } bell.Set(); return false; } catch { return true; } }
  /// Lets the next copy open. Called just before this one starts another and closes.
  public static void Free() { if (!held) return; held = false; try { mine.ReleaseMutex(); } catch { } }
  /// Waits for another copy to ask for this window.
  public static void Listen(Main f) { if (bell == null) return; var t = new Thread(() => { while (true) { try { bell.WaitOne(); if (f.IsDisposed) return; if (f.IsHandleCreated) f.BeginInvoke((Action)f.BringBack); } catch { return; } } }) { IsBackground = true }; t.Start(); }
  public static void Up(Form f) { try { if (IsIconic(f.Handle)) ShowWindow(f.Handle, 9); var top = GetLastActivePopup(f.Handle); SetForegroundWindow(top == IntPtr.Zero ? f.Handle : top); } catch { } }
}
}
