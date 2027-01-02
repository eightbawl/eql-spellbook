using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions;
namespace EqlSets {
public class Eff { public int Slot, Spa, Base, Base2, Calc, Max; public bool Zero; } // Zero: the file has 0 and it only grows with level. Base is 1 so it still counts as a gain
public class Spell {
  public int Id; public string Name; public int Cast, Recast, DurF, DurCap, Mana, Target; public int Cat, Sub, Res, ResT, Group, Kind, Line, Stk; /* Line: the game's number for the spell line. Stk: its group in the game's stacking list. ResT: which resist it checks. Group and Kind number the game's Category and Subcategory */ public bool Good, Disc; // Disc: a discipline or poison you activate, not a spell for a gem
  public int[] Lv = new int[16]; public List<Eff> E = new List<Eff>();
  public int Icon { get { return Cat; } } // the same number picks the icon in the game's Spells01.tga, Spells02.tga...
  public int MinAny { get { return Lv.Min(); } }
  public bool Has(params int[] spa) { return E.Any(e => spa.Contains(e.Spa)); }
  public Eff Get(int spa) { return E.FirstOrDefault(e => e.Spa == spa); }
  public int LevelFor(int[] cls) { return cls.Min(c => Lv[c]); }
}
/// The player's own rules. Every value here is what the setup questions will fill in.
public class Rules {
  public string Me = ""; public int Lo; // whose loadout these rules are for right now; not saved
  public int MaxLevel = 55, Gems = 14, BardAuraGems = 6;
  public int HealGem = 4, Heal2Gem = 0; public bool HealHot = false, Heal2Hot = true; // Hot: heal over time instead of a regular heal
  public int ResistGem = 6, SlowGem = 7, SingleGem = 12;
  public bool TapFirst = true, HealWithTap = true, Pets = true, Singles = true;
  public Dictionary<string,int> Fixed = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase){{"Avatar",14}};
  /// Where each set button goes: hotbar, page, slot. Only empty slots are ever used.
  public Dictionary<string,int[]> Buttons = new Dictionary<string,int[]>(); public bool AskedButtons = false;
  // the player's own names for the sets, and names used before so old sets can be renamed
  public static readonly string[] Keys = {"BATTLE","BUFF","PERM","PET","GATE","INVIS","IVU","IV2U","SOW","SPELLBOOK"}; // SPELLBOOK is a button only, not a spell set
  public Dictionary<string,string> SetName = new Dictionary<string,string>(); public List<string> OldNames = new List<string>(); public bool AskedNames = false, InUse = false; // InUse: these rules were saved before, so sets may exist under these names
  /// A set's name before the player picks one. The SYNC button was called SPELLBOOK up to version 0.40.
  public static string Default(string key) { return key == "SPELLBOOK" ? "SYNC" : key; }
  public string NameOf(string key) { string v; return SetName.TryGetValue(key, out v) ? v : Default(key); }
  public IEnumerable<string> Before(string key) { return new[]{"SPELLBOOK SPELLBOOK"}.Concat(OldNames).Where(x => x.StartsWith(key + " ")).Select(x => x.Substring(key.Length + 1)).Where(x => !x.Equals(NameOf(key), StringComparison.OrdinalIgnoreCase) && !Keys.Any(k => k != key && NameOf(k).Equals(x, StringComparison.OrdinalIgnoreCase))).Reverse(); }
  /// The name this set has in a loadout right now: the current name, that name plus an S, or a name it had before.
  public string Find(string key, IEnumerable<string> names) { var n = NameOf(key); var l = names.ToList(); Func<string,string> f = w => l.FirstOrDefault(x => x.Equals(w, StringComparison.OrdinalIgnoreCase)); return f(n) ?? (Keys.Any(k => k != key && NameOf(k).Equals(n + "S", StringComparison.OrdinalIgnoreCase)) ? null : f(n + "S")) ?? Before(key).Select(x => f(x) ?? f(x + "S")).FirstOrDefault(x => x != null); }
  public bool IsOld(string key, string name) { var n = NameOf(key); return !name.Equals(n, StringComparison.OrdinalIgnoreCase) && !name.Equals(n + "S", StringComparison.OrdinalIgnoreCase); }
  /// The same idea for the other sets: AlwaysIn["BUFF"]["Regrowth"] = 12.
  public Dictionary<string,Dictionary<string,int>> AlwaysIn = new Dictionary<string,Dictionary<string,int>>();
  public Dictionary<string,int> AlwaysFor(string set) { if (set == "BATTLE") return Fixed; Dictionary<string,int> d; if (!AlwaysIn.TryGetValue(set, out d)) AlwaysIn[set] = d = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase); return d; }
  // ---- what kind of spell goes in each gem ----
  /// The player's pick for each gem: Kinds["BATTLE"][4] = "heal". A gem that isn't listed is left to the program, and "empty" keeps it blank.
  public Dictionary<string,Dictionary<int,string>> Kinds = null;
  /// A second kind for a gem, used when a loadout has no spell of the first kind: Kinds2["BATTLE"][4] = "hot".
  public Dictionary<string,Dictionary<int,string>> Kinds2 = new Dictionary<string,Dictionary<int,string>>();
  public string Second(string set, int gem) { Dictionary<int,string> d; string v, one; return Kinds2.TryGetValue(set, out d) && d.TryGetValue(gem, out v) && KindsFor(set).TryGetValue(gem, out one) && one != "empty" && one != v ? v : null; }
  public static readonly string[] KindSets = {"BATTLE"}; // Buff picks were taken out in 0.81, and song types in 0.90
  /// The song sets on the Songs by Gem page. Each has a title, and either a type or a song of the player's own for each of gems 9 to 14.
  public class Quad { public int Id; public string Name; /* Macro: it gets its own spell set, macro and button on every bard loadout */ public bool Macro; /* ByType: the program picks a song for each type. Otherwise they're the player's own picks. Both are kept. */ public bool ByType = true; public string[] Songs = new string[6], Kind = new string[6], Kind2 = new string[6]; public bool Any { get { return (ByType ? Kind : Songs).Any(x => x != null); } } }
  public List<Quad> Quads = NewQuads(4); public const int QuadName = 12; public static List<Quad> NewQuads(int n) { return Enumerable.Range(1, n).Select(i => new Quad { Id = i, Name = "Songs " + i }).ToList(); } public Quad QuadOf(int id) { return Quads.FirstOrDefault(q => q.Id == id); }
  /// A title anyone can use: no line breaks or bars, not too long, never blank.
  public static string Title(string v, int n) { v = new string((v ?? "").Where(c => c >= 32 && c != '|').ToArray()).Trim(); if (v.Length > QuadName) v = v.Substring(0, QuadName).Trim(); return v == "" ? "Songs " + n : v; }
  public static string[] KindList(string set) { return set == "SONGS" ? new[]{"aedot","haste","ghaste","overhaste","multi","str","dex","agi","wits","ac","attack","procs","resists","magic","disease","poison","fire","cold","regen","mana","ds","rune","singing","slow","snare","speed"} : set == "BUFF" ? new[]{"hp","ac","str","sta","dex","agi","multi","wits","cha","haste","regen","mana","ds","rune","fire","cold","poison","disease","magic"} : new[]{"tapnuke","tap","nuke","instant","ae","dot","heal","hot","groupheal","cure","resist","slow","stun","mez","root","snare","lull","fd","evac","haste","regen","mana","ds","rune","longcd","pet","petbuff","petheal"}; }
  /// A pick from the game's own categories: "g25.38" is Direct Damage, Fire, and "g25.0" is any Direct Damage.
  public static bool IsKind(string set, string k) { return KindList(set).Contains(k) || set == "BATTLE" && Sorts.IsKind(k); }
  /// Spells the player used in place of the program's pick, newest last: "BUFF:Regrowth>Natureskin".
  public static List<string> Taught { get { return Teacher == null ? None : Teacher(); } } public static Func<List<string>> Teacher; static readonly List<string> None = new List<string>();
  /// Rules saved before 0.51 only had gems for heals, resist, slow and gem 1, so those become the picks.
  public Dictionary<int,string> KindsFor(string set) { Dictionary<int,string> d; if (Kinds != null) return Kinds.TryGetValue(set, out d) ? d : new Dictionary<int,string>(); d = new Dictionary<int,string>(); if (set != "BATTLE") return d;
    if (HealGem > 0) d[HealGem] = HealHot ? "hot" : "heal"; if (Heal2Gem > 0 && !d.ContainsKey(Heal2Gem)) d[Heal2Gem] = Heal2Hot ? "hot" : "heal"; if (ResistGem > 0 && !d.ContainsKey(ResistGem)) d[ResistGem] = "resist"; if (SlowGem > 0 && !d.ContainsKey(SlowGem)) d[SlowGem] = "slow"; if (!d.ContainsKey(1)) d[1] = TapFirst ? "tap" : "nuke"; return d; }
  /// Saves the picks, and fills in the older answers from them so an older copy of the program still makes sense of the file.
  public void SetKinds(Dictionary<string,Dictionary<int,string>> k) { Kinds = k; var b = KindsFor("BATTLE"); var h = b.Where(x => x.Value == "heal" || x.Value == "hot").OrderBy(x => x.Key).ToList(); HealGem = h.Count > 0 ? h[0].Key : 0; HealHot = h.Count > 0 && h[0].Value == "hot"; Heal2Gem = h.Count > 1 ? h[1].Key : 0; Heal2Hot = h.Count < 2 || h[1].Value == "hot"; Func<string,int> at = v => b.Where(x => x.Value == v).Select(x => x.Key).OrderBy(x => x).FirstOrDefault(); ResistGem = at("resist"); SlowGem = at("slow"); string one; TapFirst = !b.TryGetValue(1, out one) || one != "nuke"; }
  public void Ban(string spell) { if (!Never.Contains(spell, StringComparer.OrdinalIgnoreCase)) Never.Add(spell); Fixed.Remove(spell); foreach (var d in AlwaysIn.Values) d.Remove(spell); Songs.RemoveAll(x => x.Equals(spell, StringComparison.OrdinalIgnoreCase)); foreach (var q in Quads) for (int i = 0; i < 6; i++) if (q.Songs[i] != null && q.Songs[i].Equals(spell, StringComparison.OrdinalIgnoreCase)) q.Songs[i] = null; }
  // a star at the end blocks every spell that starts that way
  public List<string> Never = new List<string>{"Terror of*","Slug's Healing","Cannibalize*","Breath of the Dead"};
  public List<string> Songs = new List<string>{"Denon's Disruptive Discord","McVaxius' Rousing Rondo","Selo's Chords of Cessation","Psalm of Purity","Chords of Dissonance","Amplification"};
  // things exaltations already do, so no permanent buff is needed for them
  public bool HasSeeInvis = true, HasBreath = true, HasLev = true, HasSight = true;
  /// The other effects the player's exaltations or activated items give. The four above keep their own switches.
  public readonly HashSet<string> Extra = new HashSet<string>(), OwnOff = new HashSet<string>(); // OwnOff: ticks the player took off by hand, which SYNC never puts back
  public bool Owns(string e) { return e == "See invisible" ? HasSeeInvis : e == "Water breathing" ? HasBreath : e == "Levitate" ? HasLev : e == "Night vision" ? HasSight : Extra.Contains(e); }
  public void SetOwn(string e, bool on) { if (e == "See invisible") HasSeeInvis = on; else if (e == "Water breathing") HasBreath = on; else if (e == "Levitate") HasLev = on; else if (e == "Night vision") HasSight = on; else if (on) Extra.Add(e); else Extra.Remove(e); }
  // winner > loser : the winner replaces the loser
  public List<string> Beats = new List<string>{"Force of Nature > Nature's Precision","Force of Nature > Call of Earth","Force of Nature > Firefist"};
  /// What the log has shown about buffs replacing each other, for the character on screen.
  public static List<string> Learned = new List<string>(); static readonly string[] Starter = {"Force of Nature > Nature's Precision","Force of Nature > Call of Earth","Force of Nature > Firefist"};
  public IEnumerable<string> AllBeats { get { return Beats.Concat(Learned); } }
  /// The answers a new player starts with: nothing is assumed about their items or tastes.
  public static Rules Blank() { var r = new Rules(); r.Never.Clear(); r.Beats.Clear(); r.Fixed.Clear(); r.Quads = NewQuads(2); r.HasSeeInvis = r.HasBreath = r.HasLev = r.HasSight = false; return r; }
  public static readonly string[] ShamanBeats = {"Rage","Fury","Frenzy","Voice of the Berserker","Resistant Skin"};
  /// This character has an alias, so SYNC can't ask for one name.
  public bool Al;
  /// Why a name can't be used, or null if it's fine.
  public static string Problem(string n) { if (n.Trim() == "") return "is blank"; if (n.Length > 12) return "is too long. Keep it to 12 characters"; if (!char.IsLetter(n[0]) || n[0] > 127) return "has to start with a letter"; if (!n.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == ' '))) return "can only use letters, numbers and spaces"; return n != n.Trim() ? "has a space at the end" : null; }
  static string B(bool b) { return b ? "yes" : "no"; }
  public string[] ToLines() { var l = new List<string>{"EQL Spell Set Builder rules","heal gem="+HealGem,"heal type="+(HealHot?"over time":"regular"),"second heal gem="+Heal2Gem,"second heal type="+(Heal2Hot?"over time":"regular"),"resist gem="+ResistGem,"slow gem="+SlowGem,"single gem="+SingleGem,"bard aura gems="+BardAuraGems,"tap first="+B(TapFirst),"heal with tap="+B(HealWithTap),"pets="+B(Pets),"singles="+B(Singles),"has see invisible="+B(HasSeeInvis),"has breathing="+B(HasBreath),"has levitate="+B(HasLev),"has night sight="+B(HasSight),"asked buttons2="+B(AskedButtons),"asked names="+B(AskedNames)};
    foreach (var q in Kinds2) foreach (var x in q.Value) l.Add("gem kind 2=" + q.Key + " " + x.Key + " " + x.Value);
    foreach (var n in SetName) l.Add("name=" + n.Key + " " + n.Value); foreach (var n in OldNames) l.Add("old name=" + n);
    foreach (var b in Buttons) l.Add("button=" + b.Key + " " + b.Value[0] + " " + b.Value[1] + " " + b.Value[2]);
    if (Kinds != null) { l.Add("gem kinds=yes"); foreach (var s in Kinds) foreach (var g in s.Value.OrderBy(x => x.Key)) l.Add("gem kind=" + s.Key + " " + g.Key + " " + g.Value); }
    foreach (var f in Fixed) l.Add("always=" + f.Value + " " + f.Key); foreach (var d in AlwaysIn) foreach (var f in d.Value) l.Add("always in=" + d.Key + " " + f.Value + " " + f.Key); foreach (var n in Never) l.Add("never=" + n); foreach (var n in Songs) l.Add("song=" + n); l.Add("song sets=" + string.Join(" ", Quads.Select(q => q.Id.ToString()).ToArray())); foreach (var q in Quads) { l.Add("songs " + q.Id + "=" + q.Name + "|" + string.Join(";", q.Songs.Select(x => x ?? "").ToArray())); if (q.Kind.Any(x => x != null)) l.Add("song types " + q.Id + "=" + string.Join(";", q.Kind.Select((x, i) => (x ?? "") + (x != null && q.Kind2[i] != null ? "," + q.Kind2[i] : "")).ToArray())); } if (Quads.Any(q => q.ByType)) l.Add("song sets by type=" + string.Join(" ", Quads.Where(q => q.ByType).Select(q => q.Id.ToString()).ToArray())); if (Quads.Any(q => q.Macro)) l.Add("song macros=" + string.Join(" ", Quads.Where(q => q.Macro).Select(q => q.Id.ToString()).ToArray())); foreach (var n in Beats) l.Add("beats=" + n); foreach (var n in Extra.OrderBy(x => x)) l.Add("owned=" + n); foreach (var n in OwnOff.OrderBy(x => x)) l.Add("not owned=" + n); l.Add("own beats=yes"); return l.ToArray(); }
  /// The song sets. Files from before 1.0.3 always had four, and every song in them was the player's own.
  void ReadQuads(string[] lines) { Func<string,string> at = k => { var l = lines.FirstOrDefault(x => x.StartsWith(k + "=")); return l == null ? null : l.Substring(k.Length + 1).Trim(); }; Func<string,List<int>> ids = k => (at(k) ?? "").Split(' ').Select(x => { int n; return int.TryParse(x, out n) ? n : 0; }).Where(n => n > 0 && n < 1000).Distinct().ToList();
    bool had = at("song sets") != null; var all = had ? ids("song sets") : Enumerable.Range(1, 4).ToList(); var types = ids("song sets by type"); Quads = new List<Quad>(); foreach (var id in all) { var q = new Quad { Id = id, Name = "Songs " + id }; var v = at("songs " + id) ?? ""; int bar = v.LastIndexOf('|'); if (bar >= 0) { q.Name = Title(v.Substring(0, bar), id); var s = v.Substring(bar + 1).Split(';'); for (int i = 0; i < 6 && i < s.Length; i++) q.Songs[i] = s[i].Trim() == "" ? null : s[i].Trim(); }
      var t = (at("song types " + id) ?? "").Split(';'); for (int i = 0; i < 6 && i < t.Length; i++) { var two = t[i].Split(','); q.Kind[i] = SongSort.Real(two[0]); if (q.Kind[i] != null && two.Length > 1 && two[1].Trim() != two[0].Trim()) q.Kind2[i] = SongSort.Real(two[1]); } q.ByType = had ? types.Contains(id) : q.Songs.All(x => x == null); Quads.Add(q); } }
  public static Rules From(string[] lines) { if (lines.Length == 0 || !lines[0].StartsWith("EQL Spell Set Builder rules")) throw new Exception("That isn't a settings file from this program.");
    var r = new Rules { InUse = true }; r.Fixed.Clear(); r.Never.Clear(); r.Songs.Clear(); r.Beats.Clear();
    r.ReadQuads(lines); foreach (var l in lines.Skip(1)) { int q = l.IndexOf('='); if (q < 0) continue; string k = l.Substring(0, q), v = l.Substring(q + 1).Trim(); if (v == "") continue; bool y = v == "yes"; int n; int.TryParse(v, out n); Func<int,int> g = d => n >= 0 && n <= 14 ? n : d;
      switch (k) { case "heal gem": r.HealGem = g(4); break; case "heal type": r.HealHot = v == "over time"; break; case "second heal gem": r.Heal2Gem = g(0); break; case "second heal type": r.Heal2Hot = v == "over time"; break; case "resist gem": r.ResistGem = g(6); break; case "slow gem": r.SlowGem = g(7); break; case "single gem": r.SingleGem = Math.Max(1, g(12)); break; case "bard aura gems": r.BardAuraGems = Math.Min(6, g(6)); break; case "tap first": r.TapFirst = y; break; case "heal with tap": r.HealWithTap = y; break; case "pets": r.Pets = y; break; case "singles": r.Singles = y; break; case "has see invisible": r.HasSeeInvis = y; break; case "has breathing": r.HasBreath = y; break; case "has levitate": r.HasLev = y; break; case "has night sight": r.HasSight = y; break;
        case "gem kinds": if (y && r.Kinds == null) r.Kinds = new Dictionary<string,Dictionary<int,string>>(); break;
        case "gem kind": var gk = v.Split(' '); int kg; if (gk.Length == 3 && KindSets.Contains(gk[0]) && int.TryParse(gk[1], out kg) && kg >= (gk[0] == "SONGS" ? 9 : 1) && kg <= 14 && (gk[2] == "empty" || IsKind(gk[0], gk[2]))) { if (r.Kinds == null) r.Kinds = new Dictionary<string,Dictionary<int,string>>(); if (!r.Kinds.ContainsKey(gk[0])) r.Kinds[gk[0]] = new Dictionary<int,string>(); r.Kinds[gk[0]][kg] = gk[2]; } break;
        case "gem kind 2": var g2 = v.Split(' '); int k2; if (g2.Length == 3 && KindSets.Contains(g2[0]) && int.TryParse(g2[1], out k2) && k2 >= (g2[0] == "SONGS" ? 9 : 1) && k2 <= 14 && IsKind(g2[0], g2[2])) { if (!r.Kinds2.ContainsKey(g2[0])) r.Kinds2[g2[0]] = new Dictionary<int,string>(); r.Kinds2[g2[0]][k2] = g2[2]; } break;
        case "asked names": r.AskedNames = y; break; case "old name": r.OldNames.Add(v); break; case "name": int s1 = v.IndexOf(' '); if (s1 > 0 && Keys.Contains(v.Substring(0, s1)) && Problem(v.Substring(s1 + 1)) == null) r.SetName[v.Substring(0, s1)] = v.Substring(s1 + 1); break;
        case "asked buttons2": r.AskedButtons = y; break;
        case "button": var w = v.Split(' '); int b1, b2, b3; if (w.Length == 4 && int.TryParse(w[1], out b1) && int.TryParse(w[2], out b2) && int.TryParse(w[3], out b3) && b1 >= 1 && b1 <= 11 && b2 >= 1 && b2 <= 10 && b3 >= 1 && b3 <= 12 && !r.Buttons.Any(u => u.Key != w[0] && u.Value[0] == b1 && u.Value[1] == b2 && u.Value[2] == b3)) r.Buttons[w[0]] = new[]{b1, b2, b3}; break;
        case "always": int sp = v.IndexOf(' '), gm; if (sp > 0 && int.TryParse(v.Substring(0, sp), out gm) && gm >= 1 && gm <= 14) r.Fixed[v.Substring(sp + 1).Trim()] = gm; break; case "never": r.Never.Add(v == "Cannibalize" || v == "Terror of" ? v + "*" : v); break; case "always in": var ai = v.Split(new[]{' '}, 3); int ag; if (ai.Length == 3 && (ai[0] == "BUFF" || ai[0] == "PERM" || ai[0] == "PET") && int.TryParse(ai[1], out ag) && ag >= 1 && ag <= 14) r.AlwaysFor(ai[0])[ai[2].Trim()] = ag; break; case "song": r.Songs.Add(v); break; case "song macros": foreach (var sm in v.Split(' ')) { int si; if (int.TryParse(sm, out si) && r.QuadOf(si) != null) r.QuadOf(si).Macro = true; } break; case "beats": r.Beats.Add(v); break; case "owned": r.Extra.Add(v); break; case "not owned": r.OwnOff.Add(v); break; } }
    if (!lines.Contains("own beats=yes")) r.Beats.RemoveAll(x => Starter.Contains(x)); // these used to be filled in for everyone. The log teaches them now
    return r; }
}
public class Pick { public Spell S; public string Why = ""; public string Letter = ""; public bool New; }
public class SetList { public string Name; public Pick[] G = new Pick[14]; }

