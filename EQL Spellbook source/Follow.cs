using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Puts a fresh build into a list on screen without undoing what the player changed by hand.
public static class Merge {
  /// cur: what's on screen. was: spell names the program itself picked, by gem. fresh: what it would pick now. star: gems the player starred.
  public static Pick[] Run(Pick[] cur, string[] was, Pick[] fresh, Builder b, Func<int,bool> star, bool stack, Builder old = null) {
    var r = new Pick[14]; var used = new HashSet<string>(); var hand = new List<Spell>(); var open = new List<int>(); var from = new int[14];
    for (int i = 0; i < 14; i++) { var c = cur[i]; if (c == null) { if (was[i] == null) { open.Add(i); from[i] = i; } continue; }
      from[i] = Array.IndexOf(was, c.S.Name); if ((from[i] < 0 || star(i)) && (b.Can(c.S) || was[i] == "-")) { if (!star(i) && b.Can(c.S) && old != null && old.Better(c.S).Count == 0) { var up = b.Better(c.S).FirstOrDefault(s => !cur.Concat(fresh).Concat(r).Any(p => p != null && p.S.Name == s.Name) && !(stack && cur.Any(p => p != null && p != c && b.Clash(p.S, s) && !b.Clash(p.S, c.S)))); if (up != null) c = new Pick { S = up, Why = c.Why }; } r[i] = c; used.Add(c.S.Name); hand.Add(c.S); } else { if (from[i] < 0) from[i] = i; open.Add(i); } }
    Func<Pick,bool> ok = p => p != null && !used.Contains(p.S.Name) && !(stack && hand.Any(h => b.Clash(h, p.S)));
    var wait = new List<int>(); foreach (var i in open) { var p = fresh[from[i]]; if (ok(p)) { r[i] = p; used.Add(p.S.Name); } else wait.Add(i); }
    foreach (var i in wait) { var c = cur[i]; var p = fresh.FirstOrDefault(ok); if (p == null && stack && c != null && fresh[from[i]] != null && b.Can(c.S) && ok(c)) p = c; if (p != null) { r[i] = p; used.Add(p.S.Name); } }
    var names = new HashSet<string>(cur.Where(c => c != null && !c.New).Select(c => c.S.Name)); foreach (var p in r) if (p != null) p.New = !names.Contains(p.S.Name); return r; }
  /// The program's own picks after an update, by gem. "-" means the player decided that gem.
  public static string[] Next(Pick[] cur, string[] was, Pick[] now, Pick[] fresh) {
    var mine = new HashSet<string>(cur.Where(c => c != null && Array.IndexOf(was, c.S.Name) < 0).Select(c => c.S.Name)); var on = new HashSet<string>(now.Where(x => x != null).Select(x => x.S.Name)); var r = new string[14];
    for (int k = 0; k < 14; k++) { bool blank = now[k] == null && cur[k] == null; if (blank && was[k] == null) continue; var f = fresh[k] == null ? null : fresh[k].S.Name; r[k] = f == null ? (blank ? "-" : null) : mine.Contains(f) ? "-" : f; }
    for (int i = 0; i < 14; i++) { if (now[i] == null || mine.Contains(now[i].S.Name) || Array.IndexOf(r, now[i].S.Name) >= 0) continue; int k = Array.IndexOf(was, now[i].S.Name); if (k >= 0 && (r[k] == null || !on.Contains(r[k]))) r[k] = now[i].S.Name; }
    return r; }
  public static string[] Names(SetList l) { return l.G.Select(p => p == null ? null : p.S.Name).ToArray(); }
}
//MAIN
partial class Main {
  CheckBox follow; Dictionary<SetPanel,string[]> auto = new Dictionary<SetPanel,string[]>();
  void Base(SetPanel p) { auto[p] = Merge.Names(p.L); }
  /// After X: the spell that took its place is the program's own pick, so a later update may improve it.
  void Based(SetPanel p, string gone, string next) { string[] a; if (!auto.TryGetValue(p, out a)) return; int k = Array.IndexOf(a, gone); if (k >= 0) a[k] = next; if (p == pP) auto[p] = p.L.G.Select(x => x != null && a.Contains(x.S.Name) ? x.S.Name : null).ToArray(); }
  static SetList Make(Builder b, string n) { return n == "BATTLE" ? b.Battle() : n == "BUFF" ? b.BuffSet() : n == "PERM" ? b.Perm() : b.PetSet(); }
  /// The log says a level changed. It never says which loadout, so only a step that fits the loadout on screen counts.
  int Step(List<int[]> ups, out int odd) { int at; odd = 0; if (!int.TryParse(lvl.Text, out at)) return 0; int go = at; foreach (var u in ups) { if (u[1] == go) continue; if (u[0] == go) { go = u[1]; odd = 0; } else odd = u[1]; } if (lvl.Items.IndexOf(go.ToString()) < 0) go = at; return go == at ? 0 : go; }
  /// Level-ups, new spells and upgrades from the log go straight into the lists on screen.
  void Live(List<int[]> ups, List<string> news, Color tone) {
    int odd = 0, to = follow.Checked && Lo > 0 ? Step(ups, out odd) : 0; var old = Bld(); var had = new HashSet<string>(old == null ? new string[0] : old.Usable.Select(s => s.Name)); bool built = B != null; var say = new List<string>(); var mineWere = OwnSets().Where(c => old != null).ToDictionary(c => c, c => Merge.Names(Fill(c, old, null)));
    if (to > 0) { loading = true; lvl.SelectedIndex = lvl.Items.IndexOf(to.ToString()); loading = false; Remember(); st.Save(); }
    bool sing = built && SongsMine(old); tmp = null; Builder nb = null; if (old != null && (to > 0 || news.Count > 0)) { nb = new Builder { R = rules, Book = mine, Rank = rank, Cls = old.Cls, Level = to > 0 ? to : old.Level, Pets = built ? B.Pets : pets.Checked }; nb.Prepare(); Songs(nb, Lo); }
    if (to > 0) { var opened = nb == null ? new List<string>() : nb.Usable.Where(s => !had.Contains(s.Name)).OrderByDescending(s => s.LevelFor(nb.Cls)).Select(s => s.Name).ToList(); say.Add("Loadout " + Lo + " is now level " + to + ". " + (opened.Count > 0 ? "You can now cast " + Few(opened) : "Nothing new to cast at this level")); }
    else if (odd > 0 && follow.Checked) say.Add("You're now level " + odd + " in the game, but loadout " + Lo + " here is set to " + (lvl.Text == "" ? "no level" : lvl.Text) + ". If this is the loadout you're playing, pick " + odd + " under Level");
    say.AddRange(news);
    if (built && nb != null) { B = nb; int n = 0; var where = new List<string>(); foreach (var p in Four) { var f = Make(B, p.L.Name); string[] w; if (!auto.TryGetValue(p, out w)) w = Merge.Names(p.L); var l = p.L; var before = Merge.Names(l); bool blank = before.All(x => x == null); var g = Merge.Run(l.G, w, f.G, B, i => l.G[i] != null && SetPanel.IsStar(rules, l, i), p == pB || p == pU, old); if (p == pB && sing) for (int i = 8; i < 14; i++) { g[i] = f.G[i]; if (g[i] != null) g[i].New = !before.Contains(g[i].S.Name); }
        var nl = new SetList { Name = l.Name, G = g }; auto[p] = saved ? Enumerable.Repeat("-", 14).ToArray() : Merge.Next(l.G, w, g, f.G); p.Show(nl, B); if (blank && g.Any(x => x != null)) p.On.Checked = true; if (!before.SequenceEqual(Merge.Names(nl))) { n++; where.Add(rules.NameOf(p.L.Name)); } }
      say.Add(n > 0 ? "Updated " + string.Join(", ", where.ToArray()) + ". New picks are marked NEW. Click Save This Loadout to keep them" : "Your sets didn't need to change"); }
    else if (nb != null && !(to == 0 && B == null && mineWere.Count > 0)) say.Add("Click Build spell sets to use them");
    if (nb != null) { var ups2 = new List<string>(); foreach (var c in mineWere) { var now = Merge.Names(Fill(c.Key, nb, null)); for (int i = 0; i < 14; i++) if (now[i] != c.Value[i] && now[i] != null) ups2.Add(now[i] + " for " + c.Value[i] + " in " + c.Key.Name); } if (ups2.Count > 0) say.Add("Better versions in your custom sets: " + Few(ups2)); }
    ShowCustoms(); if (say.Count > 0) Say(string.Join(".  ", say.ToArray()) + ".", tone); }
  /// Custom sets keep the spells the player chose. What's shown and saved is the best version of each one that this build can cast.
  void Better(Custom c, Builder b, SetList l) {
    if (c.Early) { foreach (var p in l.G) if (p != null && b.Better(p.S).Count > 0) c.Exact.Add(p.S.Name); c.Early = false; KeepCustoms(); } if (!c.Auto) return; var jobs = b.Jobs();
    foreach (int i in Enumerable.Range(0, 14).Where(k => l.G[k] != null && b.Can(l.G[k].S) && !c.Exact.Contains(l.G[k].S.Name)).OrderByDescending(k => l.G[k].S.LevelFor(b.Cls)).ToList()) { var s = l.G[i].S;
      var up = b.Better(s).FirstOrDefault(x => !l.G.Any(p => p != null && (p.S.Name == x.Name || (p.S != s && b.Clash(p.S, x) && !b.Clash(p.S, s))))); if (up != null) l.G[i] = new Pick { S = up, Why = "Was " + s.Name }; } }
  /// The player puts a spell in a custom gem. An older version picked while a better one is there stays as picked.
  void Put(Custom c, int g, Spell s) { var b = Bld(); var now = Fill(c, b, null); for (int i = 0; i < 14; i++) if (i != g && now.G[i] != null && now.G[i].S.Name == s.Name) c.Gems[i] = c.Gems[g]; c.Gems[g] = s.Name; if (b != null && b.Better(s).Count > 0) c.Exact.Add(s.Name); else c.Exact.Remove(s.Name); }
  void Seen() { foreach (var p in Four) { if (p.L == null) continue; foreach (var g in p.L.G) if (g != null) g.New = false; p.Show(p.L, B); } }
}
}
