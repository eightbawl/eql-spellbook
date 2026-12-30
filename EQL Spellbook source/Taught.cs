using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Remembers which spells the player used in place of the program's picks. It only counts once the set is saved, or when it was changed in the game.
partial class Main {
  readonly Dictionary<string,List<string>> pend = new Dictionary<string,List<string>>(); string lessWho = null; List<string> less = new List<string>();
  string LessKey { get { return "taught." + Who; } }
  List<string> Lessons() { if (lessWho != Who) { lessWho = Who; less = st[LessKey].Split(new[]{'|'}, StringSplitOptions.RemoveEmptyEntries).Where(x => Builder.Lesson(x) != null).ToList(); } return less; }
  void KeepLessons() { st[LessKey] = string.Join("|", less.ToArray()); st.Save(); }
  static string Lose(string x) { return Builder.Lesson(x)[2]; } static string Win(string x) { return Builder.Lesson(x)[1]; }
  /// The player put a spell where another one was. It waits here until the set is saved.
  void Noticed(SetPanel p, Pick was, Spell now, bool moved) { if (p == null || p.L == null || B == null || was == null || now == null || was.S == now || moved || p != pB && p != pU || !B.Alike(was.S, now)) return; string k = Who + "." + Lo, set = p.L.Name + ":", lose = was.S.Name; List<string> l; if (!pend.TryGetValue(k, out l)) pend[k] = l = new List<string>();
    var chain = l.FirstOrDefault(x => x.StartsWith(set) && Win(x) == lose); if (chain != null) { l.Remove(chain); lose = Lose(chain); } if (lose == now.Name) return; l.RemoveAll(x => x.StartsWith(set) && Lose(x) == lose); l.Add(set + now.Name + ">" + lose); }
  /// The set was saved, so what's still true counts. Returns a sentence about it.
  string Learn() { List<string> l; string k = Who + "." + Lo; if (!pend.TryGetValue(k, out l)) return ""; pend.Remove(k); var got = new List<string>(); foreach (var x in l) { var p = x.StartsWith("BATTLE") ? pB : pU; var on = new HashSet<string>(p.L == null ? new string[0] : p.L.G.Where(q => q != null).Select(q => q.S.Name)); if (!on.Contains(Win(x)) || on.Contains(Lose(x))) continue; if (Add(x)) got.Add(Win(x) + " over " + Lose(x)); }
    if (got.Count == 0) return ""; KeepLessons(); return "From now on it picks " + (got.Count > 2 ? got[0] + ", and " + (got.Count - 1) + " more you chose" : string.Join(" and ", got.ToArray())) + ". "; }
  bool Add(string x) { var l = Lessons(); if (l.Count > 0 && l[l.Count - 1] == x) return false; var q = Builder.Lesson(x); bool had = l.Remove(x); l.Remove(q[0] + ":" + q[2] + ">" + q[1]); l.Add(x); if (l.Count > 200) l.RemoveAt(0); return !had; }
  /// Sets the program saved and the player changed in the game since. Each change is only looked at once.
  void LearnInGame() { if (mine == null || all == null || Who == "") return; int n = 0; bool any = false; try { var ids = Ids(); foreach (var f in LoFiles()) { var q = st["trio." + Who + "." + f.Key].Split('|'); if (q.Length != 6) continue; var c = q.Skip(1).Take(3).Select(x => Array.IndexOf(Data.ClassName, x)).Where(x => x >= 0).ToArray(); int lv; if (c.Length == 0 || !int.TryParse(q[4], out lv)) continue;
        Dictionary<string,string> z; Dictionary<string,string[]> have = null; Rules r = null; Builder b = null;
        foreach (var key in new[]{"BATTLE", "BUFF"}) { string was = st[Rec(f.Key, key)]; if (was == "") continue; if (have == null) { have = Loadout.Read(Data.L1.GetString(File.ReadAllBytes(f.Value)), out z); r = Eff(f.Key); } var at = r.Find(key, have.Keys); if (at == null) continue; string now = string.Join(",", have[at]), seen = "seenset." + Who + "." + f.Key + "." + key; if (now == was || st[seen] == now) continue; st[seen] = now; any = true;
          var a = was.Split(','); var d = have[at]; if (a.Length != d.Length) continue; var ch = Enumerable.Range(0, a.Length).Where(i => a[i] != d[i]).ToList(); if (ch.Count > 4) continue; // that many at once is a new set, not a tweak
          if (b == null) { b = new Builder { R = rules, Book = mine, Rank = rank, Cls = c, Level = lv, Pets = true }; b.Prepare(); }
          foreach (int i in ch) { int o, w; Spell so, sw; if (!int.TryParse(a[i], out o) || !int.TryParse(d[i], out w) || !ids.TryGetValue(o, out so) || !ids.TryGetValue(w, out sw) || d.Contains(a[i]) || a.Contains(d[i]) || !b.Usable.Contains(so) || !b.Usable.Contains(sw) || !b.Alike(so, sw)) continue; if (Add(key + ":" + sw.Name + ">" + so.Name)) n++; } } } if (n > 0) KeepLessons(); else if (any) st.Save(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  void Forget(HashSet<string> gone) { if (gone.Count == 0) return; Lessons().RemoveAll(gone.Contains); KeepLessons(); }
}
/// The What It Learned page in Settings.
partial class SetupDialog {
  public static List<string> Lessons = new List<string>(); public readonly HashSet<string> Forgot = new HashSet<string>(); class Taught1 { public string Key; public override string ToString() { var q = Builder.Lesson(Key); return (q[0] == "BUFF" ? "Buff" : "Battle") + ":   " + q[1] + "  instead of  " + q[2]; } }
  Control TaughtPage() { var p = Pg(); Note(p, "When you put a different spell where the program had one and save it, the program remembers and uses yours on every loadout that has both. It also notices changes you make to your saved sets in the game."); Note(p, "When you get a stronger spell in the same line as the one you like, it moves up to that one. If you change your mind, your newest pick wins.");
    var l = new ListBox { Width = Th.Z(640), Height = Th.Z(330), BackColor = Th.Card, ForeColor = Th.Ink, BorderStyle = BorderStyle.FixedSingle, IntegralHeight = false, Font = new Font("Segoe UI", 10f), Margin = new Padding(Th.Z(6), 0, 0, Th.Z(6)), AccessibleName = "What it learned" }; foreach (var x in Enumerable.Reverse(Lessons)) l.Items.Add(new Taught1 { Key = x }); if (Lessons.Count == 0) l.Items.Add("Nothing yet. Change a spell in a set, then save it."); p.Controls.Add(l);
    var b = Th.Btn("Forget This One", false); Th.Tip(b, "Takes the selected line off the list, so the program goes back to its own pick."); b.Click += (s, e) => { var x = l.SelectedItem as Taught1; if (x == null) return; int i = l.SelectedIndex; Forgot.Add(x.Key); l.Items.RemoveAt(i); if (l.Items.Count > 0) l.SelectedIndex = Math.Min(i, l.Items.Count - 1); }; p.Controls.Add(b); return p; }
}
}