public static class Data {
  public static readonly string[] Code = "WAR CLR PAL RNG SHD DRU MNK BRD ROG SHM NEC WIZ MAG ENC BST BER".Split(' ');
  public static readonly string[] ClassName = {"Warrior","Cleric","Paladin","Ranger","Shadow Knight","Druid","Monk","Bard","Rogue","Shaman","Necromancer","Wizard","Magician","Enchanter","Beastlord","Berserker"};
  public static readonly string[] Races = {"Barbarian","Dark Elf","Dwarf","Erudite","Froglok","Gnome","Half Elf","Halfling","High Elf","Human","Iksar","Kerran","Ogre","Troll","Wood Elf"};
  public static readonly Encoding L1 = Encoding.GetEncoding(28591);
  static int I(string s) { int v; return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
  static StreamReader Open(string p) { return new StreamReader(new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20), L1); }
  public static List<Spell> LoadSpells(string file) {
    var r = new List<Spell>(); var sort = new Dictionary<string,int[]>(StringComparer.OrdinalIgnoreCase); Sorts.Load(Path.Combine(Path.GetDirectoryName(file), "dbstr_us.txt")); Lines.Load(Path.Combine(Path.Combine(Path.GetDirectoryName(file), "Resources"), "SpellStackingGroups.txt"));
    using (var sr = Open(file)) { string l; while ((l = sr.ReadLine()) != null) {
      var f = l.Split('^'); if (f.Length <= 60) continue; int gr = 0, kd = 0; if (f.Length > 88) { int.TryParse(f[87], out gr); int.TryParse(f[88], out kd); if (gr > 0 && kd > 0 && !sort.ContainsKey(f[1])) sort[f[1]] = new[]{gr, kd}; }
      var s = new Spell { Id = I(f[0]), Name = f[1], Cast = I(f[8]), Recast = I(f[10]), DurF = I(f[11]), DurCap = I(f[12]), Mana = I(f[14]), Good = f[28] != "0", Target = I(f[30]) };
      bool any = false; for (int i = 0; i < 16; i++) { int v = I(f[36 + i]); s.Lv[i] = v == 0 || v >= 254 ? 255 : v; if (s.Lv[i] < 255) any = true; }
      if (!any) continue; int.TryParse(f[76], out s.Cat); int.TryParse(f[77], out s.Sub); int.TryParse(f[79], out s.Res); s.Disc = (f.Length > 99 && f[99] == "1") || (s.Mana == 0 && s.Lv[8] < 255 && s.Lv.Count(x => x < 255) == 1);
      foreach (var x in f[f.Length - 1].Split('$')) { var q = x.Split('|'); if (q.Length < 6) continue; var e = new Eff { Slot = I(q[0]), Spa = I(q[1]), Base = I(q[2]), Base2 = I(q[3]), Calc = I(q[4]), Max = I(q[5]) }; if (e.Spa == 254 || (e.Spa == 10 && e.Base == 0)) continue; if (e.Base == 0 && e.Spa == 0 && e.Calc > 100 && e.Max > 0 && s.Good) { e.Base = 1; e.Zero = true; } s.E.Add(e); }
      s.Group = gr; s.Kind = kd; int.TryParse(f[29], out s.ResT); if (f.Length > 167) int.TryParse(f[166], out s.Line); Lines.Mark(s); r.Add(s);
    } }
    // some copies of a spell have no category. Those use the first copy that does
    foreach (var s in r) { int[] k; if ((s.Group <= 0 || s.Kind <= 0) && sort.TryGetValue(s.Name, out k)) { s.Group = k[0]; s.Kind = k[1]; } }
    return r;
  }
  /// Match the player's exported spellbook to the game's spell file by name.
  public static Dictionary<string,Spell> Index(List<Spell> all) {
    var by = new Dictionary<string,Spell>(StringComparer.OrdinalIgnoreCase);
    foreach (var s in all) { Spell o; if (!by.TryGetValue(s.Name, out o)) by[s.Name] = s; else { bool a = s.MinAny <= 70, b = o.MinAny <= 70; if ((a && !b) || (a == b && s.Id < o.Id)) by[s.Name] = s; } }
    Builder.Every = by; Lines.Forget(); return by; }
  public static Dictionary<string,Spell> LoadBook(string file, List<Spell> all, out int missed) { var by = Index(all);
    var r = new Dictionary<string,Spell>(StringComparer.OrdinalIgnoreCase); missed = 0;
    using (var sr = Open(file)) { string l; while ((l = sr.ReadLine()) != null) { var q = l.TrimEnd().Split('\t'); if (q.Length < 2) continue; Spell s; if (by.TryGetValue(q[1], out s)) r[s.Name] = s; else missed++; } }
    return r;
  }
  static readonly string[] Rom = {"","I","II","III","IV","V","VI","VII","VIII","IX","X","XI"};
  /// The log shows upgrades ("...new item: Sunstrike X"), casts ("You begin casting Sunstrike X.") and new spells being scribed.
  static readonly System.Text.RegularExpressions.Regex Lv = new System.Text.RegularExpressions.Regex(@"^(?:have (gained)|(LOST)) (a|\d+) levels?! (?:Welcome to|You are now) level (\d+)!\s*$");
  /// "You have gained a level! Welcome to level 19!" gives {18, 19}.
  public static int[] LevelLine(string l, int b) { if (string.CompareOrdinal(l, b, "have gained ", 0, 12) != 0 && string.CompareOrdinal(l, b, "LOST ", 0, 5) != 0) return null; var m = Lv.Match(l.Substring(b)); if (!m.Success) return null; int by = m.Groups[3].Value == "a" ? 1 : int.Parse(m.Groups[3].Value), to = int.Parse(m.Groups[4].Value); return new[]{m.Groups[1].Success ? to - by : to + by, to}; }
  static readonly Dictionary<string,Twins> twins = new Dictionary<string,Twins>(StringComparer.OrdinalIgnoreCase); // kept between looks, since each look only reads what's new
  public static void ScanLog(string file, Dictionary<string,Spell> book, Dictionary<string,int> rank, int maxLevel, ref long pos, Action<int> progress, HashSet<string> learned = null, List<int[]> levels = null) { long seen0 = pos; Twins tw; lock (twins) if (pos == 0 || !twins.TryGetValue(file, out tw)) twins[file] = tw = new Twins();
    using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20)) {
      if (pos > fs.Length) pos = 0; pos = Math.Max(0, pos - 2000); fs.Seek(pos, SeekOrigin.Begin); long total = fs.Length, len = Math.Max(1, total - pos), n = 0;
      using (var sr = new StreamReader(fs, L1, false, 1 << 20)) { string l; int last = -1;
        while ((l = sr.ReadLine()) != null) { n += l.Length + 2;
          int pc = (int)(n * 100 / len); if (pc != last && progress != null) { last = pc; progress(Math.Min(100, pc)); }
          if (l.Length > 47 && l[27] == 'O' && string.CompareOrdinal(l, 27, "Outputfile Complete: ", 0, 21) == 0 && l.IndexOf("_LO", 48 > l.Length ? l.Length : 48, StringComparison.Ordinal) > 0) tw.Moved(l.Substring(48)); else if (l.Length > 46 && l[27] == 'W' && string.CompareOrdinal(l, 27, "Welcome to EverQuest", 0, 20) == 0) tw.Moved("");
          int b = l.IndexOf("] You ", StringComparison.Ordinal); if (b < 0) continue; b += 6; string x = null; bool mem = false, scr = false;
          var u = LevelLine(l, b); if (u != null) { tw.Level(u[1]); if (levels != null && pos + n > seen0) levels.Add(u); continue; }
          if (string.CompareOrdinal(l, b, "forget ", 0, 7) == 0) { tw.Out(l.Substring(b + 7).TrimEnd().TrimEnd('.')); continue; }
          if (string.CompareOrdinal(l, b, "begin casting ", 0, 14) == 0) x = l.Substring(b + 14);
          else if (string.CompareOrdinal(l, b, "begin singing ", 0, 14) == 0) x = l.Substring(b + 14);
          else if (string.CompareOrdinal(l, b, "have finished memorizing ", 0, 25) == 0) { x = l.Substring(b + 25); mem = true; tw.In(x.TrimEnd().TrimEnd('.')); }
          else if (string.CompareOrdinal(l, b, "have successfully merged two items together to create a new item: ", 0, 66) == 0) x = l.Substring(b + 66);
          else if (string.CompareOrdinal(l, b, "have finished scribing ", 0, 23) == 0) { x = l.Substring(b + 23); scr = true; }
          if (x == null) continue; x = x.TrimEnd().TrimEnd('.'); Spell s; int rk = 0;
          if (!book.TryGetValue(x, out s)) { int sp = x.LastIndexOf(' '); if (sp < 0) continue; rk = Array.IndexOf(Rom, x.Substring(sp + 1)); if (rk < 1 || !book.TryGetValue(x.Substring(0, sp), out s)) continue; }
          else if (!mem && !scr) { int sp = x.LastIndexOf(' '), r1 = sp < 0 ? 0 : Array.IndexOf(Rom, x.Substring(sp + 1)); Spell s1; if (r1 > 0 && book.TryGetValue(x.Substring(0, sp), out s1)) { int w = tw.Pick(s.Name, s.MinAny, s1.Name); if (w == 0) continue; if (w == 2) { s = s1; rk = r1; } } }
          if (scr) { if (learned != null) learned.Add(s.Name); continue; }
          if (mem) rk = Math.Max(0, 2 * (s.MinAny - maxLevel)); // it went into a gem, so it must be upgraded at least this far
          if (mem && rk == 0) continue; // says nothing about its rank
          if (rk > 11) continue; int o; if (!rank.TryGetValue(s.Name, out o) || rk > o) rank[s.Name] = rk; }
      }
      pos = total;
    }
  }
}

