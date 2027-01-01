using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions;
namespace EqlSets {
/// What a spell says in the log, and how long it lasts before ranks and gear.
public class TrigInfo {
  public string Name, Kind = "", Nick, Sort; public bool Good, Heal, Many; public int Level; public double Cast, Base; public readonly HashSet<string> Mine = new HashSet<string>(), Other = new HashSet<string>(), Fade = new HashSet<string>();
  /// The triggers that make sense for this spell. L: lands, R: resisted, S: fading soon, F: fades from me, G: fades from someone in my group, W: wears off a monster.
  public string Fits() { if (Kind == "perm") return ""; if (!Good) return Base <= 0 ? "R" : Kind == "charm" ? "LRW" : Kind == "mez" || Base < 60 ? "LRW" : "LRSW"; if (Base <= 0 || Kind == "pet") return ""; return Kind == "self" ? "SF" : "SFG"; }
}
/// Every spell's messages, read once from the game's own files.
public class TrigBook {
  public readonly Dictionary<string,TrigInfo> By = new Dictionary<string,TrigInfo>(StringComparer.OrdinalIgnoreCase); public readonly Dictionary<string,List<TrigInfo>> OnMe = new Dictionary<string,List<TrigInfo>>(), Fades = new Dictionary<string,List<TrigInfo>>();
  static string KindOf(Spell s) { if (s.DurF == 50 || Builder.IsSong(s)) return "perm"; if (s.Has(33, 71, 74, 103, 106)) return "pet"; if (!s.Good) return s.Has(22) ? "charm" : s.Has(31) ? "mez" : s.E.Any(e => e.Spa == 11 && e.Base < 100) ? "slow" : s.Has(99) ? "root" : s.E.Any(e => e.Spa == 3 && e.Base < 0) ? "snare" : ""; if (s.Target == 14 || s.Target == 38) return "pet"; if (s.Has(57)) return "levitate"; if (s.Has(12, 28, 29) && s.E.Count(e => e.Spa != 10) < 3) return "invis"; if (s.Has(58)) return "illusion"; return s.Target == 6 ? "self" : ""; }
  public TrigBook(IEnumerable<Spell> all, string strings, int level) { var ids = new Dictionary<int,TrigInfo>(); var b = new Builder { Level = level };
    foreach (var s in all) { if (s.Disc || s.MinAny > 60) continue; TrigInfo i; if (!By.TryGetValue(s.Name, out i)) { By[s.Name] = i = new TrigInfo { Name = s.Name, Level = s.MinAny, Good = s.Good, Kind = KindOf(s), Heal = s.E.Any(e => e.Spa == 0 || e.Spa == 100), Many = s.Target == 41 || s.Target == 3 || s.Target == 4 || s.Target == 8 || s.Target == 5 && false, Nick = Nick(s.Name), Sort = Sorts.Cat(s) + "|" + Sorts.Sub(s) }; } i.Cast = Math.Max(i.Cast, s.Cast / 1000.0); i.Base = Math.Max(i.Base, b.Ticks(s) * 6); ids[s.Id] = i; }
    try { using (var sr = new StreamReader(new FileStream(strings, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.GetEncoding(28591))) { string l; while ((l = sr.ReadLine()) != null) { var f = l.Split('^'); int id; TrigInfo i; if (f.Length < 6 || !int.TryParse(f[0], out id) || !ids.TryGetValue(id, out i)) continue; string a = f[3].Trim(), o = f[4].TrimEnd(), z = f[5].Trim(); if (a != "") { i.Mine.Add(a); Put(OnMe, a, i); } if (o.Trim() != "") i.Other.Add(o); if (z != "") { i.Fade.Add(z); Put(Fades, z, i); } } } } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  static void Put(Dictionary<string,List<TrigInfo>> d, string k, TrigInfo i) { List<TrigInfo> l; if (!d.TryGetValue(k, out l)) d[k] = l = new List<TrigInfo>(); if (!l.Contains(i)) l.Add(i); }
  static readonly HashSet<string> Plain = new HashSet<string>("Spirit,Talisman,Form,Skin,Shield,Armor,Symbol,Protection,Boon,Girdle,Call,Aura,Strength,Circle,Feet,Song,Cloak,Mark,Blessing,Touch,Word,Wrath,Force,Color,Curse".Split(','), StringComparer.OrdinalIgnoreCase);
  /// A short name to say out loud: Puma for Spirit of the Puma, Turgur's for Turgur's Insects.
  public static string Nick(string n) { if (n.StartsWith("Illusion: ")) return n.Substring(10); foreach (var p in new[]{"Spirit of the ", "Spirit of ", "Talisman of the ", "Talisman of "}) if (n.StartsWith(p) && n.Length - p.Length < 16) return n.Substring(p.Length); int k = n.IndexOf("'s ", StringComparison.Ordinal); if (k > 0 && n.IndexOf(' ') > k) return n.Substring(0, k + 2); k = n.IndexOf(" of ", StringComparison.Ordinal); if (k > 0 && !Plain.Contains(n.Substring(0, k)) && n.IndexOf(' ') == k) return n.Substring(0, k); k = n.IndexOf(" Like ", StringComparison.OrdinalIgnoreCase); if (k > 0 && !Plain.Contains(n.Substring(0, k))) return n.Substring(0, k); return n; }
}
/// One spell the player wants to hear about on one loadout.
public class TrigWant { public string Name, On = ""; public char Size; public int Gem; }
/// Something to say.
public class TrigSay { public DateTime T; public char What; public TrigInfo S; public string Who = "", Word; public TrigWant W; public bool Game; public DateTime Due; }
/// Follows one character's log, and works out what landed, what was resisted, and what faded. It never looks at anything but the log.
public class TrigEar {
  class Cast1 { public DateTime T, Hit; public TrigInfo S; public int Rank; }
  class Buff { public DateTime T; public bool Mine, Told, Judged; public double Len; public int Rank, Lo; public double Left; }
  public TrigBook Book; public string Me = "", Home = ""; public int Lo; public Action<TrigSay> Out = s => { }; public bool Learn = true;
  /// What to listen for, by loadout and then by spell. Swapped whole when the player changes something.
  public Dictionary<int,Dictionary<string,TrigWant>> Want = new Dictionary<int,Dictionary<string,TrigWant>>(); public Func<string,int> RankOf = n => -1; /* the rank the program has for a spell, or -1 */ public Func<string,bool> Knows = n => false; /* it's in the player's spellbook */ readonly Dictionary<string,int> ranks = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase); /* ranks seen in casts */ public Action<TrigInfo,string,char> Seen = (a, b, c) => { }; // for checking how well it does
  public Func<string,bool> Friend = n => true;
  readonly List<Cast1> casts = new List<Cast1>(); readonly Dictionary<string,Buff> on = new Dictionary<string,Buff>(StringComparer.OrdinalIgnoreCase), foes = new Dictionary<string,Buff>(StringComparer.OrdinalIgnoreCase); readonly List<TrigSay> hold = new List<TrigSay>(); readonly Dictionary<string,DateTime> dead = new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase), warned = new Dictionary<string,DateTime>();
  readonly List<KeyValuePair<DateTime,TrigInfo>> lately = new List<KeyValuePair<DateTime,TrigInfo>>(); readonly List<KeyValuePair<DateTime,string>> others = new List<KeyValuePair<DateTime,string>>(); DateTime quick = DateTime.MinValue, load = DateTime.MinValue, now = DateTime.MinValue, blank = DateTime.MinValue;
  static readonly Regex Rx = new Regex(@" ([IVX]+)$"); static readonly string[] Roman = {"", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"};
  static string Split(string n, out int rank) { rank = -1; var m = Rx.Match(n); if (!m.Success) return n; int r = Array.IndexOf(Roman, m.Groups[1].Value); if (r < 1) return n; rank = r; return n.Substring(0, m.Index); }
  readonly Twins twin = new Twins();
  /// A spell of the player's own. A name like Burnout IV can be two things, so the one they really have wins, then the one in their gems, then the one they asked about.
  TrigInfo MyInfo(string n, out int rank) { TrigInfo a, b; int r; string bare = Split(n, out r); if (r > 0 && Book.By.TryGetValue(n, out a) && Book.By.TryGetValue(bare, out b)) { int w = twin.Pick(n, a.Level, bare); if (w == 0) { Dictionary<string,TrigWant> d; w = Want.TryGetValue(Lo, out d) && d.ContainsKey(bare) && !d.ContainsKey(n) ? 2 : 1; } rank = w == 2 ? r : 0; return w == 2 ? b : a; } return Info(n, out rank); }
  TrigInfo Info(string n, out int rank) { TrigInfo i; if (Book.By.TryGetValue(n, out i)) { rank = 0; return i; } string b = Split(n, out rank); return Book.By.TryGetValue(b, out i) ? i : null; }
  TrigWant W(string name, char what) { Dictionary<string,TrigWant> d; TrigWant w; return Want.TryGetValue(Lo, out d) && d.TryGetValue(name, out w) && w.On.IndexOf(what) >= 0 ? w : null; }
  void Say(TrigInfo s, char what, string who, double wait, bool game = false, string word = null) { var w = W(s.Name, what); if (w == null) return; hold.Add(new TrigSay { T = now, What = what, S = s, Who = who, W = w, Game = game, Word = word, Due = now.AddSeconds(wait) }); }
  // ---- how long buffs last ----
  readonly Dictionary<string,List<double>> past = new Dictionary<string,List<double>>(StringComparer.OrdinalIgnoreCase); readonly Dictionary<int,List<double>> gear = new Dictionary<int,List<double>>(); readonly Dictionary<string,string> marks = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); // how its last few guesses went: 1 right, 0 wrong
  /// The longest length that at least three of these agree on. Shorter ones were clicked off or stripped.
  static double Agree(List<double> l, double part, double least) { double best = 0; foreach (var x in l) { double lim = Math.Max(least, x * part); var g = l.Where(y => Math.Abs(y - x) <= lim).OrderBy(y => y).ToList(); if (g.Count >= 3) best = Math.Max(best, g[g.Count / 2]); } return best; }
  static string Key(string n, int rank, int lo, bool me) { return n + "|" + rank + "|" + lo + (me ? "" : "|o"); }
  double Extra(int lo) { List<double> l; double e = gear.TryGetValue(lo, out l) ? Agree(l, .006, .001) : 0; if (e > 0) return e; foreach (var x in gear.Values) e = Math.Max(e, Agree(x, .006, .001)); return e; }
  /// About how many seconds this lasts, or 0 when there's no telling yet.
  public double Guess(TrigInfo s, int rank, int lo, bool me) { List<double> l; if (past.TryGetValue(Key(s.Name, rank, lo, me), out l)) { double p = Agree(l, .015, 7); if (p > 0) return p; } if (!s.Good || s.Heal || s.Kind != "" && s.Kind != "self") return 0; double e = Extra(lo); return e <= 0 ? 0 : s.Base * (1 + .1 * rank) * e + 3; }
  void Mark(string n, bool me, bool right) { string k = n + (me ? "" : "|o"), was; marks.TryGetValue(k, out was); was = (was ?? "") + (right ? "1" : "0"); marks[k] = was.Length > 5 ? was.Substring(was.Length - 5) : was; }
  /// Short ones talk from the start. Ones over ten minutes have to be right once first, without a word. A wrong guess makes either go quiet until it's mostly right again.
  bool Sure(string n, bool me, double len) { string m; if (!marks.TryGetValue(n + (me ? "" : "|o"), out m)) return len <= 600; if (len > 600) return m[m.Length - 1] == '1' && m.Count(c => c == '1') >= m.Length * .6; int good = m.Count(c => c == '1'); return (good + 1.0) / (m.Length + 1) >= .66; }
  void Lasted(TrigInfo s, Buff b, double d, bool me) { string k = Key(s.Name, b.Rank, b.Lo, me); if (b.Told && !b.Judged) { b.Judged = true; Mark(s.Name, me, d >= b.Len - 31 && d <= b.Len + 16); } if (!Learn || d < 12) return; List<double> l; if (!past.TryGetValue(k, out l)) past[k] = l = new List<double>(); l.Add(d); if (l.Count > 14) l.RemoveAt(0);
    if (s.Good && !s.Heal && s.Base >= 60 && (s.Kind == "" || s.Kind == "self")) { if (!gear.TryGetValue(b.Lo, out l)) gear[b.Lo] = l = new List<double>(); l.Add(Math.Max(0, d - 3) / (s.Base * (1 + .1 * b.Rank))); if (l.Count > 40) l.RemoveAt(0); } }
  // ---- the log ----
  static bool Near(DateTime a, DateTime b, double s) { return Math.Abs((a - b).TotalSeconds) <= s; }
  int Rank1(string n) { int r; return ranks.TryGetValue(n, out r) ? r : Math.Max(0, RankOf(n)); } bool Own(TrigInfo s) { return ranks.ContainsKey(s.Name) || Knows(s.Name); }
  void Clear() { Seen(null, "", 'C'); on.Clear(); foes.Clear(); casts.Clear(); hold.Clear(); gave.Clear(); }
  void Mine1(TrigInfo s, bool mine, int rank) { Seen(s, "", 'A'); string g0; if (gave.TryGetValue(s.Sort, out g0) && g0 == s.Name) gave.Remove(s.Sort); on[s.Name] = new Buff { T = now, Mine = mine, Rank = rank, Lo = Lo }; foreach (var h in hold) if (h.What == 'F' && h.Word == null && Near(h.T, now, 2.5) && h.S != s && h.S.Sort == s.Sort) gave[s.Sort] = h.S.Name; hold.RemoveAll(h => h.What == 'F' && Near(h.T, now, 2.5) && (h.S == s || h.S.Sort == s.Sort)); lately.Add(new KeyValuePair<DateTime,TrigInfo>(now, s)); if (lately.Count > 60) lately.RemoveRange(0, 30); }
  static string Bare(string m) { foreach (var a in new[]{"a ", "an ", "the "}) if (m.StartsWith(a, StringComparison.OrdinalIgnoreCase)) return m.Substring(a.Length); return m; }
  /// One line of the log, without its time.
  public void Line(DateTime t, string x) { now = t; if (x.Length < 5) return; char c = x[0];
    if (x.StartsWith("Outputfile Complete: ", StringComparison.Ordinal)) { string f = x.Substring(21); int n; if (f.StartsWith(Home + "_LO", StringComparison.OrdinalIgnoreCase) && f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && int.TryParse(f.Substring(Home.Length + 3, f.Length - Home.Length - 7), out n)) { Lo = n; twin.Moved(f); } return; }
    if (c == 'L' && x.StartsWith("LOADING, PLEASE WAIT", StringComparison.Ordinal)) { if (load == DateTime.MinValue) load = t; return; }
    if (c == 'W' && x.StartsWith("Welcome to EverQuest", StringComparison.Ordinal)) { Clear(); twin.Moved(""); load = DateTime.MinValue; return; }
    if (c == 'Y' && x[1] == 'o' && x[2] == 'u') {
      if (x.StartsWith("You have entered ", StringComparison.Ordinal)) { if (load != DateTime.MinValue && (t - load).TotalSeconds < 300) foreach (var b in on.Values) b.T += t - load; load = DateTime.MinValue; foes.Clear(); casts.Clear(); return; }
      if (x.StartsWith("You have finished memorizing ", StringComparison.Ordinal)) { twin.In(x.Substring(29).TrimEnd('.')); return; } if (x.StartsWith("You forget ", StringComparison.Ordinal)) { twin.Out(x.Substring(11).TrimEnd('.')); return; } if (x.StartsWith("You have gained a level! Welcome to level ", StringComparison.Ordinal)) { int q; if (int.TryParse(x.Substring(42).TrimEnd('!'), out q)) twin.Level(q); return; }
      if (x.StartsWith("You begin casting ", StringComparison.Ordinal) || x.StartsWith("You begin singing ", StringComparison.Ordinal)) { int r; var s = MyInfo(x.Substring(18).TrimEnd('.'), out r); if (s != null) { ranks[s.Name] = Math.Max(0, r); casts.Add(new Cast1 { T = t, S = s, Rank = Math.Max(0, r) }); if (casts.Count > 4) casts.RemoveAt(0); } return; }
      if (x.StartsWith("You activate Quick Buff", StringComparison.Ordinal)) { quick = t; return; }
      if (x.StartsWith("You have been slain", StringComparison.Ordinal) || x.StartsWith("You died", StringComparison.Ordinal)) { Clear(); return; }
      if (x.StartsWith("You have slain ", StringComparison.Ordinal)) { Died(x.Substring(15).TrimEnd('!', '.')); return; }
      if (x == "You feel as if you are about to fall.") { Soon("levitate", "Levitate"); return; } if (x == "You feel yourself starting to appear.") { Soon("invis", "Invis"); return; } if (x == "You feel as if you are about to look like yourself again.") { Soon("illusion", "Illusion"); return; }
      if (x.StartsWith("Your ", StringComparison.Ordinal)) { int k = x.IndexOf(" spell has worn off of ", StringComparison.Ordinal); if (k > 5) { int r; var s = MyInfo(x.Substring(5, k - 5), out r); if (s != null) Wore(s, x.Substring(k + 23).TrimEnd('.')); return; }
        if (x.EndsWith("is interrupted.", StringComparison.Ordinal) || x.IndexOf(" did not take hold", StringComparison.Ordinal) > 0 || x.EndsWith("fizzles!", StringComparison.Ordinal)) { if (x.StartsWith("Your Quick Buff", StringComparison.Ordinal)) { quick = DateTime.MinValue; return; } for (int i = casts.Count - 1; i >= 0; i--) if (x.StartsWith("Your spell", StringComparison.Ordinal) || x.StartsWith("Your " + casts[i].S.Name, StringComparison.OrdinalIgnoreCase)) { casts.RemoveAt(i); break; } return; } } }
    { int k = x.IndexOf(" resisted your ", StringComparison.Ordinal); if (k > 0) { int r; var s = Info(x.Substring(k + 15).TrimEnd('!', '.'), out r); if (s != null) { casts.RemoveAll(q => q.S == s); Say(s, 'R', Bare(x.Substring(0, k)), 0); } return; }
      k = x.IndexOf(" has been slain by ", StringComparison.Ordinal); if (k > 0) { Died(x.Substring(0, k)); return; } if (x.EndsWith(" dies.", StringComparison.Ordinal) || x.EndsWith(" died.", StringComparison.Ordinal)) { Died(x.Substring(0, x.Length - 6)); return; }
      k = x.IndexOf(" begins casting ", StringComparison.Ordinal); if (k > 0) { others.Add(new KeyValuePair<DateTime,string>(t, x.Substring(k + 16).TrimEnd('.'))); if (others.Count > 80) others.RemoveRange(0, 40); return; } }
    List<TrigInfo> l; bool mine = false;
    for (int i = casts.Count - 1; i >= 0; i--) { var q = casts[i]; if ((t - q.T).TotalSeconds > q.S.Cast + 4) { casts.RemoveAt(i); continue; } }
    foreach (var q in casts.ToList()) { bool again = q.Hit != DateTime.MinValue; if (again && q.Hit != t) { casts.Remove(q); continue; } bool early = (t - q.T).TotalSeconds < Math.Min(1, q.S.Cast * .4); if (early && !q.S.Good) continue; // too soon to be this one, unless it's a buff: gear can make those land the same second
      if (q.S.Mine.Contains(x)) { mine = true; if (q.S.Good) Mine1(q.S, true, q.Rank); if (q.S.Many) q.Hit = t; else casts.Remove(q); return; }
      foreach (var o in q.S.Other) if (x.Length > o.Length && x.EndsWith(o, StringComparison.Ordinal)) { string who = x.Substring(0, x.Length - o.Length).TrimEnd(); if (!again && !q.S.Good) Say(q.S, 'L', Bare(who), 0); Seen(q.S, Bare(who), 'A'); foes[q.S.Name + "|" + who] = new Buff { T = t, Mine = true, Rank = q.Rank, Lo = Lo }; hold.RemoveAll(h => (h.What == 'W' || h.What == 'G') && h.S == q.S && h.Who.Equals(Bare(who), StringComparison.OrdinalIgnoreCase)); if (q.S.Many) q.Hit = t; else casts.Remove(q); return; } }
    if (!mine && Book.OnMe.TryGetValue(x, out l)) { var good = l.Where(s => s.Good).ToList(); if (good.Count > 0) { bool qb = Near(t, quick, 7) && t >= quick; TrigInfo s = null; if (qb && good.Any(Own)) good = good.Where(Own).ToList(); if (good.Count == 1) s = good[0]; else { if (!qb) s = good.FirstOrDefault(g => others.Any(o => { int r; return Near(o.Key, t, 12) && Info(o.Value, out r) == g; })); if (s == null) s = good.FirstOrDefault(g => on.ContainsKey(g.Name)) ?? good.FirstOrDefault(g => Listed(g.Name)); } if (s != null) Mine1(s, qb, qb ? Rank1(s.Name) : 0); else foreach (var g in good) on.Remove(g.Name); } return; }
    if (Book.Fades.TryGetValue(x, out l)) { TrigInfo s = null; Buff b = null; foreach (var g in l) { Buff q; if (on.TryGetValue(g.Name, out q) && (b == null || q.T > b.T)) { b = q; s = g; } } if (s == null) { var w = l.Where(g => g.Good && Listed(g.Name)).ToList(); if (w.Count == 1) s = w[0]; } if (s == null) return; if (b != null) { on.Remove(s.Name); if (b.Mine && load == DateTime.MinValue) Lasted(s, b, (t - b.T).TotalSeconds, true); }
      if (lately.Any(q => Near(q.Key, t, 2.5) && q.Value != s && q.Value.Sort == s.Sort && on.ContainsKey(q.Value.Name))) { if (W(s.Name, 'F') != null) gave[s.Sort] = s.Name; return; } /* a better one just took its place */
      string g1; if (W(s.Name, 'F') == null && s.Sort != "") { if (!gave.TryGetValue(s.Sort, out g1)) g1 = l.Where(g => g != s && g.Sort == s.Sort && on.ContainsKey(g.Name) && W(g.Name, 'F') != null).Select(g => g.Name).FirstOrDefault(); if (g1 != null) { gave.Remove(s.Sort); on.Remove(g1); Say(Book.By[g1], 'F', "", 1.6, false, KindWord(s.Sort)); return; } }
      Say(s, 'F', "", 1.6); } }
  /// "Haste" for a better haste than the one you follow. Null when the game's name for the kind wouldn't mean much out loud.
  static string KindWord(string sort) { var q = sort.Split('|'); return q[0] == "Regen" ? "Regen" : q[1] == "Haste" || q[0] == "Statistic Buffs" ? q[1] : null; }
  /// Buffs you follow that gave way to a better one, by kind. When the better one ends, you still want to know.
  readonly Dictionary<string,string> gave = new Dictionary<string,string>();
  bool Listed(string n) { Dictionary<string,TrigWant> d; return Want.TryGetValue(Lo, out d) && d.ContainsKey(n); }
  void Died(string who) { Seen(null, Bare(who), 'D'); dead[who] = now; if (dead.Count > 60) foreach (var k in dead.Where(d => (now - d.Value).TotalSeconds > 60).Select(d => d.Key).ToList()) dead.Remove(k); foreach (var k in foes.Keys.Where(k => k.EndsWith("|" + who, StringComparison.OrdinalIgnoreCase)).ToList()) foes.Remove(k); hold.RemoveAll(h => h.What == 'W' && h.Who.Equals(Bare(who), StringComparison.OrdinalIgnoreCase)); }
  void Wore(TrigInfo s, string who) { Buff b; string k = s.Name + "|" + who; if (!foes.TryGetValue(k, out b) && who.Length > 1) { k = s.Name + "|" + char.ToUpper(who[0]) + who.Substring(1); foes.TryGetValue(k, out b); } if (b != null) { foes.Remove(k); if (!Near(b.T, now, 2.5)) Lasted(s, b, (now - b.T).TotalSeconds, false); else { foes[k] = b; return; } /* cast again before the last one ended */ }
    DateTime d; if (dead.TryGetValue(who, out d) && Near(d, now, 4)) return; if (s.Good) { if (Friend(who)) Say(s, 'G', who, 1.6); } else Say(s, 'W', Bare(who), 1.1); }
  /// The game warns about these three by itself, whoever cast them.
  void Soon(string kind, string word) { DateTime w; if (warned.TryGetValue(kind, out w) && (now - w).TotalSeconds < 25) { warned[kind] = now; return; } warned[kind] = now; Dictionary<string,TrigWant> d; if (!Want.TryGetValue(Lo, out d)) return; TrigInfo best = null; foreach (var x in d.Values) { TrigInfo i; if (x.On.IndexOf('S') >= 0 && Book.By.TryGetValue(x.Name, out i) && i.Kind == kind && (best == null || on.ContainsKey(i.Name))) best = i; } if (best != null) Say(best, 'S', "", 0, true, word); }
  /// Called as time passes. Says what's due, and warns about buffs about to run out.
  public void Tick(DateTime t) { if (Lo >= 0 && load == DateTime.MinValue) { foreach (var x in on) Warn(x.Key, x.Value, "", t, true); foreach (var x in foes.ToList()) { int k = x.Key.IndexOf('|'); Warn(x.Key.Substring(0, k), x.Value, x.Key.Substring(k + 1), t, false); if ((t - x.Value.T).TotalMinutes > 240) foes.Remove(x.Key); } }
    if (hold.Count == 0) return; var due = hold.Where(h => h.Due <= t).ToList(); foreach (var h in due) { hold.Remove(h); Out(h); } }
  void Warn(string name, Buff b, string who, DateTime t, bool me) { if (!b.Mine || b.Judged) return; if (b.Told) { if ((t - b.T).TotalSeconds > b.Len + 20) { b.Judged = true; Mark(name, me, false); } return; }
    double age = (t - b.T).TotalSeconds; if (age < 28) return; TrigInfo s; if (!Book.By.TryGetValue(name, out s) || !me && s.Good || s.Kind == "levitate" || s.Kind == "invis" || s.Kind == "illusion") return; double g = Guess(s, b.Rank, b.Lo, me); if (g < 60 || g - age > 30) return; b.Told = true; b.Len = g; if (g - age < 12) { b.Judged = true; return; }
    if (me && on.Any(q => q.Value.T > b.T && Book.By[q.Key].Sort == s.Sort && q.Key != name)) { b.Judged = true; return; } /* another of the same kind went on after it, so this one may be gone already */ if (!Sure(name, me, g)) return; now = t; Say(s, 'S', Bare(who), 0); }
  /// Why "fading soon" isn't talking yet for this spell, or nothing when it is.
  public string Why(string name, int rank, int lo) { TrigInfo s; if (!Book.By.TryGetValue(name, out s) || s.Kind == "levitate" || s.Kind == "invis" || s.Kind == "illusion") return ""; double g = Guess(s, rank, lo, s.Good); return g <= 0 || !Sure(name, s.Good, g) ? "Still learning how long this one lasts" : g < 60 ? "This one is too short for a warning" : ""; }
  // ---- what it learned, kept between runs ----
  static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static string Nums(IEnumerable<double> l) { return string.Join(",", l.Select(x => x.ToString("0.####", Inv)).ToArray()); } static List<double> Nums(string s) { var r = new List<double>(); foreach (var q in s.Split(',')) { double v; if (double.TryParse(q, NumberStyles.Float, Inv, out v)) r.Add(v); } return r; }
  public List<string> Keep() { var l = new List<string>{"triggers 1"}; l.AddRange(past.Select(x => "P=" + x.Key + "=" + Nums(x.Value))); l.AddRange(gear.Select(x => "G=" + x.Key + "=" + Nums(x.Value))); l.AddRange(marks.Select(x => "M=" + x.Key + "=" + x.Value)); return l; }
  public void Load(IEnumerable<string> lines) { foreach (var x in lines) { var q = x.Split(new[]{'='}, 3); int n; if (q.Length < 3) continue; if (q[0] == "P") past[q[1]] = Nums(q[2]); else if (q[0] == "G" && int.TryParse(q[1], out n)) gear[n] = Nums(q[2]); else if (q[0] == "M") marks[q[1]] = q[2]; } }
}
/// Turns what happened into words. Short is just the spell and what it did.
public static class TrigWords {
  static readonly Dictionary<string,string> Verb = new Dictionary<string,string>{{"slow", "Slowed"}, {"mez", "Mezzed"}, {"root", "Rooted"}, {"snare", "Snared"}, {"charm", "Charmed"}};
  public static string Short(TrigSay e) { return Call(e, false); }
  static string Call(TrigSay e, bool full) { if (e.Word != null) return e.Word; if (full) return e.S.Name; return e.S.Kind == "mez" ? "Mez" : e.S.Kind == "charm" ? "Charm" : e.S.Nick; }
  public static string Of(TrigSay e, char size) { return Mine(e) ?? Usual(e, size); }
  /// What it says when the player hasn't typed anything.
  public static string Usual(TrigSay e, char size) { bool full = size == 'f', quick = size == 'q'; string n = Call(e, full), v; string who = e.Who, at = who == "" ? "" : ", " + who;
    switch (e.What) {
      case 'L': return full ? n + " landed on " + who : quick ? (Verb.TryGetValue(e.S.Kind, out v) ? v + " " + who : n + " on " + who) : n + " landed" + (e.S.Kind == "mez" ? at : "");
      case 'R': return full || quick ? who + " resisted " + (quick && e.S.Kind != "" ? e.S.Kind : n) : n + " resisted";
      case 'S': return e.Game ? n + (full ? " is about to run out" : quick ? " about to drop" : " fading") : full ? n + " is fading in thirty seconds" + (who == "" ? "" : " on " + who) : quick ? n + ", thirty seconds" : n + " fading";
      case 'F': return full ? n + " has faded" : quick && e.W != null && e.W.Gem > 0 ? n + " faded, gem " + e.W.Gem : n + " faded";
      case 'G': return full ? n + " faded from " + who : n + " faded" + at;
      default: return e.S.Kind == "charm" ? "Charm broke" + (full || quick ? at : "") : full ? n + " wore off " + who : n + " faded" + (quick || e.S.Kind == "mez" ? at : ""); } }
  /// ok, warn or bad: which color the words are on the meter.
  public static string Tone(char what) { return what == 'L' ? "ok" : what == 'S' ? "warn" : "bad"; }
  // ---- the player's own words ----
  /// "Spirit of the Puma|S" to what it should say. NAME stands for the monster or the person.
  public static volatile Dictionary<string,string> Own = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  /// How names should sound: "Turgur's" to "TUR-gurz".
  public static volatile Dictionary<string,string> Like = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  static string Mine(TrigSay e) { string v; if (e.Word != null && !e.Game || !Own.TryGetValue(e.S.Name + "|" + e.What, out v) || v.Trim() == "") return null; return Regex.Replace(v, @"\bNAME\b", e.Who == "" ? "you" : e.Who.Replace("$", "$$")).Trim(); }
  /// The voices don't know the made-up words in this game, so some are spelled the way they sound. The natural voice already knows these.
  static readonly string[] Sound = {"lich=litch", "liches=litches", "loathling=lohthling"};
  public static string Spoken(string t, bool natural = false) { foreach (var x in Like.OrderByDescending(x => x.Key.Length)) { string to = natural ? x.Value : Regex.Replace(x.Value, @"(?<=\w)-(?=\w)", "").ToLowerInvariant(); t = Regex.Replace(t, @"(?<![\w-])" + Regex.Escape(x.Key) + @"(?![\w-])", to.Replace("$", "$$"), RegexOptions.IgnoreCase); } if (!natural) foreach (var s in Sound) { var q = s.Split('='); t = Regex.Replace(t, @"\b" + q[0] + @"\b", q[1], RegexOptions.IgnoreCase); } return t.Replace('`', '\'').Replace('_', ' '); }
}
}
