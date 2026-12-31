using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// The first setup step: what kind of spell goes in each gem, laid out like the game's gems.
partial class SetupDialog {
  Dictionary<string,KindPick[]> kindBox; Dictionary<string,Control> kindGrid; const string Auto = "Let the program pick", Blank = "Leave empty";
  void GemKinds(FlowLayoutPanel p, Rules r) { kindBox = new Dictionary<string,KindPick[]>(); kindGrid = new Dictionary<string,Control>();
    var top = new Panel { Width = Th.Z(570), Height = Th.Z(42), Margin = new Padding(Th.Z(4), 0, Th.Z(4), Th.Z(4)) }; var hold = new Panel { Width = Th.Z(570), Height = Th.Z(7 * 36), Margin = new Padding(Th.Z(4), 0, Th.Z(4), 0) };
    foreach (var set in Rules.KindSets) { 
      var g = new Panel { Size = hold.Size, Location = new Point(0, 0), Visible = false }; var k = r.KindsFor(set); foreach (var v0 in k.Values.Concat(Enumerable.Range(1, 14).Select(q => r.Second(set, q))).Where(v0 => v0 != null && v0 != "empty" && v0 != "tapnuke")) if (Array.IndexOf(Sorted(set), v0) < 0) { var gl = Sorted(set).ToList(); gl.Insert(gl.Count - 1, v0); sorted = gl.ToArray(); } var boxes = new KindPick[14];
      for (int i = 0; i < 14; i++) { var names1 = Choices(set, i); int cx = i % 2 * Th.Z(288), cy = i / 2 * Th.Z(36); var n = Th.Lbl((i + 1).ToString(), Th.HueInk, 10.5f); n.AutoSize = false; n.TextAlign = ContentAlignment.MiddleRight; n.Bounds = new Rectangle(cx, cy + Th.Z(1), Th.Z(26), Th.Z(26)); var c = new KindPick { Size = new Size(Th.Z(236), Th.Z(27)), Location = new Point(cx + Th.Z(34), cy + Th.Z(1)), AccessibleName = "Gem " + (i + 1) + " in Battle" };
        c.Items.Add(Auto); c.Items.Add(Blank); c.Items.AddRange(names1.Select(q => Say(q)).ToArray()); string v; c.SelectedIndex = !k.TryGetValue(i + 1, out v) ? 0 : v == "empty" ? 1 : 2 + Array.IndexOf(names1, v); var two = r.Second(set, i + 1); if (two != null) c.Second = 2 + Array.IndexOf(names1, two); Th.Tip(c, "What kind of spell goes in gem " + (i + 1) + ".\nHold Ctrl and click to pick a second kind. It's used when the loadout doesn't have the first.");
        boxes[i] = c; g.Controls.Add(n); g.Controls.Add(c); }
      kindBox[set] = boxes; kindGrid[set] = g; hold.Controls.Add(g); }
    var all = Th.Btn("Let the Program Pick All", false); all.AutoSize = false; all.Size = new Size(Th.Z(190), Th.Z(34)); all.Location = new Point(Th.Z(570 - 190), 0); all.Click += (o, e) => { foreach (var c in kindBox[kindNow]) if (c != null) c.SelectedIndex = 0; }; Th.Tip(all, "Clears your picks for this set."); top.Controls.Add(all);
    p.Controls.Add(top); p.Controls.Add(hold); Note(p, "If a loadout doesn't have what you picked, the program puts something else useful there. Spells you always keep come first. Long cooldown spells stay in the same gem in Battle and Buff. With a bard, gems 9 to 14 are for songs."); ShowKinds("BATTLE"); }
  string kindNow = "BATTLE";
  void ShowKinds(string set) { kindNow = set; foreach (var kv in kindGrid) kv.Value.Visible = kv.Key == set; }
  /// The program's own kinds that line up with one of the game's categories, and the few the game has no name for.
  static readonly string[] Known1 = {"tap|Taps|Health","nuke|Direct Damage|Any","instant|Direct Damage|Instant","ae|Direct Damage|AE","dot|Damage Over Time|Any","stun|Direct Damage|Stun","heal|Heals|Heals","hot|Heals|Duration Heals","groupheal|Heals|Group","cure|Heals|Cure","resist|Utility Detrimental|Resist Debuffs","slow|Utility Detrimental|Slow","mez|Utility Detrimental|Enthrall","root|Utility Detrimental|Root","snare|Utility Detrimental|Snare","lull|Utility Detrimental|Calm","fd|Utility Beneficial|Feign Death","evac|Transport|Evacuate","haste|Utility Beneficial|Haste","regen|Regen|Health","mana|Regen|Mana","ds|Utility Beneficial|Damage Shield","rune|Utility Beneficial|Rune","pet|Pet|Any","petbuff|Pet|Pet Haste","petheal|Pet|Heals"};
  /// The player's spells, filled in before the window opens. The lists show the categories these are in.
  public static List<Spell> Kit = new List<Spell>(); static string[] sorted; static List<Spell> sortedFor;
  /// The kinds for a gem: the game's categories in alphabetical order, each with Any first. Long cooldown fits none of them, so it goes last.
  static string[] Sorted(string set) { if (sorted != null && sortedFor == Kit) return sorted; var l = new Dictionary<string,string>(); foreach (var x in Known1) { var q = x.Split('|'); l[q[1] + ": " + q[2]] = q[0]; }
    foreach (var p in Kit.Where(s => !s.Disc && !Builder.IsSong(s) && s.DurF != 50 && s.MinAny <= 60).Select(s => new[]{Sorts.Cat(s), Sorts.Sub(s)})) foreach (var u in new[]{p[1], "Any"}) { string n = p[0] + ": " + u, k; if (!l.ContainsKey(n) && (k = Sorts.KindOf(p[0], u)) != null) l[n] = k; }
    sortedFor = Kit; return sorted = l.OrderBy(x => KindPick.CatOf(x.Key), StringComparer.OrdinalIgnoreCase).ThenBy(x => KindPick.SubOf(x.Key) == "Any" ? 0 : 1).ThenBy(x => KindPick.SubOf(x.Key), StringComparer.OrdinalIgnoreCase).Select(x => x.Value).Concat(new[]{"longcd"}).ToArray(); }
  /// Gem 1 has one more choice, at the top.
  static string[] Choices(string set, int i) { return i == 0 && set == "BATTLE" ? new[]{"tapnuke"}.Concat(Sorted(set)).ToArray() : Sorted(set); }
  static string Say(string k) { if (k == "tapnuke") return "Best Tap or Nuke"; if (Sorts.IsKind(k)) { var n = Sorts.Names(k); return n[0] + ": " + n[1]; } var w = Known1.FirstOrDefault(x => x.StartsWith(k + "|")); return w == null ? Builder.Text(k) : w.Substring(k.Length + 1).Replace("|", ": "); }
  Dictionary<string,Dictionary<int,string>> SecondKinds() { var d = new Dictionary<string,Dictionary<int,string>>(); foreach (var kv in kindBox) { for (int i = 0; i < 14; i++) if (kv.Value[i] != null && kv.Value[i].Second >= 2) { var l = Choices(kv.Key, i); if (!d.ContainsKey(kv.Key)) d[kv.Key] = new Dictionary<int,string>(); d[kv.Key][i + 1] = l[kv.Value[i].Second - 2]; } } return d; }
  Dictionary<string,Dictionary<int,string>> PickedKinds() { var d = new Dictionary<string,Dictionary<int,string>>(); foreach (var kv in kindBox) { var m = d[kv.Key] = new Dictionary<int,string>(); for (int i = 0; i < 14; i++) { if (kv.Value[i] == null) continue; var l = Choices(kv.Key, i); int x = kv.Value[i].SelectedIndex; if (x > 0) m[i + 1] = x == 1 ? "empty" : l[x - 2]; } } return d; }
}
}