public partial class Builder {
  public Rules R; public Dictionary<string,Spell> Book; public Dictionary<string,int> Rank; public int[] Cls; public int Level; public bool Pets;
  public bool Is(string c) { return Cls.Contains(Array.IndexOf(Data.Code, c)); }
  public int Rk(Spell s) { int r; return Rank.TryGetValue(s.Name, out r) ? r : 0; }
  public bool Known(Spell s) { return Rank.ContainsKey(s.Name); }
  public int NeedLevel(Spell s) { return s.LevelFor(Cls) - Math.Min(5, Rk(s) / 2); }
  /// The level the way the game shows it: 24 (21) when upgrades have brought it down.
  public string Lvl(Spell s) { int a = s.LevelFor(Cls), n = NeedLevel(s); return n < a ? a + " (" + n + ")" : a.ToString(); }
  public bool Can(Spell s) { return s.LevelFor(Cls) < 255 && NeedLevel(s) <= Level; }
  bool Banned(Spell s) { return R.Never.Any(n => n.EndsWith("*") ? s.Name.StartsWith(n.TrimEnd('*').TrimEnd(), StringComparison.OrdinalIgnoreCase) : Book.ContainsKey(n) ? s.Name.Equals(n, StringComparison.OrdinalIgnoreCase) : s.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase)); }
  /// Every spell in the game by name, for buffs that come from an item and not the spellbook.
  public static Dictionary<string,Spell> Every;
  public List<Spell> Usable;
  public void Prepare() { ranked = null; Usable = Book.Values.Where(s => Can(s) && !s.Disc && !Banned(s)).ToList(); }

  // ---- how strong is an effect at this level ----
  public int Val(Eff e) {
    int l = Level, b = Math.Abs(e.Base) - (e.Zero ? 1 : 0), v; 
    switch (e.Calc) { case 100: case 0: v = b; break; case 101: v = b + l / 2; break; case 102: v = b + l; break; case 103: v = b + 2 * l; break; case 104: v = b + 3 * l; break; case 105: v = b + 4 * l; break;
      case 109: v = b + l / 4; break; case 110: v = b + l / 6; break; case 111: v = b + 6 * Math.Max(0, l - 16); break; case 112: v = b + 8 * Math.Max(0, l - 24); break; case 113: v = b + 10 * Math.Max(0, l - 34); break; case 114: v = b + 15 * Math.Max(0, l - 44); break;
      case 119: v = b + l / 8; break; case 121: v = b + l / 3; break; case 124: v = b + Math.Max(0, l - 50); break; case 125: v = b + 2 * Math.Max(0, l - 50); break; case 139: v = b + Math.Max(0, l - 30) / 2; break; case 144: v = b + 10 * l; break;
      default: v = e.Calc > 0 && e.Calc < 100 ? b + l * e.Calc : b; break; }
    if (e.Max != 0) { int m = Math.Abs(e.Max); if (m >= b) v = Math.Min(v, m); else v = Math.Max(b - (v - b), m); }
    return v;
  }
  // ---- what upgrades add, for each rank. Read from the spell windows in the game ----
  /// Songs cost no mana. They have their own stacking, and their run speed doesn't go up with rank.
  public static bool IsSong(Spell s) { return s.Lv[7] < 255 && s.Mana == 0 && !s.Disc; }
  static int Rnd(double x) { return (int)Math.Floor(x + .5 - 1e-6); }
  /// An effect's strength with the player's rank counted. Slows, runes, debuffs and anything nobody has measured stay as they are.
  public int Up(Spell s, Eff e) { int v = Val(e), r = Rk(s); if (r == 0 || !s.Good) return v; bool plus = e.Base > 0;
    switch (e.Spa) { case 69: return plus ? Rnd(v * (1 + .10 * r)) : v; case 1: return plus ? Rnd(v * (1 + .03 * r)) : v; case 4: case 5: case 6: case 7: case 8: case 9: case 10: case 46: case 47: case 48: case 49: case 50: return plus ? Rnd(v * (1 + .02 * r)) : v;
      case 59: return e.Base < 0 ? Rnd(v * (1 + .02 * r)) : v; case 11: return e.Base > 100 ? v + r : v; case 3: return plus && !IsSong(s) ? v + r : v; case 0: case 100: case 79: return plus ? Rnd(v * (1 + .03 * r)) : v; } return v; }
  public int Ticks(Spell s) { int l = Level, d; switch (s.DurF) { case 0: return 0; case 1: d = (l + 1) / 2; break; case 2: d = (l + 1) / 2 + 5; break; case 3: d = l * 30; break; case 4: d = 50; break; case 5: d = 2; break; case 6: d = l / 2 + 2; break; case 7: d = l; break; case 8: d = l + 10; break; case 9: d = l * 2 + 10; break; case 10: d = l * 3 + 10; break; case 11: d = l * 30 + 90; break; case 50: return 99999; default: d = s.DurCap; break; } return s.DurCap > 0 ? Math.Min(d, s.DurCap) : d; }
  static readonly int[] Friend = {5,41,51,56,3}; static readonly int[] Stat = {4,5,6,7};
  bool Tap(Spell s) { return s.Target == 13 && s.DurF == 0 && s.E.Any(e => e.Spa == 0 && e.Base < 0); }
  bool Buff(Spell s) { return s.Good && s.DurF > 0 && s.DurF != 50 && Friend.Contains(s.Target) && !s.Has(58) && !(Is("BRD") && s.LevelFor(new[]{7}) < 255 && s.LevelFor(Cls.Where(c => c != 7).DefaultIfEmpty(7).ToArray()) == 255); }
  double Dmg(Spell s) { return s.E.Where(e => (e.Spa == 0 || e.Spa == 79) && e.Base < 0).Sum(e => (double)Val(e)) * (1 + .06 * Rk(s)); }
  double Best(Spell s, params int[] spa) { return s.E.Where(e => spa.Contains(e.Spa) && e.Base > 0).Sum(e => (double)Up(s, e)); }

  /// A buff worth keeping in one gem because its cooldown is so long.
  public static bool LongCd(Spell s) { return s.Good && s.DurF > 0 && s.DurF != 50 && (s.Target == 51 || s.Target == 5 || s.Target == 56) && s.Recast >= 60000 && s.Recast <= 360000 && s.Has(2,4,5,6,85); }
  /// All usable spells for a job, best first.
  public List<Spell> Role(string role) {
    Func<Spell,bool> w; Func<Spell,double> v = s => s.LevelFor(Cls);
    switch (role) {
      case "tap": w = Tap; v = Dmg; break; case "tapnuke": return Role("tap").Concat(Role("nuke")).Distinct().ToList();
      case "nuke": w = s => !s.Good && s.Target == 5 && s.DurF == 0 && Dmg(s) > 0 && s.Recast <= 30000; v = Dmg; break;
      case "instant": w = s => !s.Good && s.Target == 5 && s.Cast <= 1000 && s.Recast <= 15000 && Dmg(s) > 0 && s.DurCap <= 1; v = Dmg; break;
      case "ae": w = s => !s.Good && s.Target == 8 && s.DurF == 0 && Dmg(s) > 0; v = Dmg; break;
      case "dot": w = s => !s.Good && s.Target == 5 && s.DurF > 0 && s.DurCap > 1 && s.E.Any(e => e.Spa == 0 && e.Base < 0 && Val(e) >= 10) && !s.Has(3); v = s => s.E.Where(e => e.Spa == 0 && e.Base < 0).Max(e => (double)Val(e)) * (1 + .03 * Rk(s)); break;
      case "heal": w = s => s.Good && (s.DurF == 0 || (s.DurCap == 1 && s.Has(100))) && (s.Target == 5 || s.Target == 51 || s.Target == 3) && s.Cast <= 6000 && s.E.Any(e => (e.Spa == 0 || e.Spa == 100 || (e.Spa == 79 && s.DurF != 0)) && e.Base > 0); v = s => s.E.Where(e => (e.Spa == 0 || e.Spa == 100 || (e.Spa == 79 && s.DurF != 0)) && e.Base > 0).Sum(e => (double)Val(e)) * (1 + .03 * Rk(s)) * (s.Recast > 20000 ? .3 : 1); break;
      case "groupheal": w = s => s.Good && s.DurF == 0 && (s.Target == 41 || s.Target == 3) && s.E.Any(e => e.Spa == 0 && e.Base > 0); v = s => s.E.Where(e => e.Spa == 0 && e.Base > 0).Sum(e => (double)Up(s, e)); break;
      case "resist": w = s => !s.Good && s.Target == 5 && s.DurF > 0 && !s.E.Any(e => e.Spa == 0) && s.E.Any(e => e.Spa >= 46 && e.Spa <= 50 && e.Base < 0); v = s => s.E.Where(e => e.Spa >= 46 && e.Spa <= 50 && e.Base < 0).Sum(e => (double)Val(e)) * (1 + .001 * Rk(s)); break;
      case "slow": w = s => !s.Good && s.Target == 5 && s.DurCap > 3 && s.E.Any(e => e.Spa == 11 && e.Base < 100); v = s => -Val(s.Get(11)); break;
      case "haste": w = s => Buff(s) && s.Target != 41 | Buff(s) && s.E.Any(e => e.Spa == 11 && e.Base > 100); w = s => Buff(s) && s.E.Any(e => e.Spa == 11 && e.Base > 100); v = s => Up(s, s.Get(11)); break;
      case "regen": w = s => Buff(s) && s.Target != 56 && s.DurCap > 20 && s.E.Any(e => e.Spa == 0 && e.Base > 0) && !s.Has(69); v = s => Up(s, s.Get(0)); break;
      case "ds": w = s => Buff(s) && s.E.Any(e => e.Spa == 59 && e.Base < 0); v = s => Up(s, s.E.First(e => e.Spa == 59)); break;
      case "mana": w = s => Buff(s) && s.E.Any(e => e.Spa == 15 && e.Base > 0); v = s => Best(s, 15); break;
      case "longcd": w = LongCd; v = s => s.LevelFor(Cls); break;
      case "pet": w = s => Pets && s.Has(33, 71, 106) && s.Target == 6 && s.Cast > 1000; v = PetPower; break;
      case "petheal": w = s => Pets && s.Target == 14 && s.E.Any(e => (e.Spa == 0 || e.Spa == 100) && e.Base > 0); v = s => s.E.Where(e => (e.Spa == 0 || e.Spa == 100) && e.Base > 0).Sum(e => (double)Up(s, e)) * Math.Max(1, Ticks(s)); break;
      case "petproc": w = s => Pets && s.Target == 14 && s.Has(85); break;
      case "petspeed": w = s => Pets && s.Target == 14 && !s.Has(11) && s.E.Any(e => e.Spa == 3 && e.Base > 0); v = s => Up(s, s.Get(3)); break;
      case "petward": w = s => Pets && s.Target == 14 && s.Has(163); break;
      case "petbuff": w = s => Pets && s.Target == 14 && s.Has(11); break;
      case "lull": w = s => (s.Target == 5 || s.Target == 8) && s.Has(86) && s.Has(30) && s.DurF > 0; v = s => s.LevelFor(Cls) + 2 * Rk(s) + (s.Target == 5 ? 20 : 0); break;
      case "mez": w = s => !s.Good && s.Target == 5 && s.Has(31) && s.DurCap >= 3; break;
      case "stun": w = s => !s.Good && s.Target == 5 && s.Has(21) && s.DurF == 0; v = s => s.LevelFor(Cls) - s.Recast / 3000.0; break;
      case "root": w = s => !s.Good && s.Target == 5 && s.Has(99); v = s => s.LevelFor(Cls) - s.Cast / 1000.0 + 3 * Rk(s); break;
      case "snare": w = s => !s.Good && s.Target == 5 && s.DurF > 0 && s.E.Any(e => e.Spa == 3 && e.Base < 0); break;
      case "fd": w = s => s.Has(74) && s.Target == 6; break;
      case "evac": w = s => s.Has(88) && (s.Target == 41 || s.Target == 6) && s.Get(88).Base == -1; break;
      case "rune": w = s => s.Good && s.Target != 6 && s.Has(55) && Buff(s); v = s => Val(s.Get(55)); break;
      case "hot": w = s => s.Good && (s.Target == 5 || s.Target == 51 || s.Target == 56) && s.DurF > 0 && s.DurCap > 1 && s.E.Any(e => e.Spa == 100 && e.Base > 0); v = s => (Val(s.Get(100)) * Ticks(s) + s.E.Where(e => (e.Spa == 79 || e.Spa == 44) && e.Base > 0).Sum(e => (double)Val(e))) * (1 + .03 * Rk(s)) * (s.E.Any(e => (e.Spa == 11 && e.Base < 100) || (e.Spa == 3 && e.Base < 0)) ? .6 : 1); break; // 44: the burst when it ends. Ones that slow you count for less
      case "cure": w = s => s.Good && s.DurF == 0 && s.Target != 6 && s.E.Any(e => (e.Spa == 35 || e.Spa == 36 || e.Spa == 116) && e.Base < 0); break;
      case "str": w = s => One(s, 4); v = s => Best(s, 4); break; case "sta": w = s => One(s, 7); v = s => Best(s, 7); break;
      case "dex": w = s => One(s, 5); v = s => Best(s, 5); break; case "agi": w = s => One(s, 6); v = s => Best(s, 6); break;
      case "wits": w = s => Buff(s) && Lasts(s) && s.Recast < 60000 && s.E.Any(e => (e.Spa == 8 || e.Spa == 9) && e.Base > 0); v = s => Best(s, 8, 9); break; case "cha": w = s => Buff(s) && Lasts(s) && s.Recast < 60000 && s.E.Any(e => e.Spa == 10 && e.Base > 0); v = s => Best(s, 10); break;
      case "multi": w = s => Buff(s) && Lasts(s) && s.Recast < 60000 && s.E.Where(e => Stat.Contains(e.Spa) && e.Base > 0).Select(e => e.Spa).Distinct().Count() >= 2 && !s.Has(11); v = s => Best(s, Stat); break;
      case "hp": w = s => Buff(s) && s.E.Any(e => e.Spa == 69 && e.Base > 0) && Val(s.Get(69)) >= (Level >= 40 ? 50 : 1); v = s => Best(s, 69) + Best(s, 1) * .2; break;
      case "ac": w = s => Buff(s) && s.E.Any(e => e.Spa == 1 && e.Base > 0) && !s.Has(69, 59); v = s => Best(s, 1); break;
      case "fire": w = s => Res(s, 46); v = s => ResV(s, 46); break; case "cold": w = s => Res(s, 47); v = s => ResV(s, 47); break;
      case "poison": w = s => Res(s, 48); v = s => ResV(s, 48); break; case "disease": w = s => Res(s, 49); v = s => ResV(s, 49); break; case "magic": w = s => Res(s, 50); v = s => ResV(s, 50); break;
      default: if (!Sorts.IsKind(role)) return new List<Spell>(); w = s => Pickable(s) && Sorts.InKind(s, role); v = KindWorth; break;
    }
    bool cheap = Amounts.Contains(role) || role[0] == 'g' && Sorts.IsKind(role); return Usable.Where(s => !SongOnly(s) && w(s)).OrderByDescending(v).ThenBy(s => cheap ? ManaAt(s) : 0).ThenBy(s => cheap ? CastAt(s) : 0).ThenByDescending(s => s.LevelFor(Cls)).ToList();
  }
  /// Buffs picked by how much they give, whoever's spell it is. A tie goes to the one that costs less, then the one that casts faster.
  static readonly string[] Amounts = {"haste","regen","ds","mana","str","sta","dex","agi","wits","cha","multi","hp","ac","fire","cold","poison","disease","magic"};
  /// Whether a spell makes sense for a battle gem picked by category: not a disc, and no pet spells when pets are off.
  bool Pickable(Spell s) { return !IsSong(s) && s.DurF != 50 && (Pets || !ForPet(s)); }
  /// How good a spell is next to the others in its category. Ones for a single target come before area ones.
  double KindWorth(Spell s) { if (Summons(s)) return PetPower(s); bool one = s.Target == 5 || s.Target == 1 || s.Target == 13 || s.Target == 51 || s.Target == 6 || s.Target == 14; double far = one || s.Target == 41 && s.Good ? 1e6 : 0;
    if (!s.Good) { if (s.DurF == 0 || Tap(s)) { double d = Dmg(s); if (d > 0) return far + (s.Recast > 30000 ? 0 : 1e5) + d; } else { var t = s.E.Where(e => e.Spa == 0 && e.Base < 0).ToList(); if (t.Count > 0) return far + t.Max(e => (double)Val(e)) * (1 + .03 * Rk(s)); } return far + s.LevelFor(Cls); }
    if (s.DurF > 0) return far + s.E.Where(e => !Filler.Contains(e.Spa) && e.Base != 0 && e.Spa != 79).Sum(e => (double)(e.Spa == 11 && e.Base > 100 ? Up(s, e) - 100 : Up(s, e)));
    double h = s.E.Where(e => (e.Spa == 0 || e.Spa == 100 || e.Spa == 79) && e.Base > 0).Sum(e => (double)Val(e)); return far + (h > 0 ? h * (1 + .03 * Rk(s)) * (s.Recast > 20000 ? .3 : 1) : s.LevelFor(Cls)); }
  bool SongOnly(Spell s) { return Is("BRD") && Can(s) && s.Lv[7] < 255 && !Cls.Any(c => c != 7 && s.Lv[c] < 255); }
  bool Lasts(Spell s) { return s.DurCap == 0 || s.DurCap >= 100; }
  bool One(Spell s, int spa) { return Buff(s) && Lasts(s) && s.Recast < 60000 && s.E.Any(e => e.Spa == spa && e.Base > 0) && s.E.Select(e => e.Spa).Distinct().Count() == 1; }
  bool Res(Spell s, int spa) { return Buff(s) && !s.Has(59, 1, 69) && s.E.Any(e => e.Spa == spa && e.Base > 0); }
  double ResV(Spell s, int spa) { return Up(s, s.Get(spa)); }

  static readonly int[] NoStack = {10,79,148,149,254,35,36,116};
  static bool Eq(string a, string b) { return a.Equals(b, StringComparison.OrdinalIgnoreCase); }
  static string[] Pair(string b) { int i = b.IndexOf('>'); return i < 1 ? null : new[]{b.Substring(0, i).Trim(), b.Substring(i + 1).Trim()}; }
  /// Only one Rhythms song works at a time, whatever its rank.
  public static bool Rhythm(Spell s) { return s.Name.EndsWith(" Rhythms", StringComparison.OrdinalIgnoreCase); }
  /// Songs stack with spells, except haste with haste. Otherwise, the same effect in the same effect slot means one replaces the other. The player's own list counts too.
  public bool Clash(Spell a, Spell b) { bool sa = IsSong(a), sb = IsSong(b); if (sa && sb && Rhythm(a) && Rhythm(b)) return true; bool mix = sa != sb, speed = a.Has(11) && b.Has(11); foreach (var x in mix && !speed ? R.Beats : R.AllBeats) { var q = Pair(x); if (q != null && ((Eq(q[0], a.Name) && Eq(q[1], b.Name)) || (Eq(q[0], b.Name) && Eq(q[1], a.Name)))) return true; } if (a.DurF == 0 || b.DurF == 0 || a.Good != b.Good) return false; if (mix) return a.Good && speed; if (Lines.Same(a, b)) return true; if (!a.Good) return false; if (!sa && (Keeps(a, b) || Keeps(b, a))) return true; return a.E.Any(x => !NoStack.Contains(x.Spa) && x.Base != 0 && b.E.Any(y => y.Slot == x.Slot && y.Spa == x.Spa && y.Base != 0)); }

  /// Some buffs say outright which others they push off or keep off: an effect, the slot it has to be in, and how strong it can be.
  bool Keeps(Spell a, Spell b) { return a.E.Any(e => (e.Spa == 148 || e.Spa == 149) && b.E.Any(x => x.Spa == e.Base && x.Slot == e.Base2 && x.Base != 0 && Val(x) < (e.Max > 1000 ? e.Max - 1000 : e.Max))); }

  class Slotter { public Builder B; public SetList L; public HashSet<string> Used = new HashSet<string>(); public HashSet<int> Shut = new HashSet<int>(); public int N; // Shut: gems the player wants left empty
    public int Fit(int g) { if (Free(g)) return g; for (int i = Math.Min(N, 13); i > 1; i--) if (Free(i)) return i; return 0; }
    public bool Free(int g) { return g >= 1 && g <= N && L.G[g - 1] == null && !Shut.Contains(g); }
    public void Put(int g, Spell s, string why) { L.G[g - 1] = new Pick { S = s, Why = why }; Used.Add(s.Name); }
    public bool Try(int g, params string[] roles) { if (!Free(g)) return false; bool blade = g == 1 && L.Name == "BATTLE" && B.HasBlade; foreach (var r in roles) foreach (var s in B.Role(r)) { if (Used.Contains(s.Name)) continue; if (blade && !B.Blade(s)) continue; if (L.G.Any(p => p != null && B.Clash(p.S, s))) continue; Put(g, s, Text(r)); return true; } return false; }
  }
  public static string Text(string r) { switch (r) { case "tap": return "Lifetap"; case "tapnuke": return "Best tap or nuke"; case "nuke": return "Nuke"; case "instant": return "Instant damage"; case "ae": return "Area damage"; case "dot": return "Damage over time"; case "heal": return "Heal"; case "groupheal": return "Group heal"; case "resist": return "Resist debuff"; case "slow": return "Slow"; case "haste": return "Haste"; case "regen": return "Regen"; case "ds": return "Damage shield"; case "mana": return "Mana regen"; case "longcd": return "Long cooldown"; case "pet": return "Pet"; case "petbuff": return "Pet buff"; case "petheal": return "Pet heal"; case "petproc": return "Pet proc"; case "petspeed": return "Pet speed"; case "petward": return "Pet ward"; case "lull": return "Lull"; case "mez": return "Mez"; case "stun": return "Stun"; case "root": return "Root"; case "snare": return "Snare"; case "fd": return "Feign death"; case "evac": return "Escape"; case "rune": return "Rune"; case "hot": return "Heal over time"; case "cure": return "Cure"; case "aedot": return "Area damage over time"; case "ghaste": return "Group haste"; case "overhaste": return "Overhaste"; case "attack": return "Attack"; case "procs": return "Extra weapon hits"; case "resists": return "Resists"; case "singing": return "Stronger songs"; case "speed": return "Movement speed";
    case "str": return "Strength"; case "sta": return "Stamina"; case "dex": return "Dexterity"; case "agi": return "Agility"; case "multi": return "Extra stats"; case "wits": return "Int and wisdom"; case "cha": return "Charisma"; case "hp": return "Health"; case "ac": return "Armor"; case "fire": return "Fire resist"; case "cold": return "Cold resist"; case "poison": return "Poison resist"; case "disease": return "Disease resist"; case "magic": return "Magic resist"; } return Sorts.IsKind(r) ? Sorts.Short(r) : r; }

  // ---- Spellblade: weapon hits can set off the spell in gem 1 ----
  /// BladeOn: the player ticked Spellblade for this loadout.
  /// How many pets go in the Pet set. The player picks it for each loadout.
  public int Many = 3; public const int MostPets = 10;
  /// A pet's own level goes up 1 for each rank, but never past the player's.
  public int PetLevel(Spell s) { int b = PetInfo.Start(s); return b == 0 ? 0 : Math.Min(Level, b + Rk(s)); }
  public double PetPower(Spell s) { int b = PetInfo.Start(s); return (b > 0 ? b : s.MinAny * .78) + Rk(s) + PetInfo.Tie(s) + s.MinAny / 1000.0; }
  public static bool Summons(Spell s) { return s.Has(33, 71, 106) && s.Target == 6; }
  /// Anything that belongs in the Pet set: it summons a pet or is cast on one.
  public static bool ForPet(Spell s) { return Summons(s) || s.Target == 14; }
  public static bool IsPet(Spell s) { return s.Has(33, 71, 106) && s.Target == 6 && s.Cast > 1000; }
  public string PetSub(Spell s) { string k = PetInfo.Kind(s); int l = PetLevel(s); return (k == "" ? "Warrior" : k == "monk and rogue" ? "Monk/rogue" : char.ToUpper(k[0]) + k.Substring(1)) + (l > 0 ? ", level " + l : ""); }
  string PetText(Spell s) { string k = PetInfo.Kind(s); int b = PetInfo.Start(s), l = PetLevel(s); return "Summons a warrior" + (k == "" ? "" : (k == "monk and rogue" ? ", " : " and ") + k) + " pet" + (b == 0 ? "" : "\nThe pet is level " + l + ": it starts at " + b + (!Known(s) ? ", and its rank isn't known yet" : Rk(s) == 0 ? "" : ", plus " + Rk(s) + " for its rank" + (b + Rk(s) > Level ? ", but it can't pass your level" : ""))); }
  public bool BladeOn = true; public bool HasBlade { get { return BladeOn && (Is("BST") || Is("PAL") || Is("RNG") || Is("SHD")); } }
  static bool Petty(Spell s) { return s.Has(33, 71, 106, 152); }
  // ---- what upgrades take off, for each rank: 2% of the mana, cast and reuse times, but 4% of the cast time unless it's straight damage, and 4% of a debuff's mana. Pets are 3%. Measured by players ----
  static bool Hurts(Spell s) { return s.E.Any(e => (e.Spa == 0 || e.Spa == 79) && e.Base < 0); }
  double Off(Spell s, double per) { return 1 - per * Rk(s); }
  public int ManaAt(Spell s) { return (int)Math.Round(s.Mana * (1 - Math.Min(10, Rk(s)) * (Petty(s) ? .03 : !s.Good && s.DurF > 0 && !Hurts(s) ? .04 : .02)), MidpointRounding.AwayFromZero); } // rank 11 takes nothing more off the mana
  public int CastAt(Spell s) { return (int)Math.Round(s.Cast * Off(s, Petty(s) ? .03 : !s.Good && s.DurF == 0 && Hurts(s) ? .02 : .04)); }
  public int RecastAt(Spell s) { return (int)Math.Round(s.Recast * Off(s, .02)); }
  static bool Near(int recast, int cast) { return recast <= cast + 2000; }
  /// Whether it works in gem 1. The reuse time can't be more than 2 seconds longer than the cast time, and pet spells don't count.
  public bool Blade(Spell s) { return !s.Disc && !Petty(s) && Near(s.Recast, s.Cast) && Near(RecastAt(s), CastAt(s)); }
  /// The times fit with its upgrades but not without them, or the other way around. Nobody has said which one the game goes by.
  public bool BladeUnsure(Spell s) { return !s.Disc && !Petty(s) && Near(s.Recast, s.Cast) != Near(RecastAt(s), CastAt(s)); }
  /// The max mana that gives the full +110% bonus to how often it goes off. From the December 1, 2026 patch notes: the spell has to cost 1/18 of your mana or less.
  public int BladeMana(Spell s) { return ManaAt(s) * 18; }
  public string BladeShort(Spell s) { return BladeUnsure(s) ? "might not work" : !Blade(s) ? "won't work" : s.Mana <= 0 ? "any" : BladeMana(s).ToString("#,0", CultureInfo.InvariantCulture); }
  /// What to say about a spell sitting in gem 1.
  public string BladeText(Spell s) { if (BladeUnsure(s)) return "Might not work with Spellblade: its times " + (Near(s.Recast, s.Cast) ? "only fit without your upgrades" : "only fit because of your upgrades") + ", so test it"; if (!Blade(s)) return "Won't work with Spellblade: " + (Petty(s) ? "pet spells don't count" : "it takes " + Secs(RecastAt(s)) + " to reuse, more than 2 sec longer than its " + Secs(CastAt(s)) + " cast"); return "Spellblade: " + (s.Mana <= 0 ? "full +110% proc bonus at any mana" : "needs " + BladeMana(s).ToString("#,0", CultureInfo.InvariantCulture) + " max mana for the full +110% proc bonus"); }
  static string Secs(int ms) { return ms == 0 ? "instant" : ms < 60000 ? (ms / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " sec" : ms >= 3600000 ? ms / 3600000 + " hr" + (ms / 60000 % 60 > 0 ? " " + ms / 60000 % 60 + " min" : "") : (ms / 60000.0).ToString("0.#", CultureInfo.InvariantCulture) + " min"; }
  /// A few plain lines about a spell, worked out from the game's own spell file at this level.
  public string About(Spell s) { var o = new List<string>(); int lv = s.LevelFor(Cls), r = Rk(s); o.Add(s.Name); o.Add((lv < 255 ? "Level " + Lvl(s) : "Not one of your classes") + (!Known(s) ? ", rank not seen yet" : r > 0 ? ", your rank " + r : ", not upgraded")); if (IsPet(s)) o.Add(PetText(s));
    int t = Ticks(s); var up = new List<string>(); var res = new List<string>(); Func<int,int,string> two = (a, b) => a == b ? a.ToString() : a + " (" + b + ")"; Func<int,int,string> pct = (a, b) => a == b ? a + "%" : a + "% (" + b + "%)";
    foreach (var e in s.E) { int v = Val(e), w = Up(s, e); bool plus = e.Base > 0; string n = two(v, w), d = two(v, Rnd(v * (1 + .06 * r))), h = two(v, Rnd(v * (1 + .03 * r))), g = plus ? "+" : "-"; switch (e.Spa) {
      case 0: if (s.DurF == 0) up.Add(plus ? "Heals " + h : "Does " + d + " damage" + (s.Target == 13 ? " and heals you for it" : "")); else up.Add(plus ? "Heals " + h + " every 6 sec" : "Does " + h + " damage every 6 sec"); break;
      case 79: if (s.Has(69)) break; up.Add(plus ? "Heals " + h + " right away" : "Does " + d + " damage right away"); break; case 100: up.Add("Heals " + h + " every 6 sec"); break; case 44: if (plus && s.Has(100)) up.Add("Heals " + h + " more when it ends"); break;
      case 1: if (v >= 4) up.Add(g + two(v / 4, w / 4) + " armor"); break; case 2: up.Add(g + n + " attack"); break; case 3: up.Add((plus ? "Run " : "Slows running ") + pct(v, w) + (plus ? " faster" : "")); break;
      case 4: up.Add(g + n + " strength"); break; case 5: up.Add(g + n + " dexterity"); break; case 6: up.Add(g + n + " agility"); break; case 7: up.Add(g + n + " stamina"); break; case 8: up.Add(g + n + " intelligence"); break; case 9: up.Add(g + n + " wisdom"); break; case 10: if (v != 0) up.Add(g + n + " charisma"); break;
      case 11: up.Add(e.Base >= 100 ? "Attack " + pct(v - 100, w - 100) + " faster" : "Slows attacks " + (100 - v) + "%"); break; case 15: up.Add(g + n + " mana" + (s.DurF == 0 ? "" : " every 6 sec")); break;
      case 46: res.Add(g + n + " fire"); break; case 47: res.Add(g + n + " cold"); break; case 48: res.Add(g + n + " poison"); break; case 49: res.Add(g + n + " disease"); break; case 50: res.Add(g + n + " magic"); break;
      case 55: up.Add("Absorbs " + v + " damage"); break; case 59: up.Add("Damage shield " + n); break; case 69: up.Add(g + n + " max health"); break; case 189: up.Add("+" + v + " endurance every 6 sec"); break;
      case 21: up.Add("Stuns"); break; case 334: up.Add("Does " + h + " damage every 6 sec to nearby enemies"); break; case 118: up.Add("Makes your songs stronger"); break; case 98: up.Add("Attack " + (v - 100) + "% faster on top of other haste"); break; case 119: up.Add("Attack " + v + "% faster on top of other haste"); break; case 23: up.Add("Scares monsters away"); break; case 31: up.Add("Mesmerizes"); break; case 99: up.Add("Roots"); break; case 86: up.Add("Makes nearby monsters easier to pull"); break; case 74: up.Add("Feign death"); break; case 33: case 71: if (!IsPet(s)) up.Add("Summons a pet"); break; case 85: up.Add("Adds an extra hit to your attacks"); break; case 57: up.Add("Levitate"); break; case 14: up.Add("Breathe underwater"); break; case 13: up.Add("See invisible"); break; } }
    if (res.Count > 0) up.Add("Resists: " + string.Join(", ", res.ToArray())); foreach (var u in up.Distinct().Take(7)) o.Add("  " + u);
    var ln = s.DurF == 0 || IsSong(s) ? null : Lines.Of(s); if (ln != null && ln.Count > 1 && ln.Count <= 10) o.Add("Spell line: " + string.Join(", ", ln.Select(x => x.Name).ToArray())); string hits = Sorts.Hits(s); o.Add(Sorts.Cat(s) + ": " + Sorts.Sub(s) + (hits == "" ? "" : ", " + hits));
    // how long it lasts: 10% more for each rank, or 5% for damage and healing over time. Songs are left at their base time
    double more = IsSong(s) ? 0 : s.E.Any(e => e.Spa == 0 || e.Spa == 100) ? .05 : .10; int t2 = (int)Math.Floor(t * (1 + more * r) + 1e-6); var end = new List<string>(); Func<int,int,string> sec = (a, b2) => Secs(a) == Secs(b2) ? Secs(a) : Secs(a) + " (" + Secs(b2) + ")";
    if (s.Mana > 0) end.Add("mana " + two(s.Mana, ManaAt(s))); end.Add("cast " + sec(s.Cast, CastAt(s))); if (s.Recast > 2500) end.Add("again in " + sec(s.Recast, RecastAt(s))); if (s.DurF == 50) end.Add("permanent"); else if (t > 0) end.Add("lasts " + sec(t * 6000, t2 * 6000));
    o.Add("Before gear: " + string.Join(", ", end.ToArray())); return string.Join("\n", o.ToArray()); }
  // ---- spell lines ----
  static readonly int[] Filler = {10, 35, 36, 116, 148, 149, 254};
  static HashSet<int> Kinds(Spell s) { return new HashSet<int>(s.E.Where(e => !Filler.Contains(e.Spa) && (e.Base != 0 || e.Spa == 99)).Select(e => e.Spa)); }
  /// True when both do the same thing the same way, going by the game's own categories, target and effects.
  internal static bool SameLine(Spell a, Spell c) { return a != c && a.Cat == c.Cat && a.Sub == c.Sub && a.Good == c.Good && a.Target == c.Target && (a.DurF == 0) == (c.DurF == 0) && (a.DurF == 50) == (c.DurF == 50) && Kinds(a).IsSubsetOf(Kinds(c)) && Tail(a) == Tail(c) && (a.Res > -100 || c.Res <= a.Res / 2) && (c.Recast <= 15000 || c.Recast <= a.Recast * 1.5) && c.Cast <= Math.Max(1500, a.Cast * 2.5); }
  /// "Vocarate: Water" gives "Water", so mage pets only improve within the same element.
  static string Tail(Spell s) { int i = s.Name.IndexOf(": "); return i < 0 ? "" : s.Name.Substring(i + 2); }
  Dictionary<string,List<Spell>> ranked;
  /// Better versions of a spell this build can cast now, best first.
  public List<Spell> Better(Spell a) { var none = new List<Spell>(); if (a.Disc || !Usable.Contains(a)) return none; if (ranked == null) ranked = AllRoles.ToDictionary(r => r, r => Role(r));
    int lv = a.LevelFor(Cls); Func<Spell,bool> ok = c => c.LevelFor(Cls) >= lv && SameLine(a, c);
    foreach (var r in AllRoles) { var l = ranked[r]; int k = l.IndexOf(a); if (k >= 0) return l.Take(k).Where(ok).ToList(); }
    if (a.DurF != 50 || !a.Good) return none; // permanent buffs: every effect at least as strong, and something stronger
    Func<Spell,Dictionary<int,int>> sum = s => s.E.Where(e => !Filler.Contains(e.Spa) && e.Base != 0).GroupBy(e => e.Spa).ToDictionary(g => g.Key, g => g.Max(e => Up(s, e))); var x = sum(a);
    return Usable.Where(c => { if (!ok(c) || !Clash(a, c)) return false; var y = sum(c); return x.All(k => y.ContainsKey(k.Key) && y[k.Key] >= k.Value) && x.Any(k => y[k.Key] > k.Value); }).OrderByDescending(c => c.LevelFor(Cls)).ToList(); }
  static readonly string[] AllRoles = {"tap","heal","slow","haste","resist","regen","dot","instant","ae","nuke","hp","str","sta","dex","agi","multi","ac","ds","fire","cold","poison","disease","magic","pet","petbuff","petheal","petproc","petspeed","petward","mez","lull","fd","root","snare","stun","rune","mana","groupheal","hot","cure","evac","longcd","wits","cha"};
  /// The kind of spell a label like "Slow" stands for, or null.
  public string RoleOf(string text) { return string.IsNullOrEmpty(text) ? null : AllRoles.FirstOrDefault(r => Text(r) == text); }
  /// What each usable spell is for.
  public Dictionary<string,string> Jobs() { var d = new Dictionary<string,string>(); bool p = Pets; Pets = true; foreach (var r in AllRoles) foreach (var s in Role(r)) if (!d.ContainsKey(s.Name)) d[s.Name] = Text(r); Pets = p; foreach (var k in PermAll()) d[k.S.Name] = "Permanent"; foreach (var s in Usable) if (!d.ContainsKey(s.Name)) d[s.Name] = SongOnly(s) ? "Song" : Sorts.Of(s); return d; }
  void Always(Slotter z) { foreach (var kv in R.AlwaysFor(z.L.Name)) { Spell s; if (Book.TryGetValue(kv.Key, out s) && Can(s) && !Banned(s) && z.Free(kv.Value)) z.Put(kv.Value, s, "Always gem " + kv.Value); } }
  Slotter Start(string name) {
    var z = new Slotter { B = this, L = new SetList { Name = name }, N = Is("BRD") ? R.Gems - AuraGems : R.Gems };
    if (name != "BATTLE") Always(z);
    foreach (var kv in R.Fixed) { Spell s; if (!Book.TryGetValue(kv.Key, out s) || !Can(s) || s.Disc || Banned(s) || z.Used.Contains(s.Name)) continue; bool cd = s.Recast >= 60000; if (name != "BATTLE" && !cd) continue; int g = kv.Value <= z.N ? kv.Value : new[]{5, 7, 6, 3}.FirstOrDefault(z.Free); if (g == 0) continue; if (z.Free(g)) z.Put(g, s, cd ? "Long cooldown" : "Always gem " + kv.Value); }
    // any other long-cooldown buff sits in the same gem on Battle and Buff
    var bk = R.KindsFor("BATTLE"); var taken = new HashSet<int>(bk.Keys.Concat(R.KindsFor("BUFF").Keys)); int own = bk.Where(x => x.Value == "longcd").Select(x => x.Key).OrderBy(x => x).FirstOrDefault();
    foreach (var s in Role("longcd")) { if (z.Used.Contains(s.Name)) continue; var usual = z.N >= 14 ? new[]{14, 13} : new[]{5}; int g = own > 0 ? own : (usual.Any(taken.Contains) ? usual.Concat(Enumerable.Range(2, 11).Reverse()) : usual).FirstOrDefault(x => z.Free(x) && !taken.Contains(x)); if (z.Free(g) && !z.L.G.Any(p => p != null && Clash(p.S, s))) z.Put(g, s, "Long cooldown"); break; }
    return z;
  }
  static readonly string[] Heals = {"heal","hot","groupheal"}, Hits = {"tap","nuke","instant","dot","ae"};
  /// Fills the gems the player picked a kind for. One with no spell of that kind goes back to the program.
  void Picks(Slotter z) { string set = z.L.Name; var k = R.KindsFor(set); foreach (var x in k) if (x.Value == "empty") z.Shut.Add(x.Key); string one; bool tapped = !R.HealWithTap && (k.Values.Contains("tap") || k.Values.Contains("tapnuke") || !k.TryGetValue(1, out one) && R.TapFirst) && Role("tap").Count > 0;
    // heals first, then left to right. Buffs go strongest first, so a weaker one never pushes a better one out
    var list = Rules.KindList(set); var todo = k.Where(x => x.Value != "empty").OrderBy(x => set == "BUFF" ? Array.IndexOf(list, x.Value) : Heals.Contains(x.Value) ? 0 : 1).ThenBy(x => x.Key).ToList(); var done = new HashSet<string>(); var late = new List<KeyValuePair<int,string[]>>(); Pick main = null;
    foreach (var x in todo) { string r = x.Value; int g = x.Key; string r2 = R.Second(set, g); bool heal = set == "BATTLE" && Heals.Contains(r), first = done.Add(heal ? "heal" : r); if (heal && tapped || heal && !first && main != null && main.Why == Text(r) && !k.Any(y => y.Key < g && y.Value == r)) { if (r2 != null && !(tapped && Heals.Contains(r2)) && z.Free(g)) z.Try(g, r2); continue; } // the main heal already had to use this kind
      var roles = heal && first ? new[]{r}.Concat(Heals.Where(h => h != r)).ToArray() : r == "tapnuke" ? new[]{"tap","nuke","instant","dot","ae"} : set == "BATTLE" && (r == "tap" || r == "nuke") ? new[]{r}.Concat(Hits.Where(h => h != r)).ToArray() : new[]{r}; if (r2 != null) roles = new[]{r, r2}.Concat(roles).Distinct().ToArray(); // the second pick comes before the program's own ideas
      if (z.Free(g)) { z.Try(g, roles); if (heal && first) main = z.L.G[g - 1]; } else if (first && (heal || r == "resist" || r == "slow")) late.Add(new KeyValuePair<int,string[]>(g, roles)); }
    foreach (var x in late) z.Try(z.Fit(x.Key), x.Value); }
  static readonly string[] Damage = {"tap","nuke","instant","ae","dot"};
  /// Whether one spell could stand in for the other: both lasting buffs, both heals, both damage, or the same kind of spell.
  public bool Alike(Spell a, Spell b) { if (a.Good != b.Good || IsSong(a) || IsSong(b) || ForPet(a) != ForPet(b)) return false; Func<Spell,bool> heals = s => s.Good && s.E.Any(e => (e.Spa == 0 || e.Spa == 100 || e.Spa == 79) && e.Base > 0) && (s.DurF == 0 || s.Has(100)); if (heals(a) || heals(b)) return heals(a) && heals(b);
    if (a.Good && Buff(a) && Buff(b) && Lasts(a) && Lasts(b)) return true; if (!a.Good && Hurts(a) && Hurts(b)) return true; return Sorts.Cat(a) == Sorts.Cat(b) && Sorts.Sub(a) == Sorts.Sub(b); }
  /// "BUFF:Regrowth>Natureskin" as the set, what the player used, and what the program had there.
  public static string[] Lesson(string x) { int c = x.IndexOf(':'), g = x.IndexOf('>'); return c < 1 || g < c ? null : new[]{x.Substring(0, c), x.Substring(c + 1, g - c - 1), x.Substring(g + 1)}; }
  /// The best spell now in the same line as the one the player likes.
  Spell Now(Spell s) { var l = Usable.Where(x => x == s || Lines.Same(x, s) && (x.Target == s.Target)).ToList(); if (l.Count == 0) return null; var better = Usable.Contains(s) ? Better(s).FirstOrDefault(l.Contains) : null; return better ?? (Usable.Contains(s) ? s : l.OrderByDescending(x => x.LevelFor(Cls)).First()); }
  /// Swaps in what the player picked before over what the program would use. Always gems, long cooldowns and gems with their own kind of spell stay.
  void Learned(SetList l) { if (Rules.Taught.Count == 0) return; var kinds = R.Kinds == null ? new Dictionary<int,string>() : R.KindsFor(l.Name); var all = Rules.Taught.Select(Lesson).Where(x => x != null && x[0] == l.Name).Reverse().ToList();
    for (int g = 0; g < 14; g++) { var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); for (int turn = 0; turn < 8; turn++) { var p = l.G[g]; if (p == null || p.Why == "Symphonic Aura" || p.Why == "Long cooldown" || p.Why.StartsWith("Always gem") || !seen.Add(p.S.Name)) break; Pick got = null;
        foreach (var x in all) { Spell win, lose; if (!Book.TryGetValue(x[1], out win) || !Book.TryGetValue(x[2], out lose) || lose != p.S && !(Lines.Same(lose, p.S) && !Lines.Same(win, lose))) continue; var w = Now(win); if (w == null || w == p.S || Banned(w) || seen.Contains(w.Name) || l.G.Any(o => o != null && o != p && (o.S == w || Clash(o.S, w)))) continue; string k, k2 = R.Second(l.Name, g + 1); if (kinds.TryGetValue(g + 1, out k) && !Role(k).Contains(w) && !(k2 != null && Role(k2).Contains(w))) continue; if (g == 0 && l.Name == "BATTLE" && HasBlade && Blade(p.S) && !Blade(w)) continue; got = new Pick { S = w, Why = AllRoles.Where(r => Role(r).Contains(w)).Select(Text).FirstOrDefault() ?? Sorts.Of(w) }; break; }
        if (got == null) break; l.G[g] = got; } } }
  public SetList Battle() {
    var z = Start("BATTLE");
    Picks(z);
    if (R.TapFirst) z.Try(1, "tap", "nuke", "instant", "dot", "ae"); else z.Try(1, "nuke", "tap", "instant", "dot", "ae");
    if (HasBlade && z.Free(1)) foreach (var r in R.TapFirst ? new[]{"tap","nuke","instant","dot","ae"} : new[]{"nuke","tap","instant","dot","ae"}) { var s = Role(r).FirstOrDefault(x => !z.Used.Contains(x.Name) && !z.L.G.Any(p => p != null && Clash(p.S, x))); if (s != null) { z.Put(1, s, Text(r)); break; } } // nothing works with Spellblade, so use the best there is
    z.Try(2, "dot", "nuke"); z.Try(3, "dot", "nuke"); z.Try(5, "ae", "nuke", "stun");
    z.Try(10, "haste"); z.Try(11, "instant", "pet"); z.Try(12, "regen", "mana"); z.Try(13, "instant", "ds", "fd", "petbuff", "snare"); z.Try(9, "mez", "lull", "fd", "snare"); z.Try(14, "instant", "pet", "evac");
    string[] fill = {"haste","nuke","fd","stun","ds","groupheal","hot","mana","rune","snare","root","dot","ae","cure","petbuff","evac"};
    foreach (var r in fill) { int g = Enumerable.Range(1, z.N).FirstOrDefault(x => z.Free(x)); if (g == 0) break; z.Try(g, r); }
    Learned(z.L); if (Is("BRD")) Aura(z.L);
    return z.L;
  }
  // ---- Symphonic Aura ----
  static readonly int[] AuraHits = {3, 4, 6, 40, 41};
  /// The aura only plays bard songs with no mana cost and no cooldown that don't need a target: group songs, ones around the bard, and self-only ones.
  public static bool AuraOk(Spell s) { return !s.Disc && s.Lv[7] < 255 && s.Mana == 0 && s.Recast == 0 && AuraHits.Contains(s.Target); }
  /// The songs picked for this loadout, one name for each of gems 9 to 14. Null means none. The program only picks songs when the player asks it to.
  public string[] SongPick;
  /// How many gems at the bottom belong to the aura.
  public int AuraGems { get { return R.BardAuraGems; } }
  /// Puts the aura's songs in the bottom gems again and leaves the rest alone.
  public void AuraInto(SetList l) { if (!Is("BRD")) return; for (int i = R.Gems - AuraGems; i < R.Gems; i++) l.G[i] = null; Aura(l); }
  /// A few words on what a song is for, best first.
  public static string SongDoes(Spell s) { Func<int,bool> up = a => s.E.Any(e => e.Spa == a && e.Base > 0), dn = a => s.E.Any(e => e.Spa == a && e.Base < 0); var o = new List<string>(); if (up(334) || dn(334)) o.Add("Area damage"); if (s.E.Any(e => e.Spa == 98 && e.Base > 100) || up(119)) o.Add("Overhaste, adds to haste"); if (s.E.Any(e => e.Spa == 11 && e.Base > 100)) o.Add(s.Target == 6 ? "Haste, just you" : "Haste"); if (s.E.Any(e => e.Spa == 11 && e.Base > 0 && e.Base < 100)) o.Add("Slow"); if (up(118)) o.Add("Stronger songs"); if (up(124)) o.Add("Spell damage"); if (up(3)) o.Add("Run speed"); else if (dn(3)) o.Add("Snare"); if (up(85)) o.Add("Proc"); if (s.E.Any(e => (e.Spa == 0 || e.Spa == 100) && e.Base > 0)) o.Add("Regen"); if (up(15)) o.Add("Mana"); else if (dn(15)) o.Add("Drains mana");
    var res = new[]{50, 49, 48, 46, 47}.Where(up).ToArray(); if (s.Good && res.Length > 0) o.Add(res.Length > 1 ? "Resists" : Text(res[0] == 50 ? "magic" : res[0] == 49 ? "disease" : res[0] == 48 ? "poison" : res[0] == 46 ? "fire" : "cold")); var sta = new[]{4, 7, 5, 6}.Where(up).ToArray(); if (sta.Length > 0) o.Add(sta.Length > 1 ? "Several stats" : Text(sta[0] == 4 ? "str" : sta[0] == 7 ? "sta" : sta[0] == 5 ? "dex" : "agi")); if (up(8) || up(9)) o.Add("Int and wisdom"); if (up(1)) o.Add("Armor"); if (dn(59)) o.Add("Damage shield"); if (up(55)) o.Add("Rune"); if (up(2)) o.Add("Attack"); if (up(189)) o.Add("Endurance"); if (s.Has(12)) o.Add("Invisible"); if (s.Has(57)) o.Add("Levitate"); if (s.Has(14)) o.Add("Water breathing"); if (s.Has(13)) o.Add("See invisible"); if (s.Has(23)) o.Add("Fear"); if (s.Has(27)) o.Add("Dispel");
    return o.Count == 0 ? "Song" : string.Join(", ", o.Take(2).Select((x, i) => i == 0 ? x : char.ToLowerInvariant(x[0]) + x.Substring(1)).ToArray()); }
  bool CanSing(Spell s) { return AuraOk(s) && s.Lv[7] - Math.Min(5, Rk(s) / 2) <= Level; }
  void Aura(SetList l) { if (SongPick == null) return; var o = SongPick.Select(n => { Spell t; return n != null && Book.TryGetValue(n, out t) && AuraOk(t) ? t : null; }).ToArray(); var used = new HashSet<string>(o.Where(t => t != null && CanSing(t)).Select(t => t.Name));
    for (int i = 0; i < 6; i++) { var t = o[i]; if (t == null) continue; if (!CanSing(t)) { t = LowerSong(t, used); if (t == null) continue; used.Add(t.Name); } l.G[R.Gems - 6 + i] = new Pick { S = t, Why = "Symphonic Aura" }; } }
  // The ready-made sets. The aura starts at gem 14 and works up, so what matters most is at the bottom.
  static readonly Dictionary<int,string> Solo = new Dictionary<int,string>{{14,"aedot"},{13,"haste"},{12,"aedot"},{11,"multi"},{10,"resists"},{9,"aedot"}}, Group = new Dictionary<int,string>{{14,"ghaste"},{13,"multi"},{12,"regen"},{11,"resists"},{10,"multi"},{9,"regen"}};
  public static Dictionary<int,string> ReadyKinds(string which) { return which == "solo" ? Solo : Group; }
  /// The songs of a ready-made set for this build, gems 9 to 14.
  public Spell[] ReadySongs(string which) { return SongsFor(ReadyKinds(which), which == "solo" ? new[]{"aedot","multi","resists","regen","ac","ds"} : new[]{"multi","resists","regen","mana","ac","ds","speed"}, 6); }
  /// How good a song is at one job. 0 means it doesn't do it. Songs that only help the bard count just for the bard's own jobs.
  double SongWorth(string k, Spell s, IEnumerable<Spell> have) {
    Func<int,double> v = spa => s.E.Where(e => e.Spa == spa && e.Base > 0).Sum(e => (double)Up(s, e)); bool fear = s.Has(23), self = s.Target == 6;
    if (!s.Good) return fear ? 0 : k == "aedot" ? s.E.Where(e => e.Spa == 334).Sum(e => (double)Val(e)) : k == "slow" ? s.E.Where(e => e.Spa == 11 && e.Base > 0 && e.Base < 100).Sum(e => 100.0 - Val(e)) : k == "snare" ? s.E.Where(e => e.Spa == 3 && e.Base < 0).Sum(e => (double)Val(e)) : 0;
    double stats = 1.4 * v(4) + 1.3 * v(7) + 1.2 * v(5) + 1.1 * v(6) + .5 * (v(8) + v(9)); if (self && k != "haste" && k != "singing" && k != "attack") return 0;
    switch (k) { case "haste": case "ghaste": var h = s.E.Where(e => e.Spa == 11 && e.Base > 100).Select(e => Up(s, e) - 100.0).DefaultIfEmpty(0).Max(); return h <= 0 ? 0 : h + stats / 1000;
      case "overhaste": return v(119) + s.E.Where(e => e.Spa == 98 && e.Base > 100).Sum(e => Val(e) - 100.0); case "multi": return stats; case "str": return v(4); case "dex": return v(5); case "agi": return v(6); case "wits": return v(8) + v(9); case "ac": return v(1); case "attack": return v(2); case "procs": return s.Has(85) ? s.Lv[7] : 0;
      case "magic": return v(50); case "disease": return v(49); case "poison": return v(48); case "fire": return v(46); case "cold": return v(47); case "resists": int[] r = {50, 49, 48, 46, 47}; return Enumerable.Range(0, 5).Sum(i => v(r[i]) * (1.1 - i * .02) * (have.Any(x => x.E.Any(e => e.Spa == r[i] && e.Base > 0)) ? .3 : 1));
      case "regen": return s.DurF == 0 || v(0) + v(100) <= 0 ? 0 : v(0) + v(100) + v(15) / 2; case "mana": return s.DurF == 0 ? 0 : v(15); case "ds": return s.E.Where(e => e.Spa == 59).Sum(e => (double)Val(e)); case "rune": return v(55); case "singing": return v(118); case "speed": return v(3); } return 0; }
  /// Picks songs by type. "then" lists the types for gems that couldn't be filled. Null uses the player's own song list instead.
  public Spell[] SongsFor(Dictionary<int,string> kinds, string[] then, int room) {
    var o = new Spell[6]; var all = Usable.Where(s => AuraOk(s) && !Banned(s)).ToList(); var have = new List<Spell>(); Func<Spell,bool> ok = s => !have.Any(x => x == s || Clash(x, s) || (x.Good && s.Good && x.Has(11) && s.Has(11)));
    Func<string,Spell> best = k => { var t = all.Where(ok).Select(s => new KeyValuePair<Spell,double>(s, SongWorth(k, s, have))).Where(x => x.Value > 0).OrderByDescending(x => x.Value).ThenByDescending(x => x.Key.Lv[7]).FirstOrDefault(); return t.Key; };
    foreach (var x in kinds.Where(x => x.Value != "empty").OrderBy(x => x.Value == "haste" || x.Value == "ghaste" ? 0 : 1).ThenByDescending(x => x.Key)) { var s = best(x.Value); string w2 = s == null && then == null ? R.Second("SONGS", x.Key) : null; if (w2 != null) s = best(w2); if (s != null) { o[x.Key - 9] = s; have.Add(s); } }
    for (int i = 5; i >= 6 - room; i--) { string w; if (o[i] != null || (kinds.TryGetValue(i + 9, out w) && w == "empty")) continue; Spell s = null; if (then != null) foreach (var k in then) { s = best(k); if (s != null) break; }
      else { s = R.Songs.Select(n => all.FirstOrDefault(x => Eq(x.Name, n))).FirstOrDefault(x => x != null && ok(x)); if (s == null) s = all.Where(x => x.Good && x.Target == 41 && x.DurF > 0 && x.Has(11,0,1,15,59,2) && ok(x)).OrderByDescending(x => x.Lv[7]).FirstOrDefault(); }
      if (s == null) break; o[i] = s; have.Add(s); }
    return o; }
  /// What matters most in the Buff set: stats, then resists, then everything else. The number is the gem each one usually sits in, 0 for wherever there's room.
  static readonly string[] BuffOrder = {"6 hp","7 hp","1 str","2 sta","3 dex","4 agi","0 wits","5 multi","8 ac",  "13 magic","10 disease","9 poison","11 fire","7 cold",  "12 regen","5 haste","0 mana","0 ds","0 rune","0 cha"};
  public SetList BuffSet() {
    var z = Start("BUFF"); Picks(z); var mine = R.KindsFor("BUFF"); Func<string,int> on = r => z.L.G.Count(p => p != null && p.Why == Text(r));
    // choose first, in order of importance, until the gems run out. Then give each one its usual gem, or an open one
    int room = Enumerable.Range(1, z.N).Count(g => z.Free(g)), hps = on("hp"); var got = new List<KeyValuePair<int,Pick>>();
    foreach (var x in BuffOrder.Select(x => x.Split(' '))) { if (got.Count >= room) break; string r = x[1]; if (r == "hp" ? hps >= (x[0] == "6" ? 1 : 2) : on(r) > 0) continue;
      var s = Role(r).FirstOrDefault(c => !z.Used.Contains(c.Name) && !got.Any(p => p.Value.S == c || Clash(p.Value.S, c)) && !z.L.G.Any(p => p != null && Clash(p.S, c))); if (s == null) continue; if (r == "hp") hps++; got.Add(new KeyValuePair<int,Pick>(int.Parse(x[0]), new Pick { S = s, Why = Text(r) })); }
    var wait = new List<Pick>(); foreach (var p in got) if (z.Free(p.Key)) z.Put(p.Key, p.Value.S, p.Value.Why); else wait.Add(p.Value); foreach (var p in wait) z.Put(Enumerable.Range(1, z.N).First(g => z.Free(g)), p.S, p.Why);
    var a = z.L.G[5]; var h = z.L.G[6]; if (!mine.ContainsKey(6) && !mine.ContainsKey(7) && a != null && h != null && a.Why == "Health" && h.Why == "Health" && a.S.Has(1) && !h.S.Has(1)) { z.L.G[5] = h; z.L.G[6] = a; } // pure health in 6, skin in 7
    Learned(z.L); return z.L;
  }
  /// Pet spells in the bottom gems. Blank gems leave whatever is already loaded alone.
  public SetList PetSet() {
    var z = new Slotter { B = this, L = new SetList { Name = "PET" }, N = Is("BRD") ? R.Gems - AuraGems : R.Gems }; if (!Pets) return z.L; int off = z.N >= 14 ? 0 : z.N - 14; Always(z);
    var pets = Role("pet"); var best = pets.Where(s => Cls.Any(c => s.Lv[c] < 255 && s.Lv[c] - Math.Min(5, Rk(s) / 2) <= Level)).ToList(); int left = Many;
    // the strongest goes in gem 11, and the rest fill up from there; gems 9 and 12 to 14 are for what you cast on a pet
    foreach (int at in new[]{11, 10, 8, 7, 6, 5, 4, 3, 2, 1}) { if (left == 0) break; if (at + off < 1 || !z.Free(at + off)) continue; var p = best.FirstOrDefault(x => !z.Used.Contains(x.Name)); if (p == null) break; z.Put(at + off, p, "Pet"); left--; } if (best.Count == 0) return z.L;
    z.Try(9 + off, "petbuff"); z.Try(13 + off, "petheal"); z.Try(12 + off, "petproc", "petspeed", "petward"); z.Try(14 + off, "petspeed", "petward"); return z.L; }
  static readonly int[] Vision = {10,12,13,14,57,65,66,67,68,73,3,87,89};
  bool Want(Spell s) { return (!R.HasSeeInvis && s.Has(13)) || (!R.HasBreath && s.Has(14)) || (!R.HasLev && s.Has(57)) || (!R.HasSight && s.Has(65, 66)); }
  bool Coat(Spell s) { return s.Has(59) && s.Has(1) && s.Name.EndsWith("coat"); }
  public List<Pick> PermAll() {
    var c = Usable.Where(s => s.Good && s.DurF == 50 && s.Target == 6 && !SongOnly(s) && s.E.Count > 0 && (Want(s) || !s.E.All(e => Vision.Contains(e.Spa)))).ToList();
    c.RemoveAll(s => s.Has(58) && !s.Has(85,475));                // plain illusions and wolf forms
    c.RemoveAll(s => s.Has(33, 71, 74, 41, 40)); c.RemoveAll(s => s.Name.EndsWith(" Poison") || s.Name.EndsWith(" Venom")); // rogue weapon poisons
    // a buff an exaltation already gives, with the weaker versions of it
    foreach (var x in R.Extra) { Spell q; if (Every == null || !Every.TryGetValue(x, out q)) c.RemoveAll(s => Eq(s.Name, x)); else c.RemoveAll(s => Eq(s.Name, x) || Older(s, q)); }
    Spell av; bool avatar = Is("SHM") && Book.TryGetValue("Avatar", out av) && Can(av) && !Banned(av); // Avatar replaces the Rage line, but only once it can be cast
    if (Is("SHM")) c.RemoveAll(s => Rules.ShamanBeats.Contains(s.Name) && (avatar || s.Name == "Resistant Skin"));
    // a buff that loses takes its own older versions with it. When rank decides who wins, both stay
    foreach (var b in R.AllBeats) { var q = Pair(b); if (q == null || !c.Any(s => Eq(s.Name, q[0])) || R.AllBeats.Any(x => { var z = Pair(x); return z != null && Eq(z[0], q[1]) && Eq(z[1], q[0]); })) continue; var gone = c.FirstOrDefault(s => Eq(s.Name, q[1])); if (gone != null) c.RemoveAll(s => s == gone || !Eq(s.Name, q[0]) && Older(s, gone)); }
    if (c.Any(Coat)) c.RemoveAll(s => s.Name.EndsWith("Shielding") || s.Name == "O`Keil's Levity");
    c = c.OrderByDescending(s => s.LevelFor(Cls)).ToList(); var keep = new List<Spell>();
    foreach (var s in c) if (!keep.Any(k => Older(s, k))) { keep.RemoveAll(k => Older(k, s)); keep.Add(s); } // an upgraded older one can beat the newer one
    // letter the ones that cannot run together
    var res = new List<Pick>(); var left = new List<Spell>(keep); char L = 'A';
    foreach (var s in keep) { if (!left.Contains(s)) continue; var grp = new List<Spell>{s}; for (int i = 0; i < grp.Count; i++) foreach (var o in left.ToList()) if (!grp.Contains(o) && PermClash(grp[i], o)) grp.Add(o); if (grp.Count > 1) { foreach (var x in grp) { res.Add(new Pick{S=x,Why="Pick one "+L,Letter=L.ToString()}); left.Remove(x); } L++; } }
    foreach (var s in left) res.Add(new Pick { S = s, Why = "Permanent" });
    return res;
  }
  bool PermClash(Spell a, Spell b) { return a.E.Any(x => x.Spa != 57 && x.Spa != 14 && x.Spa != 58 && !NoStack.Contains(x.Spa) && b.E.Any(y => y.Slot == x.Slot && y.Spa == x.Spa)); }
  bool Older(Spell a, Spell k) { // k is the later version of a: covers the same effects at least as strongly
    var ea = a.E.Where(e => e.Spa != 10 && !NoStack.Contains(e.Spa)).ToList(); if (ea.Count == 0 || a.Has(85)) return false;
    return ea.All(x => k.E.Any(y => y.Slot == x.Slot && y.Spa == x.Spa && (Up(k, y) >= Up(a, x) || x.Spa == 50 || x.Spa == 65 || x.Spa == 148))); }
  /// One-spell sets (gate, invis...), always in the same gem.
  public List<SetList> SingleSets() { var l = new List<SetList>(); foreach (var q in new[]{"GATE|Gate","INVIS|Invisibility","IVU|Invisibility Versus Undead","IV2U|Invisibility to Undead","SOW|Spirit of Wolf"}) { var w = q.Split('|'); Spell s; if (w[0] == "INVIS" && R.Owns("Invisibility") || (w[0] == "IVU" || w[0] == "IV2U") && R.Owns("Invisible to undead") || w[0] == "SOW" && R.Owns("Spirit of Wolf")) continue; if (!Book.TryGetValue(w[1], out s) || !Can(s)) continue; var t = new SetList { Name = w[0] }; t.G[R.SingleGem - 1] = new Pick { S = s, Why = "Single" }; l.Add(t); } return l; }
  public SetList Perm() { var l = new SetList { Name = "PERM" }; int n = Is("BRD") ? R.Gems - AuraGems : R.Gems; var all = PermAll(); foreach (var kv in R.AlwaysFor("PERM")) { var p = all.FirstOrDefault(x => x.S.Name.Equals(kv.Key, StringComparison.OrdinalIgnoreCase)); if (p != null && kv.Value <= n && l.G[kv.Value - 1] == null) { l.G[kv.Value - 1] = p; all.Remove(p); } }
    int i = 0; foreach (var p in all) { while (i < n && l.G[i] != null) i++; if (i >= n) break; l.G[i] = p; } return l; }
}

