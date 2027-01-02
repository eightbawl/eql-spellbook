using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.RegularExpressions; using System.Windows.Forms;
namespace EqlSets {
/// Puts the program's buttons together on one hotbar page: Hotbar 1, page 10, or the next page down when that one is taken.
public partial class Bars {
  public static readonly string[] Main6 = {"SPELLBOOK", PetsName, "BATTLE", "BUFF", "PERM", "PET"};
  /// The same button goes in the same slot on every loadout.
  static readonly string[] Seats = Main6.Concat(new[]{"GATE", "INVIS", "IVU", "IV2U", "SOW"}).ToArray();
  bool Ours(string v) { int id = MacroId(v); Dictionary<string,string> s; return id >= 0 && soc.TryGetValue(SocKey(id), out s) && (IsPets(s) || Names.Any(k => Loads(s, k))); }
  /// An empty page, or one that already has this program's buttons and room for the rest. Hotbars that are on screen come first. Null when there's no room anywhere.
  int[] PageFor(int need, HashSet<int> on) { var all = Enumerable.Range(1, 11).OrderBy(b => on.Count == 0 || on.Contains(b) ? 0 : 1).ThenBy(b => b).SelectMany(b => Enumerable.Range(1, 10).Reverse().Select(p => new[]{b, p})).ToList();
    Func<int[],List<string>> has = w => Enumerable.Range(1, 12).Select(i => { string v; return Slot.TryGetValue(Key(w[0], w[1], i), out v) ? v : null; }).Where(v => v != null).ToList();
    return all.FirstOrDefault(w => { var h = has(w); return h.Count == 0 || w[1] > 1 && 12 - h.Count >= need && h.Any(Ours); }) ?? all.FirstOrDefault(w => 12 - has(w).Count >= need); }
  /// Where each of these buttons should go. They all land on one page.
  public Dictionary<string,int[]> Places(IEnumerable<string> keys, HashSet<int> on, IEnumerable<int[]> taken = null) { var l = keys.ToList(); var r = new Dictionary<string,int[]>(); if (l.Count == 0) return r; var w = PageFor(l.Count, on); if (w == null) return r; var used = new HashSet<int>((taken ?? new int[0][]).Where(t => t[0] == w[0] && t[1] == w[1]).Select(t => t[2])); Func<int,bool> free = i => i <= 12 && !used.Contains(i) && !Slot.ContainsKey(Key(w[0], w[1], i));
    foreach (var k in l.OrderBy(k => Array.IndexOf(Seats, k) < 0 ? 99 : Array.IndexOf(Seats, k))) { int s = Array.IndexOf(Seats, k) + 1; if (s < 1 || !free(s)) s = Enumerable.Range(1, 12).FirstOrDefault(free); if (s < 1) continue; used.Add(s); r[k] = new[]{w[0], w[1], s}; } return r; }
  public bool HasButton(string k) { return k == PetsName ? PetsState() < 2 : Where(k) != null; }
  /// "Hotbar 1, page 10"
  public static string PageName(int[] w) { return "Hotbar " + w[0] + ", page " + w[1]; }
  /// Which macro this is and the name it has now, so the program can find the one it made.
  public string Mark(string set) { var w = MacroAt(set); return w == null ? "" : w[0] + "/" + w[1] + "|" + R.NameOf(set); }
  /// A macro this program made gets its set's new name, and so do the buttons that use it. Returns its new mark, or null when there was nothing to do. One the player has changed since is left alone.
  public string Remark(string mark, string set) { var q = mark.Split('|'); string nn = R.NameOf(set), n; Dictionary<string,string> s; if (q.Length != 2 || q[1].Equals(nn, StringComparison.OrdinalIgnoreCase) || !soc.TryGetValue(q[0], out s) || s.ContainsKey("Line2") || !(Arg(s) ?? "").Equals(q[1], StringComparison.OrdinalIgnoreCase) || !s.TryGetValue("Name", out n) || !n.Trim().Equals(q[1], StringComparison.OrdinalIgnoreCase)) return null;
    var h = q[0].Split('/').Select(int.Parse).ToArray(); int id = (h[0] - 1) * 12 + h[1] - 1; string p = "Page" + h[0] + "Button" + h[1], sec = ""; var before = L.ToArray(); var ok = new HashSet<int>();
    for (int i = 0; i < L.Count; i++) { var l = L[i]; if (l.StartsWith("[")) { sec = l; continue; } if (sec == "[Socials]") { if (l.StartsWith(p + "Name=")) { L[i] = p + "Name=" + nn; ok.Add(i); } else if (l.StartsWith(p + "Line1=")) { L[i] = p + "Line1=/memspellset " + nn.ToLowerInvariant(); ok.Add(i); } }
      else if (sec.StartsWith("[HotButtons")) { var m = Regex.Match(l, @"^(Page(\d+)Button(\d+)=E" + id + @",[^,]*,[^,]*,[^,]*,)[^,]*(,.*)$"); if (m.Success) { L[i] = m.Groups[1].Value + nn + m.Groups[4].Value; ok.Add(i); int b = sec == "[HotButtons]" ? 1 : int.Parse(sec.Substring(11).TrimEnd(']')); Slot[Key(b, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value))] = L[i].Substring(L[i].IndexOf('=') + 1); } } }
    s["Name"] = nn; s["Line1"] = "/memspellset " + nn.ToLowerInvariant(); if (before.Length != L.Count || Enumerable.Range(0, L.Count).Any(i => before[i] != L[i] && !ok.Contains(i))) throw new Exception("Safety check failed while renaming a button. Nothing was saved."); return q[0] + "|" + nn; }
}
partial class Main {
  /// A button setup made before its set was ever saved. Until then a set with that name is the player's own.
  string MadeKey(int n, string k) { return "made." + Who + "." + n + "." + k; } string OweKey { get { return "tenowe." + Who; } }
  HashSet<int> BarsOn(int n) { return Bars.Vis(Path.Combine(dir, "UI_" + Who + "_LO" + n + ".ini")); }
  /// Buttons setup made on this loadout follow their sets to a new name. Returns what to remember once it's saved.
  Dictionary<string,string> Follow1(Bars b, int n) { var d = new Dictionary<string,string>(); foreach (var k in Rules.Keys) { var m = st[MadeKey(n, k)]; if (m == "") continue; var x = b.Remark(m, k); if (x != null) d[MadeKey(n, k)] = x; } return d; }
  /// The end of first-time setup: every button, on every loadout, on one page. Nothing that's already on a hotbar is touched.
  void PutTen() { var files = LoFiles(); if (files.Count == 0) return;
    if (!Closed()) { st[OweKey] = "1"; st.Save(); Say("Your settings are saved. Your buttons go on your hotbars as soon as the game is closed.", Th.HueInk); return; }
    st[OweKey] = ""; var kept = new List<Kept>(); var at = new SortedDictionary<int,int[]>(); var no = new List<string>(); bool some = false; string stop = "";
    foreach (var kv in files.OrderBy(x => x.Key)) { int n = kv.Key; var r = Eff(n); var on = BarsOn(n); var made = new Dictionary<string,string>(); int[] page = null; try {
        string text = Text1(kv.Value); Func<string,string> put = x => { made.Clear(); page = null; var b = new Bars(x, r); b.BookUp(); if (b.PetsState() == 1) b.PetsPut(null); b = new Bars(b.Text, r); var need = Bars.Main6.Where(k => !b.HasButton(k)).ToList(); if (need.Count < Bars.Main6.Length) some = true; var go = b.Places(need, on); if (need.Count > 0 && go.Count == 0) throw new Exception("there's no empty hotbar page for them.");
            int[] w; if (go.TryGetValue(Bars.PetsName, out w) && !b.HasButton(Bars.PetsName)) { var why = b.PetsPut(w); if (why != null) throw new Exception(why + "."); page = w; b = new Bars(b.Text, r); go.Remove(Bars.PetsName); } var mid = b.Text;
            foreach (var g in go) { page = g.Value; 
              bool had = b.HasMacro(g.Key); var why = b.Add(g.Key, g.Value[0], g.Value[1], g.Value[2]); if (!string.IsNullOrEmpty(why)) throw new Exception(why + "."); if (!had && g.Key != "SPELLBOOK") made[MadeKey(n, g.Key)] = b.Mark(g.Key); }
            if (!b.OnlyAdded(mid)) throw new Exception("Safety check failed while adding buttons. Nothing was saved."); return b.Text; };
        if (put(text) == text) continue; var bak = Loadout.Save(kv.Value, new List<SetList>(), BakDir, r, put, null, true); var k1 = new Kept { File = kv.Value, Bak = bak, New = File.ReadAllBytes(kv.Value) }; foreach (var m in made) { k1.Rec[m.Key] = st[m.Key]; st[m.Key] = m.Value; } kept.Add(k1); if (page != null) at[n] = page; if (n == Lo && saved) snapAt = File.GetLastWriteTimeUtc(kv.Value); }
      catch (UnauthorizedAccessException) { stop = "Windows wouldn't let me write to the game folder. Close this, right-click the program, choose Run as administrator, and try again."; st[OweKey] = "1"; break; } catch (Exception e) { no.Add("Loadout " + n + ": " + e.Message); } }
    if (kept.Count > 0) { many.Clear(); many.AddRange(kept); lastBak = null; lastRec.Clear(); st["newbtn." + Who] = "1"; } st.Save(); syncStamp = ""; Refresh2();
    string first = "Hotbar 1, page 10"; var off = at.Where(x => Bars.PageName(x.Value) != first).ToList(); bool every = at.Count == files.Count && off.Count == 0; var more = new List<string>();
    if (at.Count > 0) { string main = off.Count == at.Count ? Bars.PageName(off[0].Value) : first; var others = at.Where(x => Bars.PageName(x.Value) != main).ToList(); string head = "Your buttons are on " + main + (every || others.Count == 0 && at.Count == files.Count ? ", on every loadout." : ".");
      if (off.Count > 0) more.Add(others.Count == 0 ? first + " already had something on it." : "On these, that page was already taken, so they're here instead:\n" + string.Join("\n", others.GroupBy(x => Bars.PageName(x.Value)).Select(g => char.ToUpper(List(g.Select(x => x.Key))[0]) + List(g.Select(x => x.Key)).Substring(1) + ":  " + g.Key).ToArray())); if (some) more.Add("Any you already had stayed where they were."); more.Add("Move them wherever you want them. The spell set buttons start working once you save your spell sets.");
      using (var d = new BagAsk(head, string.Join("\n\n", more.ToArray()), "OK", null, "Your buttons")) d.ShowDialog(this); }
    else if (no.Count == 0 && stop == "") using (var d = new BagAsk("You already have all of Spellbook's buttons.", "They stayed right where they were.", "OK", null, "Your buttons")) d.ShowDialog(this);
    if (stop != "" || no.Count > 0) MessageBox.Show(this, (stop != "" ? stop : "The buttons couldn't be added here:\n\n" + string.Join("\n", no.ToArray())), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); if (stop == "") Say("Your settings are saved. Next, log in and click " + rules.NameOf("SPELLBOOK") + " on every loadout.", Th.Ok); Refresh2(); }
  /// Setup finished while the game was open. This runs every couple of seconds and puts the buttons on once it's closed.
  void TenLate() { if (mine == null || Who == "" || st[OweKey] != "1" || busy || dragging || Asking || !Visible || WindowState == FormWindowState.Minimized || !CanFocus || GameOpen()) return; PutTen(); }
  // ---- buttons that go on with a save ----
  readonly List<string[]> added1 = new List<string[]>(); // loadout, what was added, where
  /// Where each button goes when a loadout is saved. Nothing is asked. One that's already on a hotbar stays there, and one the player took off stays off.
  Dictionary<string,int[]> Spot(List<SetList> sets, List<Custom> cs, Rules r) { string text = Text1(builtFile); Dictionary<string,string> z; var have = Loadout.Read(text, out z).Keys.ToList(); var bars = new Bars(text, r); Follow1(bars, Lo); var single = rules.Singles && B != null ? B.SingleSets().Select(x => x.Name).ToList() : new List<string>(); var gone = Off(Lo); var at = new Dictionary<string,int[]>(); var need = new List<string>();
    foreach (var k in Bars.Names.Concat(cs.Select(c => c.Key))) { var w = bars.Where(k); if (w != null) { at[k] = w; continue; } if (gone.Contains(k)) continue; var c = cs.FirstOrDefault(q => q.Key == k); bool want; if (c != null) want = !c.Placed.Contains(Lo); else if (k == "SPELLBOOK") want = true; else if (r.Find(k, have) == null) want = sets.Any(s => s.Name == k) || single.Contains(k); else want = st[Rec(Lo, k)] == "" && sets.Any(s => s.Name == k); if (!want) continue;
      if (c != null) w = c.Btn; else rules.Buttons.TryGetValue(k, out w); if (w != null && bars.What(w[0], w[1], w[2]) == "" && !at.Values.Any(v => v.SequenceEqual(w))) at[k] = w; else need.Add(k); }
    foreach (var x in bars.Places(need, BarsOn(Lo), at.Values)) at[x.Key] = x.Value; return at; }
  static string Words1(IList<string> l) { return l.Count < 2 ? string.Concat(l.ToArray()) : string.Join(", ", l.Take(l.Count - 1).ToArray()) + " and " + l[l.Count - 1]; }
  /// Tells the player about one-spell sets that were added, and about buttons that couldn't go on the usual page.
  void Told() { if (added1.Count == 0) return; var t = added1.GroupBy(x => x[1] + "|" + x[2] + "|" + x[3]).Select(g => { var a = g.First(); var names = a[1].Split(','); string los = List(g.Select(x => int.Parse(x[0]))); bool one = names.Length == 1; return a[3] == "1" ? Words1(names) + (one ? " was" : " were") + " added to " + los + "." + (a[2] == "" ? "" : one ? " Its button is on " + a[2] + "." : " Their buttons are on " + a[2] + ".") : "The " + Words1(names) + (one ? " button" : " buttons") + " on " + los + (one ? " is" : " are") + " on " + a[2] + "."; }).ToArray(); added1.Clear(); MessageBox.Show(this, string.Join("\n\n", t) + "\n\nMove them wherever you want them.", "New buttons", MessageBoxButtons.OK, MessageBoxIcon.Information); }
}
}
