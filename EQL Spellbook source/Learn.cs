using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
namespace EqlSets {
/// Learns which buffs replace each other by reading the game's log. The game says it outright when a buff is blocked or overwritten, and it can be worked out when one fades just as another lands.
public class Stacks {
  /// One buff that beat another. Sure: the game said so by name. Faded: how often the loser wore off right as the winner landed.
  public class Beat { public string Win, Lose; public int WinRank, LoseRank, Sure, Faded; public bool Alike;
    public bool Good { get { return Alike; } } public string Key { get { return Win + ">" + Lose; } }
    public string Words { get { return Win + " beats " + Lose; } } public override string ToString() { return Win + " > " + Lose; } }
  public readonly Dictionary<string,Beat> All = new Dictionary<string,Beat>(StringComparer.OrdinalIgnoreCase); public long Pos; public HashSet<string> Gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  readonly Dictionary<string,Spell> book; readonly Dictionary<string,List<string>> on = new Dictionary<string,List<string>>(), off = new Dictionary<string,List<string>>(), other = new Dictionary<string,List<string>>();
  static readonly string[] Rom = {"","I","II","III","IV","V","VI","VII","VIII","IX","X","XI"}; static readonly int[] Loose = {10,79,148,149,254,35,36,116,57};
  /// strings: the game's spells_us_str.txt, which has what you see when each spell lands and fades.
  public Stacks(Dictionary<string,Spell> index, IEnumerable<Spell> all, string strings) { book = index; if (!File.Exists(strings)) return; var ids = new Dictionary<int,string>(); foreach (var s in all) if (!s.Disc) ids[s.Id] = s.Name;
    using (var sr = Open(strings, 0)) { string l; while ((l = sr.ReadLine()) != null) { var f = l.Split('^'); int id; string n; if (f.Length < 6 || !int.TryParse(f[0], out id) || !ids.TryGetValue(id, out n)) continue; Put(on, f[3], n); Put(other, f[4], n); Put(off, f[5], n); } } }
  static void Put(Dictionary<string,List<string>> d, string k, string n) { k = k.Trim(); if (k == "") return; List<string> l; if (!d.TryGetValue(k, out l)) d[k] = l = new List<string>(); if (!l.Contains(n)) l.Add(n); }
  static StreamReader Open(string f, long at) { var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20); fs.Seek(at, SeekOrigin.Begin); return new StreamReader(fs, Encoding.GetEncoding(28591), false, 1 << 20); }
  /// A spell's name without its rank. Null when it isn't a spell players have.
  string Name(string x, out int rank) { rank = 0; Spell s; if (book.TryGetValue(x, out s)) return s.Name; int sp = x.LastIndexOf(' '); if (sp < 1) return null; int r = Array.IndexOf(Rom, x.Substring(sp + 1)); if (r < 1 || !book.TryGetValue(x.Substring(0, sp), out s)) return null; rank = r; return s.Name; }
  bool Buff(string n) { Spell s; return book.TryGetValue(n, out s) && s.Good && s.DurF != 0; }
  bool Kin(string a, string b) { Spell x, y; return book.TryGetValue(a, out x) && book.TryGetValue(b, out y) && x.E.Any(p => p.Base != 0 && !Loose.Contains(p.Spa) && y.E.Any(q => q.Spa == p.Spa && q.Base != 0)); }
  /// A song and a spell only get in each other's way when both are haste.
  bool Apart(string a, string b) { Spell x, y; return book.TryGetValue(a, out x) && book.TryGetValue(b, out y) && Builder.IsSong(x) != Builder.IsSong(y) && !(x.Has(11) && y.Has(11)); }
  void Saw(string w, int wr, string l, int lr, bool sure) { if (w == null || l == null || w.Equals(l, StringComparison.OrdinalIgnoreCase) || !Buff(w) || !Buff(l) || Apart(w, l)) return; Beat b; string k = w + ">" + l; if (!All.TryGetValue(k, out b)) All[k] = b = new Beat { Win = w, Lose = l, Alike = Kin(w, l) }; if (sure) b.Sure++; else b.Faded++; b.WinRank = Math.Max(b.WinRank, wr); b.LoseRank = Math.Max(b.LoseRank, lr); }
  // what's going on right now in the log
  readonly HashSet<string> up = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string cast; int castRank; string sec = ""; int n, castAt; readonly List<KeyValuePair<int,string[]>> faded = new List<KeyValuePair<int,string[]>>(); readonly List<KeyValuePair<int,string>> lost = new List<KeyValuePair<int,string>>();
  const string Block = " spell did not take hold", By = "(Blocked by ";
  public void Line(string l) { if (l.Length < 28 || l[0] != '[' || l[25] != ']') return; n++; if (string.CompareOrdinal(l, 12, sec, 0, 8) != 0) { sec = l.Substring(12, 8); faded.Clear(); lost.Clear(); } string x = l.Substring(27).TrimEnd(); int r, r2;
    if (x.StartsWith("Your ", StringComparison.Ordinal)) { int a = x.IndexOf(Block, StringComparison.Ordinal); if (a > 5) { int b = x.IndexOf(By, a, StringComparison.Ordinal); if (b > 0 && x.EndsWith(".)")) { var l0 = Name(x.Substring(5, a - 5), out r); var w0 = Name(x.Substring(b + By.Length, x.Length - b - By.Length - 2), out r2); Saw(w0, r2, l0, r, true); } return; }
      a = x.IndexOf(" spell on ", StringComparison.Ordinal); if (a > 5 && x.EndsWith(" has been overwritten.")) { var l0 = Name(x.Substring(5, a - 5), out r); if (l0 != null) lost.Add(new KeyValuePair<int,string>(r, l0 + "\n" + x.Substring(a + 10, x.Length - a - 10 - 22))); return; } }
    if (x.StartsWith("You begin casting ", StringComparison.Ordinal)) { cast = Name(x.Substring(18).TrimEnd('.'), out castRank); castAt = n; return; }
    if (x.StartsWith("You have been slain", StringComparison.Ordinal) || x == "You died.") { up.Clear(); return; }
    if (x.IndexOf(" points", StringComparison.Ordinal) > 0) return; List<string> c;
    if (lost.Count > 0 && cast != null) foreach (var o in lost.ToList()) { var q = o.Value.Split('\n'); List<string> t; if (x.StartsWith(q[1], StringComparison.OrdinalIgnoreCase) && other.TryGetValue(x.Substring(q[1].Length).Trim(), out t) && t.Contains(cast)) { Saw(cast, castRank, q[0], o.Key, true); lost.Remove(o); } }
    if (off.TryGetValue(x, out c)) { var mine = c.Where(up.Contains).ToArray(); var all = mine.Length > 0 ? mine : c.ToArray(); if (all.Length == 1) up.Remove(all[0]); faded.Add(new KeyValuePair<int,string[]>(n, all)); }
    if (on.TryGetValue(x, out c)) { bool own = cast != null && c.Contains(cast); string who = own ? cast : c.Count == 1 ? c[0] : null; if (who == null) return; if (own) foreach (var z in faded) if (n - z.Key <= 3 && z.Value.Length == 1 && !z.Value[0].Equals(who, StringComparison.OrdinalIgnoreCase)) Saw(who, castRank, z.Value[0], 0, false); faded.Clear(); if (Buff(who)) up.Add(who); } }
  /// Reads what's new in the log. Only whole lines are used.
  public void Read(string file) { long len = new FileInfo(file).Length; if (Pos > len) Pos = 0; if (len == Pos) return; using (var sr = Open(file, Pos)) { string l; long at = Pos; var fs = sr.BaseStream; while ((l = sr.ReadLine()) != null) { if (at + l.Length + 1 > len) break; at += l.Length + 2; if (at > len) { at -= l.Length + 2; break; } Line(l); } Pos = Math.Min(at, len); } }
  public List<Beat> Known { get { return All.Values.Where(b => b.Good && !Gone.Contains(b.Key) && !Apart(b.Win, b.Lose)).OrderBy(b => b.Win).ThenBy(b => b.Lose).ToList(); } }
  public string Text { get { return string.Join(";", All.Values.OrderBy(b => b.Key).Select(b => b.Key + "|" + b.WinRank + "|" + b.LoseRank + "|" + b.Sure + "|" + b.Faded + "|" + (b.Alike ? 1 : 0)).ToArray()); } set { All.Clear(); foreach (var x in (value ?? "").Split(';')) { var q = x.Split('|'); int a, b, c, d; if (q.Length != 6) continue; int g = q[0].IndexOf('>'); if (g < 1 || !int.TryParse(q[1], out a) || !int.TryParse(q[2], out b) || !int.TryParse(q[3], out c) || !int.TryParse(q[4], out d)) continue; All[q[0]] = new Beat { Win = q[0].Substring(0, g), Lose = q[0].Substring(g + 1), WinRank = a, LoseRank = b, Sure = c, Faded = d, Alike = q[5] == "1" }; } } }
}
}
