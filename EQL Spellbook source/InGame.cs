using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Text.RegularExpressions;
namespace EqlSets {
/// The game reads a loadout's files only the first time it's opened after the game starts. Until then, a save here is picked up even while the game is running.
/// Opening a loadout makes the game write its UI file right away, so file times show which ones have been opened. When in doubt, a loadout counts as opened.
partial class Main {
  static bool IsGame(Process p) { try { if (p.HasExited) return false; } catch { } string at; try { at = Path.GetDirectoryName(p.MainModule.FileName); } catch { return true; } try { return string.IsNullOrEmpty(at) || Directory.GetFiles(at, "*_LO*.ini").Any(f => LoRx.IsMatch(Path.GetFileName(f))); } catch { return true; } }
  /// True while EverQuest Legends is running. Other EverQuest games use the same program name, so one whose folder has no loadout files doesn't count. If the folder can't be read, it counts.
  public static bool GameOpen() { try { foreach (var p in Process.GetProcessesByName("eqgame")) using (p) if (IsGame(p)) return true; return false; } catch { return true; } }
  /// When the running game started, or null when that can't be worked out. The earliest answer wins, because that's the careful one.
  static DateTime? GameStart(string folder) { var l = new List<DateTime>(); try { foreach (var p in Process.GetProcessesByName("eqgame")) using (p) if (IsGame(p)) try { l.Add(p.StartTime); } catch { } } catch { }
    try { using (var r = new StreamReader(new FileStream(Path.Combine(Path.Combine(folder, "Logs"), "dbg.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Data.L1)) for (int i = 0; i < 40; i++) { var s = r.ReadLine(); if (s == null) break; var m = Regex.Match(s, @"^\[(\w{3} \w{3} +\d+ [\d:]{8} \d{4})\]\d+:Starting EverQuest"); DateTime t; if (m.Success && DateTime.TryParseExact(Regex.Replace(m.Groups[1].Value, " +", " "), "ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) { l.Add(t); break; } } } catch { }
    return l.Count == 0 ? (DateTime?)null : l.Min(); }
  /// The game is running and has already read this loadout, or might have. A save would be lost.
  bool Locked(string file) { if (!GameOpen()) return false; try { var m = LoRx.Match(Path.GetFileName(file)); if (!m.Success) return true; string folder = Path.GetDirectoryName(file), who1 = m.Groups[1].Value; int n = int.Parse(m.Groups[2].Value); var s = GameStart(folder); if (s == null) return true; var start = s.Value.AddSeconds(-5);
      var ui = new Dictionary<int,DateTime>(); var rx = new Regex("^UI_" + Regex.Escape(who1) + @"_LO(\d+)\.ini$", RegexOptions.IgnoreCase); foreach (var f in Directory.GetFiles(folder, "UI_" + who1 + "_LO*.ini")) { var q = rx.Match(Path.GetFileName(f)); if (q.Success) ui[int.Parse(q.Groups[1].Value)] = File.GetLastWriteTime(f); }
      if (!ui.ContainsKey(n) || ui[n] >= start) return true; if (!ui.Values.Any(t => t >= start) && ui[n] == ui.Values.Max()) return true; // nobody's file is new yet: the last one used is the one they logged in on
      var rd = st["read." + who1 + "." + n].Split(' ')[0]; if (rd != "" && string.CompareOrdinal(rd, start.ToString("yyyyMMddHHmmss")) >= 0) return true;
      var at = File.GetLastWriteTimeUtc(file); return at.ToLocalTime() >= start && at.Ticks.ToString() != st["wrote." + who1 + "." + n]; } catch { return true; } }
  /// Remembers our own writes, so they aren't taken for the game's.
  void Wrote(string file) { var m = LoRx.Match(Path.GetFileName(file)); if (m.Success) st["wrote." + m.Groups[1].Value + "." + m.Groups[2].Value] = File.GetLastWriteTimeUtc(file).Ticks.ToString(); }
  /// Nothing goes into a loadout the game has already read. Returns true once it's fine, or false when the player goes back.
  bool Closed(IEnumerable<string> files = null) { Func<bool> no = () => files == null ? GameOpen() : files.Any(Locked); if (!no()) return true; using (var d = new CautionDialog(no, files != null)) return d.ShowDialog(asker ?? this) == System.Windows.Forms.DialogResult.OK && !no(); }
  string Next(IEnumerable<int> l) { return GameOpen() ? "Swap to " + (l.Count() == 1 ? "it" : "each one") + " in the game to use the new sets." : "You can log in now."; }
}
}
