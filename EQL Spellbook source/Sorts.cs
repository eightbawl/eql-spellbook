using System; using System.Collections.Generic; using System.IO; using System.Linq;
namespace EqlSets {
/// The game's own Category and Subcategory for each spell, the same two columns as its Actions window, with the player's own rules on top.
/// These are only labels. Nothing here changes which spells get suggested.
public static class Sorts {
  /// Category names by number, from the game's dbstr_us.txt.
  static readonly Dictionary<int,string> Name = new Dictionary<int,string>();
  public static void Load(string file) { lock (Name) { if (Name.Count > 0) return; try { foreach (var l in File.ReadLines(file, Data.L1)) { int a = l.IndexOf('^'); if (a < 1 || a + 2 >= l.Length || l[a + 1] != '5' || l[a + 2] != '^') continue; var q = l.Split('^'); int n; if (q.Length > 2 && int.TryParse(q[0], out n) && q[2] != "") Name[n] = q[2]; } } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
  /// Makes an enemy attack slower.
  public static bool Slows(Spell s) { return !s.Good && s.E.Any(e => e.Spa == 11 && e.Base < 100 && e.Base > 0); }
  /// Holds an enemy in place.
  public static bool Roots(Spell s) { return !s.Good && s.Has(99); }
  /// Makes someone run faster, pets too. Wolf forms count. A fear spell that makes an enemy run faster doesn't.
  public static bool Speeds(Spell s) { return s.Good && s.E.Any(e => e.Spa == 3 && e.Base > 0); }
  // ---- picks for Spells by Gem ----
  static readonly System.Text.RegularExpressions.Regex KindRx = new System.Text.RegularExpressions.Regex(@"^g(\d{1,4})\.(\d{1,4})$");
  public static bool IsKind(string k) { return k != null && KindRx.IsMatch(k); }
  static int[] Ids(string k) { var m = KindRx.Match(k); return new[]{int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)}; }
  static int IdOf(string name) { lock (Name) foreach (var x in Name) if (x.Value == name) return x.Key; return 0; }
  /// The pick for a category and subcategory by name. "Any" is every subcategory. Null when the game has no such name.
  public static string KindOf(string cat, string sub) { int a = IdOf(cat), b = sub == "Any" ? 0 : IdOf(sub); return a == 0 || b == 0 && sub != "Any" ? null : "g" + a + "." + b; }
  public static string[] Names(string k) { var i = Ids(k); return new[]{Named(i[0]) ?? "Category " + i[0], i[1] == 0 ? "Any" : Named(i[1]) ?? "Subcategory " + i[1]}; }
  public static bool InKind(Spell s, string k) { var n = Names(k); return Cat(s) == n[0] && (n[1] == "Any" || Sub(s) == n[1]); }
  /// A short label for under a gem.
  public static string Short(string k) { var n = Names(k); return n[1] == "Any" || n[1] == "Misc" ? n[0] : n[0] == "Direct Damage" || n[0] == "Damage Over Time" || n[0] == "Regen" || n[0] == "Taps" ? n[1] + (n[0] == "Direct Damage" ? " damage" : n[0] == "Damage Over Time" ? " over time" : n[0] == "Regen" ? " regen" : "") : n[1]; }
  /// Who a spell lands on, in plain words.
  public static string Hits(Spell s) { switch (s.Target) { case 1: case 5: case 13: case 51: case 56: return "one target"; case 16: return "one plant"; case 6: return "just you"; case 3: case 41: return "your group"; case 14: return "your pet"; case 8: return "an area"; case 4: case 40: return "an area around you"; case 9: return "one animal"; case 10: return "one undead"; case 11: return "one summoned creature"; case 24: return "undead around you"; case 25: return "summoned creatures around you"; } return ""; }
  static string Named(int n) { string t; return Name.TryGetValue(n, out t) ? t : null; }
  public static string Cat(Spell s) { return Slows(s) || Roots(s) ? "Utility Detrimental" : Speeds(s) ? "Utility Beneficial" : Named(s.Group) ?? (s.Good ? "Utility Beneficial" : "Utility Detrimental"); }
  public static string Sub(Spell s) { return Slows(s) ? "Slow" : Roots(s) ? "Root" : Speeds(s) ? "Movement" : Named(s.Kind) ?? "Misc"; }
  /// One short name for places with room for only one, like the words under a gem.
  public static string Of(Spell s) { string c = Cat(s), k = Sub(s); return k != "Misc" && (c.StartsWith("Utility ") || c == "Statistic Buffs") ? k : c; }
}
/// Which spells are the same thing at different strengths, so only one can be on at a time. The game lists some of them in its stacking file and numbers most of the rest.
public static class Lines {
  static readonly Dictionary<int,int[]> stack = new Dictionary<int,int[]>(); static readonly Dictionary<string,List<Spell>> all = new Dictionary<string,List<Spell>>(StringComparer.OrdinalIgnoreCase);
  static readonly int[] Loose = {10, 35, 36, 116, 148, 149, 254};
  /// The game's own list, from Resources\SpellStackingGroups.txt. Without it the line numbers still work.
  public static void Load(string file) { lock (stack) { if (stack.Count > 0) return; try { foreach (var l in File.ReadLines(file)) { var q = l.Split('^'); int id, g, n; if (q.Length < 3 || !int.TryParse(q[0], out id) || !int.TryParse(q[1], out g) || !int.TryParse(q[2], out n) || g <= 0) continue; stack[id] = new[]{g, n}; } } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
  public static void Mark(Spell s) { int[] g; if (stack.TryGetValue(s.Id, out g)) s.Stk = g[0]; }
  static bool Hurts(Spell s) { return s.E.Any(e => e.Spa == 0 && e.Base < 0); }
  static bool Song(Spell s) { return s.Lv[7] < 255 && s.Mana == 0 && !s.Disc; }
  static bool Kin(Spell a, Spell b) { return Enumerable.Range(0, 16).Any(c => a.Lv[c] < 255 && b.Lv[c] < 255); }
  static HashSet<int> Does(Spell s) { return new HashSet<int>(s.E.Where(e => !Loose.Contains(e.Spa) && (e.Base != 0 || e.Spa == 99)).Select(e => e.Spa)); }
  static string Shape(Spell s) { return string.Join(" ", s.E.Where(e => !Loose.Contains(e.Spa) && e.Spa != 79 && e.Base != 0).OrderBy(e => e.Slot).Select(e => e.Slot + ":" + e.Spa).ToArray()); }
  /// True when both are in one line. It only means something for spells that last. Songs have their own rules.
  public static bool Same(Spell a, Spell b) { if (a == b || a.Good != b.Good || a.DurF == 0 || b.DurF == 0 || (a.DurF == 50) != (b.DurF == 50) || a.Disc != b.Disc || Song(a) || Song(b)) return false; if (a.Stk > 0 && b.Stk > 0) return a.Stk == b.Stk; // the game says so itself
    if (!a.Good && Hurts(a) != Hurts(b)) return false; var x = Does(a); if (!x.Overlaps(Does(b))) return false;
    // small numbers are shared by spells that have nothing to do with each other, so those have to look alike too
    if (a.Line > 0 && a.Line == b.Line) return a.Line >= 1000 || a.Kind == b.Kind && a.Group == b.Group && (a.Good || Shape(a) == Shape(b) && Kin(a, b));
    return !a.Good && Hurts(a) && a.Stk + b.Stk == 0 && Kin(a, b) && a.Kind == b.Kind && a.Group == b.Group && Shape(a) == Shape(b); }
  /// The whole line a spell is in, weakest first. Just the spell itself when it has no line.
  public static List<Spell> Of(Spell s) { lock (all) { List<Spell> l; if (all.TryGetValue(s.Name, out l)) return l; l = new List<Spell>{s}; var from = Builder.Every; if (from != null) { if (near == null) Sort(from.Values); for (int i = 0; i < l.Count && l.Count < 20; i++) foreach (var k in Keys(l[i])) { List<Spell> some; if (near.TryGetValue(k, out some)) foreach (var o in some) if (!l.Contains(o) && Same(l[i], o)) l.Add(o); } } l = l.OrderBy(x => x.MinAny).ThenBy(x => x.Name).ToList(); if (from != null) all[s.Name] = l; return l; } }
  public static void Forget() { lock (all) { all.Clear(); near = null; } }
  /// Spells sorted by what could put them in one line, so finding a line doesn't mean checking every spell against every other.
  static Dictionary<string,List<Spell>> near;
  static IEnumerable<string> Keys(Spell s) { if (s.Stk > 0) yield return "s" + s.Stk; if (s.Line > 0) yield return "l" + s.Line; if (!s.Good && Hurts(s)) yield return "k" + s.Group + "." + s.Kind; }
  static void Sort(IEnumerable<Spell> from) { near = new Dictionary<string,List<Spell>>(); foreach (var s in from) if (s.MinAny <= 60 && s.DurF != 0) foreach (var k in Keys(s)) { List<Spell> l; if (!near.TryGetValue(k, out l)) near[k] = l = new List<Spell>(); l.Add(s); } }
}
}
