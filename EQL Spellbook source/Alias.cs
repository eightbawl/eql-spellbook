using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Threading;
namespace EqlSets {
/// A character can play under other names. Each one gets its own log and inventory file from the game, but they share the loadouts, so SYNC still saves Mainname_LO3.txt while playing as an alias. That's how the two are linked.
public static class Alias {
  static readonly object gate = new object(); static readonly Dictionary<string,List<string>> known = new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase); static readonly Dictionary<string,long> looked = new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
  /// The name on its own, from "Yourname_server".
  public static string Name(string tag) { return tag.Split('_')[0]; }
  public static string LogOf(string dir, string tag) { return Path.Combine(Path.Combine(dir, "Logs"), "eqlog_" + tag + ".txt"); }
  /// The character first, then each alias found so far, like "Othername_server".
  public static List<string> Tags(string who) { var l = new List<string>{who}; lock (gate) { List<string> a; if (known.TryGetValue(who, out a)) l.AddRange(a); } return l; }
  public static bool Any(string who) { return Tags(who).Count > 1; }
  public static void Load(string who, string saved) { lock (gate) known[who] = saved.Split(';').Where(x => x != "" && !x.Equals(who, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); }
  public static string Save(string who) { return string.Join(";", Tags(who).Skip(1).ToArray()); }
  /// Looks in the server's other logs for this character's SYNC files. A name with loadout files of its own is another character, whose hotbar may just have been copied. Returns the names that are new.
  public static List<string> Find(string dir, string who) { var got = new List<string>(); int cut = who.IndexOf('_'); if (cut < 1) return got; string server = who.Substring(cut + 1); var rx = new Regex(@"^eqlog_([A-Za-z]+)_" + Regex.Escape(server) + @"\.txt$", RegexOptions.IgnoreCase); var line = new Regex(@"^\[[^\]]{24}\] Outputfile Complete: " + Regex.Escape(Name(who)) + @"_LO\d+\.txt", RegexOptions.IgnoreCase | RegexOptions.Multiline);
    try { foreach (var f in Directory.GetFiles(Path.Combine(dir, "Logs"), "eqlog_*_" + server + ".txt")) { var m = rx.Match(Path.GetFileName(f)); if (!m.Success) continue; string tag = m.Groups[1].Value + "_" + server; if (Tags(who).Contains(tag, StringComparer.OrdinalIgnoreCase) || Directory.GetFiles(dir, tag + "_LO*.ini").Length > 0) continue; string key = who + "|" + f; long from; lock (gate) looked.TryGetValue(key, out from);
        using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { long len = fs.Length; if (len == from) continue; if (from > len) from = 0; from = Math.Max(0, Math.Max(from - 200, len - 40000000)); fs.Seek(from, SeekOrigin.Begin); bool hit = false; var b = new byte[4 << 20]; string rest = ""; int n; while (!hit && (n = fs.Read(b, 0, b.Length)) > 0) { string t = rest + Encoding.GetEncoding(28591).GetString(b, 0, n); hit = line.IsMatch(t); rest = t.Length > 200 ? t.Substring(t.LastIndexOf('\n') + 1) : t; if (rest.Length > 4000) rest = ""; } lock (gate) looked[key] = len; if (!hit) continue; }
        lock (gate) { List<string> a; if (!known.TryGetValue(who, out a)) known[who] = a = new List<string>(); a.Add(tag); } got.Add(tag); } } catch (IOException) { } catch (UnauthorizedAccessException) { } return got; }
  static readonly Dictionary<string,long> size = new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase); static readonly Dictionary<string,string> now = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  /// The name being played: the one whose log grew last. Until one grows, the one written to last.
  public static string Playing(string dir, string who) { var l = Tags(who); if (l.Count == 1) return who; lock (gate) { string cur; now.TryGetValue(who, out cur); DateTime best = DateTime.MinValue, grew = DateTime.MinValue; string newest = who; foreach (var t in l) { var f = new FileInfo(LogOf(dir, t)); if (!f.Exists) continue; long was; bool had = size.TryGetValue(who + "|" + t, out was); long len = Len(f); size[who + "|" + t] = len; if (had && len > was && f.LastWriteTimeUtc >= grew) { cur = t; grew = f.LastWriteTimeUtc; } if (f.LastWriteTimeUtc > best) { best = f.LastWriteTimeUtc; newest = t; } } if (cur == null || !l.Contains(cur, StringComparer.OrdinalIgnoreCase)) cur = newest; now[who] = cur; return cur; } }
  /// Opening the file gives its real size. Windows can show an old one while the game has it open.
  static long Len(FileInfo f) { try { using (var fs = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return fs.Length; } catch { return f.Length; } }
  /// The newest of the files the game makes under each name, like the inventory list. Null when there are none.
  public static FileInfo Newest(string dir, string who, string ending) { return Tags(who).Select(t => new FileInfo(Path.Combine(dir, t + ending))).Where(f => f.Exists).OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault(); }
}
partial class Main {
  /// Where reading stopped in each name's log.
  Dictionary<string,long> logAt = new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase); bool aliasing;
  bool LogGrew { get { return Alias.Tags(Who).Any(t => { var f = new FileInfo(Alias.LogOf(dir, t)); long p; logAt.TryGetValue(t, out p); return f.Exists && f.Length > p; }); } }
  /// Looks for an alias on its own thread. "then" gets true when one was found.
  void FindAlias(Action<bool> then) { if (aliasing) return; aliasing = true; string who = Who, d = dir; new Thread(() => { var got = Alias.Find(d, who); Ui(() => { aliasing = false; if (Who != who) return; if (got.Count > 0) { st["alias." + who] = Alias.Save(who); st.Save(); syncStamp = ""; stackAt.Clear(); MeterFeed(); Say("Linked " + string.Join(" and ", got.Select(Alias.Name).ToArray()) + " to " + Alias.Name(who) + ". It's the same character, so this program follows whichever name you play.", Th.Ok); Refresh2(); } then(got.Count > 0); }); }) { IsBackground = true }.Start(); }
}
}