/// Reads and rewrites only the [SpellLoadouts] part of a loadout file.
public static class Loadout {
  public static Dictionary<string,string[]> Read(string text, out Dictionary<string,string> sec) {
    var lines = text.Split(new[]{"\r\n"}, StringSplitOptions.None); int st = Array.IndexOf(lines, "[SpellLoadouts]"); sec = new Dictionary<string,string>(); var r = new Dictionary<string,string[]>();
    if (st < 0) return r; for (int i = st + 1; i < lines.Length && !lines[i].StartsWith("["); i++) { int q = lines[i].IndexOf('='); if (q > 0) sec[lines[i].Substring(0, q)] = lines[i].Substring(q + 1); }
    for (int k = 1; k <= 60; k++) { string v; if (sec.TryGetValue("SpellLoadout" + k + ".inuse", out v) && v == "1") { var s = new string[14]; for (int j = 0; j < 14; j++) { string x; s[j] = sec.TryGetValue("SpellLoadout" + k + ".slot" + (j + 1), out x) ? x : "-1"; } string n; sec.TryGetValue("SpellLoadout" + k + ".name", out n); n = n ?? ""; if (r.ContainsKey(n)) throw new Exception("This loadout has two spell sets both named \"" + n + "\". Rename or delete one in the game, then try again."); r[n] = s; } }
    return r;
  }
  public static string Write(string text, IEnumerable<SetList> sets, Rules R, string remove = null) {
    if (!text.Contains("\r\n")) throw new Exception("This loadout file isn't in the format I expect, so I left it alone.");
    Dictionary<string,string> sec; var cur = Read(text, out sec); int before = cur.Count;
    foreach (var k in Rules.Keys) { var at = R.Find(k, cur.Keys); if (at != null && R.IsOld(k, at)) { var v = cur[at]; cur.Remove(at); cur[R.NameOf(k)] = v; } } // renamed since last time
    foreach (var s in sets) { // keep the name already in use, so "PERMS" stays "PERMS" and the button still finds it
      var name = R.Find(s.Name, cur.Keys); if (name != null && R.IsOld(s.Name, name)) { cur.Remove(name); name = null; } name = name ?? R.NameOf(s.Name);
      cur[name] = s.G.Select(p => p == null ? "-1" : p.S.Id.ToString()).ToArray(); }
    if (remove != null) { var rm = R.Find(remove, cur.Keys); if (rm != null) cur.Remove(rm); }
    if (cur.Count > 60) throw new Exception("This loadout already has 60 spell sets, which is the most the game keeps.");
    var want = new Dictionary<string,string>(); var order = new List<string>(); int n = 0;
    Action<string,string> add = (k, v) => { want[k] = v; order.Add(k); };
    foreach (var kv in cur.OrderBy(x => x.Key, StringComparer.Ordinal)) { n++; add("SpellLoadout" + n + ".inuse", "1"); add("SpellLoadout" + n + ".name", kv.Key); for (int j = 0; j < 14; j++) add("SpellLoadout" + n + ".slot" + (j + 1), kv.Value[j]); }
    for (int k = n + 1; k <= 60; k++) { string v; if (sec.TryGetValue("SpellLoadout" + k + ".inuse", out v) && v == "1") add("SpellLoadout" + k + ".inuse", "0"); }
    var lines = text.Split(new[]{"\r\n"}, StringSplitOptions.None).ToList(); int st = lines.IndexOf("[SpellLoadouts]");
    if (st < 0) { int e0 = lines.Count; while (e0 > 0 && lines[e0 - 1] == "") e0--; lines.Insert(e0, "[SpellLoadouts]"); st = e0; }
    int en = st + 1; while (en < lines.Count && !lines[en].StartsWith("[")) en++; var seen = new HashSet<string>();
    for (int i = st + 1; i < en; i++) { int q = lines[i].IndexOf('='); if (q < 0) continue; var k = lines[i].Substring(0, q); string v; if (want.TryGetValue(k, out v)) { lines[i] = k + "=" + v; seen.Add(k); } }
    int ins = en; while (ins > st + 1 && lines[ins - 1] == "") ins--; lines.InsertRange(ins, order.Where(k => !seen.Contains(k)).Select(k => k + "=" + want[k]));
    return string.Join("\r\n", lines.ToArray());
  }
  static string Outside(string t) { var sb = new StringBuilder(); bool on = false; foreach (var l in t.Split(new[]{"\r\n"}, StringSplitOptions.None)) { if (l.StartsWith("[")) on = l == "[SpellLoadouts]"; if (!on) sb.Append(l).Append('\n'); } return sb.ToString().TrimEnd('\n'); }
  /// Back up, write, then read it back. Returns the backup path.
  /// Set by the program: true when the running game has already read this loadout. Nothing is ever written to it then.
  public static Func<string,bool> Blocked = f => false; public static Action<string> Wrote = f => { };
  public const string BlockedText = "The game has already read this loadout, so it wasn't saved. Close the game completely and try again.";
  public static string Save(string file, List<SetList> sets, string backupDir, Rules R, Func<string,string> buttons = null, string remove = null, bool barsOnly = false) { if (Blocked(file)) throw new Exception(BlockedText);
    var old = File.ReadAllBytes(file); var text = Data.L1.GetString(old); if (buttons != null) text = buttons(text); var neu = barsOnly ? text : Write(text, sets, R, remove);
    if (Outside(text) != Outside(neu)) throw new Exception("Safety check failed: something other than spell sets would have changed. Nothing was saved.");
    Directory.CreateDirectory(backupDir); var bak = Path.Combine(backupDir, DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + " " + Path.GetFileName(file)); for (int n = 2; File.Exists(bak); n++) bak = Path.Combine(backupDir, DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + " (" + n + ") " + Path.GetFileName(file)); /* two saves in one second */ File.WriteAllBytes(bak, old);
    if (!File.ReadAllBytes(bak).SequenceEqual(old)) throw new Exception("The backup didn't copy correctly, so nothing was saved.");
    var bytes = Data.L1.GetBytes(neu);
    if (Blocked(file)) throw new Exception(BlockedText); try { File.WriteAllBytes(file, bytes); if (!File.ReadAllBytes(file).SequenceEqual(bytes)) throw new Exception("The file didn't save correctly."); }
    catch (Exception e) { try { File.WriteAllBytes(file, old); } catch { throw new Exception(e.Message + "\nI couldn't put the old file back. Your backup is here:\n" + bak); } throw new Exception(e.Message + "\nYour old file was put back."); }
    Wrote(file); return bak;
  }
}
}
