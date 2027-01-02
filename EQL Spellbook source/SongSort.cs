using System; using System.Collections.Generic; using System.Linq;
namespace EqlSets {
/// The types on the Songs by Gem page, and which songs count as each one. The first type listed is what the song is mostly for.
public static class SongSort {
  /// Song: its types.
  static readonly string[] List = {
    "Chant of Battle|Statistic Buffs", "Chords of Dissonance|Area damage over time", "Jaxan's Jig o` Vigor|Endurance|Health Regen", "Selo's Accelerando|Movement speed", "Hymn of Restoration|Health Regen", "Jonthan's Whistling Warsong|Self Haste",
    "Elemental Rhythms|Resists|Resist Magic|Resist Fire|Resist Cold|Armor Class", "Anthem de Arms|Group Haste|Strength", "Purifying Rhythms|Resists", "Song of Sustenance|Utility", "Tarew's Aquatic Ayre|Utility", "Guardian Rhythms|Armor Class|Resist Magic",
    "Denon's Disruptive Discord|Area damage over time", "Shauri's Sonorous Clouding|Invisibility|Utility", "Cassindra's Chant of Clarity|Mana Regen", "Largo's Melodic Binding|Slow", "Melanie's Mellifluous Motion|Utility", "Alenia's Disenchanting Melody|Dispel|Utility",
    "Lyssa's Veracious Concord|See Invis", "Psalm of Warmth|Damage Shield|Resist Cold", "Angstlich's Appalling Screech|Fear", "Psalm of Vitality|Damage Shield|Resist Disease", "Amplification|Amplification", "Agilmente's Aria of Eagles|Levitate",
    "Cassindra's Chorus of Clarity|Mana Regen", "Psalm of Cooling|Damage Shield|Resist Fire", "Cantata of Soothing|Mana Regen|Health Regen", "Denon's Dissension|Mana Drain", "Vilia's Verses of Celerity|Group Haste|Agility|Armor Class", "Psalm of Purity|Damage Shield|Resist Poison",
    "Katta's Song of Sword Dancing|Dexterity|Weapon Proc", "Psalm of Mystic Shielding|Resist Magic|Health Regen|Resists|Armor Class", "McVaxius' Berserker Crescendo|Group Haste|Strength|Armor Class", "Cassindra's Elegy|Int and wisdom", "Jonthan's Provocation|Self Haste|Attack", "Rizlona's Embers|Spell Focus",
    "Niv's Melody of Preservation|Health Regen|Strength", "Selo's Chords of Cessation|Area damage over time|Slow", "Selo's Accelerating Chorus|Movement speed", "Shield of Songs|Rune", "Melody of Ervaj|Overhaste", "Verses of Victory|Statistic Buffs|Group Haste|Armor Class|Strength|Agility",
    "Selo's Song of Travel|Movement speed", "Nillipus' March of the Wee|Armor Class|Agility|Rune", "Selo's Assonant Strain|Slow|Snare", "Vilia's Chorus of Celerity|Group Haste", "Cantata of Replenishment|Mana Regen|Health Regen", "Song of Midnight|Fear",
    "McVaxius' Rousing Rondo|Group Haste|Strength|Attack|Damage Shield", "Jonthan's Inspiration|Self Haste|Attack", "Niv's Harmonic|Armor Class", "Denon's Bereavement|Area damage over time", "Solon's Charismatic Concord|Charisma|Statistic Buffs" };
  static readonly Dictionary<string,string[]> By = List.Select(x => x.Split('|')).ToDictionary(x => x[0], x => x.Skip(1).ToArray(), StringComparer.OrdinalIgnoreCase);
  /// Every type, in alphabetical order.
  public static readonly string[] All = List.SelectMany(x => x.Split('|').Skip(1)).Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
  public static string Real(string t) { return All.FirstOrDefault(x => x.Equals((t ?? "").Trim(), StringComparison.OrdinalIgnoreCase)); }
  /// What each type adds up when two songs are compared. The ones that aren't here have nothing to measure, so the higher song wins.
  static readonly Dictionary<string,int[]> Counts = new Dictionary<string,int[]>{{"Agility",new[]{6}},{"Armor Class",new[]{1}},{"Attack",new[]{2}},{"Charisma",new[]{10}},{"Dexterity",new[]{5}},{"Health Regen",new[]{0,100}},{"Mana Regen",new[]{15}},{"Movement speed",new[]{3}},{"Resists",new[]{46,47,48,49,50}},{"Resist Cold",new[]{47}},{"Resist Disease",new[]{49}},{"Resist Fire",new[]{46}},{"Resist Magic",new[]{50}},{"Resist Poison",new[]{48}},{"Rune",new[]{55}},{"Strength",new[]{4}},{"Statistic Buffs",new[]{4,5,6,7}},{"Int and wisdom",new[]{8,9}},{"Endurance",new[]{189}},{"Amplification",new[]{118}}};
  /// Utility songs all do something different, so they go in this order.
  static readonly string[] Useful = {"Song of Sustenance","Tarew's Aquatic Ayre","Shauri's Sonorous Clouding","Alenia's Disenchanting Melody","Melanie's Mellifluous Motion"};
  /// A song nobody has sorted counts as whatever it raises.
  static string[] Guess(Spell s) { Func<int,bool> up = a => s.E.Any(e => e.Spa == a && e.Base > 0), dn = a => s.E.Any(e => e.Spa == a && e.Base < 0); var o = new List<string>(); if (!s.Good) { if (s.Has(23)) o.Add("Fear"); else { if (up(334) || dn(334)) o.Add("Area damage over time"); if (s.E.Any(e => e.Spa == 11 && e.Base > 0 && e.Base < 100)) o.Add("Slow"); if (dn(3)) o.Add("Snare"); if (dn(15)) o.Add("Mana Drain"); } return o.ToArray(); }
    if (s.E.Any(e => e.Spa == 98 && e.Base > 100) || up(119)) o.Add("Overhaste"); if (s.E.Any(e => e.Spa == 11 && e.Base > 100)) o.Add(s.Target == 6 ? "Self Haste" : "Group Haste"); if (up(118)) o.Add("Amplification"); if (up(124)) o.Add("Spell Focus"); if (up(85)) o.Add("Weapon Proc"); if (s.Has(12)) o.Add("Invisibility"); else if (s.Has(13)) o.Add("See Invis"); if (s.Has(57)) o.Add("Levitate"); if (dn(59)) o.Add("Damage Shield");
    foreach (var c in Counts) if (c.Key != "Resists" && c.Key != "Statistic Buffs" && c.Key != "Amplification" && c.Value.Any(up)) o.Add(c.Key); if (Counts["Resists"].Count(up) > 1) o.Add("Resists"); if (Counts["Statistic Buffs"].Count(up) > 1) o.Add("Statistic Buffs"); return o.Distinct().ToArray(); }
  public static string[] Of(Spell s) { string[] t; return By.TryGetValue(s.Name, out t) ? t : Guess(s); }
  /// How good a song is at one type. 0 means it isn't one.
  public static double Worth(Builder b, string t, Spell s) { if (Array.IndexOf(Of(s), t) < 0) return 0; Func<int,double> v = a => s.E.Where(e => e.Spa == a && e.Base > 0).Sum(e => (double)(s.Good ? b.Up(s, e) : b.Val(e))); double x = 0; int[] c;
    switch (t) { case "Group Haste": case "Self Haste": x = s.E.Where(e => e.Spa == 11 && e.Base > 100).Select(e => b.Up(s, e) - 100.0).DefaultIfEmpty(0).Max(); break; case "Overhaste": x = v(119) + s.E.Where(e => e.Spa == 98 && e.Base > 100).Sum(e => b.Val(e) - 100.0); break; case "Slow": x = s.E.Where(e => e.Spa == 11 && e.Base > 0 && e.Base < 100).Sum(e => 100.0 - b.Val(e)); break;
      case "Snare": x = s.E.Where(e => e.Spa == 3 && e.Base < 0).Sum(e => (double)Math.Abs(b.Val(e))); break; case "Area damage over time": x = s.E.Where(e => e.Spa == 334).Sum(e => (double)Math.Abs(b.Val(e))); break; case "Damage Shield": x = s.E.Where(e => e.Spa == 59).Sum(e => (double)Math.Abs(b.Val(e))); break;
      case "Utility": int u = Array.IndexOf(Useful, s.Name); x = u < 0 ? .5 : Useful.Length - u; break; default: if (Counts.TryGetValue(t, out c)) x = c.Sum(v); break; }
    return Math.Max(x, .01); }
}
public partial class Builder {
  /// The best song of one type, leaving out any that won't stack with the ones already picked.
  Spell BestSong(string t, List<Spell> have) { return Usable.Where(s => AuraOk(s) && !have.Any(x => x == s || Clash(x, s) || x.Good && s.Good && x.Has(11) && s.Has(11) && x.E.Any(e => e.Spa == 11 && e.Base > 100) && s.E.Any(e => e.Spa == 11 && e.Base > 100))).Select(s => new { s, w = SongSort.Worth(this, t, s) }).Where(x => x.w > 0).OrderByDescending(x => x.w).ThenByDescending(x => x.s.Lv[7]).Select(x => x.s).FirstOrDefault(); }
  /// The songs for gems 9 to 14 from their types. The first gem picks first, and a second type is used when nothing fits the first.
  public Spell[] TypeSongs(string[] one, string[] two) { string[] w; return TypeSongs(one, two, out w); }
  public Spell[] TypeSongs(string[] one, string[] two, out string[] why) { var o = new Spell[6]; why = new string[6]; var have = new List<Spell>(); for (int i = 0; i < 6; i++) { if (one[i] == null) continue; var s = BestSong(one[i], have); why[i] = one[i]; if (s == null && two[i] != null) { s = BestSong(two[i], have); why[i] = two[i]; } if (s == null) { why[i] = null; continue; } o[i] = s; have.Add(s); } return o; }
  public bool Sings(Spell s) { return CanSing(s); }
  /// The best older version of a song this build is too low for, or null.
  public Spell LowerSong(Spell t, ICollection<string> used) { return Book.Values.Where(c => CanSing(c) && !used.Contains(c.Name) && SameLine(c, t)).OrderByDescending(c => c.Lv[7]).FirstOrDefault(); }
}
}
