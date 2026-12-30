using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Windows.Forms;
namespace EqlSets {
/// Keeps the list of buffs that replace each other up to date from the log.
partial class Main {
  Stacks stacks; string stackWho = ""; bool studying; readonly Dictionary<string,long> stackAt = new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
  static HashSet<string> Split(string s) { return new HashSet<string>(s.Split(';').Where(x => x != ""), StringComparer.OrdinalIgnoreCase); }
  /// Reads what's new in the log on its own thread. The first time it reads the whole thing.
  void Study() { if (studying || mine == null || index == null || all == null || dir == "") return; string who = Who, d0 = dir; var s = stackWho == who ? stacks : null; bool fresh = s == null; if (fresh) stackAt.Clear(); var at = new Dictionary<string,long>(); foreach (var t in Alias.Tags(who)) { long p; if (!stackAt.TryGetValue(t, out p)) long.TryParse(st["stackpos." + t], out p); var f = new FileInfo(Alias.LogOf(dir, t)); if (f.Exists && (fresh || f.Length != p)) at[t] = p; } if (at.Count == 0) return;
    string text = st["stacks." + who]; var gone = Split(st["stacksno." + who]); var ix = index; var al = all; string str = Path.Combine(dir, "spells_us_str.txt"); studying = true;
    new Thread(() => { try { var had = new HashSet<string>(fresh ? new string[0] : s.Known.Select(b => b.Key), StringComparer.OrdinalIgnoreCase); if (fresh) { s = new Stacks(ix, al, str) { Text = text, Gone = gone }; had.UnionWith(s.Known.Select(b => b.Key)); } bool first = at.Values.Any(p => p == 0); foreach (var g in at.Keys.ToList()) { s.Pos = at[g]; s.Read(Alias.LogOf(d0, g)); at[g] = s.Pos; } var now = s.Known; var news = now.Where(b => !had.Contains(b.Key)).ToList(); string t = s.Text;
        Ui(() => { studying = false; if (Who != who) return; s.Gone.UnionWith(Split(st["stacksno." + who])); stacks = s; stackWho = who; foreach (var x in at) { stackAt[x.Key] = x.Value; st["stackpos." + x.Key] = x.Value.ToString(); } if (st["stacks." + who] != t) { st["stacks." + who] = t; st.Save(); } if (fresh || news.Count > 0) { Taught(); foreach (var p in Four) if (p.L != null) p.Show(p.L, B); if (!first && news.Count > 0 && !busy) Say("Learned from your log: " + news[0].Win + " replaces " + news[0].Lose + (news.Count > 1 ? ", and " + (news.Count - 1) + " more" : "") + ". It's in Settings, under Spell Stacking.", Th.Ok); } });
      } catch { Ui(() => studying = false); } }) { IsBackground = true }.Start(); }
  void Taught() { SetupDialog.Known = stacks == null || stackWho != Who ? new List<Stacks.Beat>() : stacks.Known; Rules.Learned = SetupDialog.Known.Select(b => b.ToString()).ToList(); }
  /// The player took these off the list, so they stay off.
  void Unlearn(HashSet<string> d) { if (d.Count == 0) return; var g = Split(st["stacksno." + Who]); g.UnionWith(d); st["stacksno." + Who] = string.Join(";", g.ToArray()); st.Save(); if (stacks == null || stackWho != Who) return; stacks.Gone.UnionWith(g); Taught(); }
  /// What was learned before, for a rules window that opens before the log has been read.
  void Knows() { if (stacks != null && stackWho == Who || index == null) return; SetupDialog.Known = new Stacks(index, all, "") { Text = st["stacks." + Who], Gone = Split(st["stacksno." + Who]) }.Known; }
}
}
