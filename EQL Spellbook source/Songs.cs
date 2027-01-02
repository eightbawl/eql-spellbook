using System; using System.Collections.Generic; using System.Drawing; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Song sets for a bard's Symphonic Aura. They're custom sets that only use gems 9 to 14, and each loadout can have one built into its Battle set.
/// A check box that can be grayed out and still be read. Windows draws a disabled one in black, which can't be seen on a dark window.
class GrayBox : CheckBox {
  bool gray; public bool Gray { get { return gray; } set { if (gray == value) return; gray = value; AutoCheck = !value; TabStop = !value; Invalidate(); } }
  protected override void OnPaint(PaintEventArgs e) { if (!gray) { base.OnPaint(e); return; } var g = e.Graphics; g.Clear(BackColor); int b = Th.Z(13), y = (Height - b) / 2; var c = Color.FromArgb(112, 117, 128); using (var p = new Pen(c)) g.DrawRectangle(p, 0, y, b - 1, b - 1);
    if (Checked) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using (var p = new Pen(c, Math.Max(1.6f, b / 7f))) g.DrawLines(p, new[]{new PointF(b * .22f, y + b * .5f), new PointF(b * .42f, y + b * .7f), new PointF(b * .78f, y + b * .27f)}); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default; }
    TextRenderer.DrawText(g, Text, Font, new Rectangle(b + Th.Z(2), 0, Width - b, Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix); }
}
partial class Main {
  string SongKey(int n) { return "aura." + Who + "." + n; }
  /// False only when the loadout's classes are known and none of them is a bard.
  bool BardIn(int n) { var k = TrioOf(n); return k.Length == 0 || k.Contains("BRD"); }
  bool BardNow { get { return mine != null && Lo > 0 && Codes(new[]{c1.Text, c2.Text, c3.Text}).Contains("BRD"); } }
  /// The songs a loadout uses: one of the four lists, or a set the player made with its own button. Null means no songs.
  Custom SongSetOf(int n) { var k = st[SongKey(n)]; return k == "" ? null : QuadSet(k) ?? PickSet(k) ?? customs.FirstOrDefault(c => c.Song && c.Key == k && c.In(Who, n)); }
  /// "Let the program pick": songs for a group or for soloing, chosen again each time for the loadout's level and ranks.
  const string PickKey = "PICK:"; Custom PickSet(string k) { return k == PickKey + "group" ? new Custom { Key = k, Who = Who, Name = "Group picks", Song = true, Ready = "group" } : k == PickKey + "solo" ? new Custom { Key = k, Who = Who, Name = "Solo picks", Song = true, Ready = "solo" } : null; }
  /// True while the songs on screen are still the program's own, so new ones can take their place.
  bool SongsMine(Builder b) { var k = st[SongKey(Lo)]; var s = QuadSet(k); var q = s == null ? null : QuadIn(s); return b != null && pB.L != null && (k.StartsWith(PickKey) || q != null && q.ByType) && b.Is("BRD") && b.SongPick != null && b.SongPick.SequenceEqual(pB.L.G.Skip(8).Take(6).Select(p => p == null ? null : p.S.Name)); }
  /// Tells a builder which songs this loadout uses.
  void Songs(Builder b, int n) { if (b != null) { b.BladeOn = st[BladeKey(n)] != "0"; b.Many = PetsIn(n); } if (b == null || !b.Is("BRD")) return; var c = SongSetOf(n); if (c != null) Fresh(c, b); b.SongPick = c == null ? null : c.Gems.Skip(8).Take(6).ToArray(); }
  /// A ready-made set picks its songs again for whoever is singing. Once the player changes a song it's theirs, and stays put.
  void Fresh(Custom c, Builder b) { if (b == null || !b.Is("BRD")) return; var q = QuadIn(c); if (q != null && !q.ByType) { for (int i = 0; i < 6; i++) c.Gems[8 + i] = q.Songs[i]; return; } if (q == null && c.Ready == "") return; var s = q != null ? b.TypeSongs(q.Kind, q.Kind2) : b.ReadySongs(c.Ready); for (int i = 0; i < 6; i++) c.Gems[8 + i] = s[i] == null ? null : s[i].Name; }
  void Own(Custom c) { if (c.Ready == "") return; Fresh(c, Bld()); c.Ready = ""; }
  void AddSongs(string ready = "") { if (!BardNow) return; if (Bld() == null) { Say("Pick this loadout's level first, so the program knows which songs you can sing.", Th.HueInk); return; } int had = customs.Count; asSongs = true; asReady = ready; try { AddCustom(); } finally { asSongs = false; asReady = ""; } if (customs.Count == had) return; var c = customs.Last(); if (st[SongKey(Lo)] == "" && MessageBox.Show(this, "Use " + c.Name + " in loadout " + Lo + "'s Battle set too?\n\nYour Battle set then loads these songs. You can change that any time: click Suggest Set on the Battle set and pick a song set.", "Song set", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) UseSongs(c); }
  /// A new song set starts with the songs already in the Battle set, so there's something to change.
  string StartSongs(Custom c) { if (c.Ready != "") { Fresh(c, Bld()); return " Its songs change by themselves as you level or learn new ones, until you change one yourself."; } var l = pB.L; if (l == null) return ""; int n = 0; for (int i = 8; i < 14; i++) if (l.G[i] != null && Builder.AuraOk(l.G[i].S)) { c.Gems[i] = l.G[i].S.Name; n++; } return n > 0 ? " It starts with the songs in your Battle set." : ""; }
  /// What each song does, for the list you pick from.
  Dictionary<string,string> SongJobs() { var b = Bld(); var d = new Dictionary<string,string>(); if (b != null) foreach (var s in mine.Values.Where(Builder.AuraOk)) { var t = string.Join(", ", b.About(s).Split('\n').Skip(2).Where(x => x.StartsWith("  ")).Select(x => x.Trim()).ToArray()); d[s.Name] = (s.Target == 6 ? "Self only. " : "") + (t != "" ? t : s.Good ? "Song" : "Hits nearby enemies"); } return d; }
  // ---- the Spellblade box: remembered for each loadout, and on unless the player unticks it ----
  GrayBox bladeBox; bool bladeSet; const string BladeIs = "Spellblade is an invocation. While it's on, hitting with your weapon can set off the spell in gem 1.\n", BladeTip = BladeIs + "Tick this and the program only suggests gem 1 spells that work with it. You can still put any spell there yourself."; string BladeKey(int n) { return "blade." + Who + "." + n; }
  CheckBox BladeBox() { bladeBox = new GrayBox { Text = "Spellblade", Checked = true, Gray = true, AutoSize = true, Margin = new Padding(Th.Z(8), Th.Z(6), 0, 0) }; Th.Tip(bladeBox, BladeTip);
    bladeBox.CheckedChanged += (s, e) => { if (bladeSet || Lo == 0) return; bool on = bladeBox.Checked; st[BladeKey(Lo)] = on ? "" : "0"; st.Save(); if (B != null) { B.BladeOn = on; if (pB.L != null) pB.Show(pB.L, B); } Say(on ? "Gem 1 suggestions on loadout " + Lo + " only use spells that work with Spellblade. Click Suggest All Spells for new picks." : "Gem 1 suggestions on loadout " + Lo + " can be any spell. Click Suggest All Spells for new picks.", Th.Ink); }; return bladeBox; }
  /// Grayed out and unticked on a loadout without one of those classes. The player's own choice is kept for when it has one again.
  void BladeLook() { if (bladeBox == null) return; bool can = Lo > 0 && new[]{c1, c2, c3}.Any(c => c.Text == "Ranger" || c.Text == "Beastlord" || c.Text == "Paladin" || c.Text == "Shadow Knight"), on = can && st[BladeKey(Lo)] != "0"; if (petsIn != null) { int w = !pets.Checked ? 0 : Lo > 0 ? PetsIn(Lo) : 3; petsSet = true; if (petsIn.SelectedIndex != w) petsIn.SelectedIndex = w; petsSet = false; petsIn.Enabled = !busy; } bladeSet = true; if (bladeBox.Checked != on) bladeBox.Checked = on; bladeSet = false; if (bladeBox.Gray != !can) { bladeBox.Gray = !can; Th.Tip(bladeBox, can ? BladeTip : BladeIs + "It takes a ranger, beastlord, paladin or shadow knight, and this loadout doesn't have one."); } bladeBox.Enabled = !busy || !can; }
  // ---- how many pets go in the Pet set, remembered for each loadout ----
  ComboBox petsIn; bool petsSet; string PetsKey(int n) { return "petcount." + Who + "." + n; }
  int PetsIn(int n) { int v; return int.TryParse(st[PetsKey(n)], out v) && v >= 1 && v <= Builder.MostPets ? v : 3; }
  /// The number beside PET. 0 means this loadout doesn't use pets at all.
  void PetsBox(FlowLayoutPanel r) { var l = Th.Lbl("Pets", Th.Dim, 9.5f); l.Margin = new Padding(Th.Z(8), Th.Z(7), Th.Z(3), 0); petsIn = new Quiet { DropDownStyle = ComboBoxStyle.DropDownList, Width = Th.Z(48), Margin = new Padding(0, Th.Z(3), 0, 0), MaxDropDownItems = 20, AccessibleName = "Pets" }; for (int i = 0; i <= Builder.MostPets; i++) petsIn.Items.Add(i.ToString()); petsIn.SelectedIndex = 3; r.Controls.Add(l); r.Controls.Add(petsIn);
    string tip = "How many pets do you want in this loadout's Pet set?\nSuggest All Spells finds that many of your best ones, so you have a few to pick from in game. The strongest goes in gem 11.\n0 means this loadout doesn't use pets, so they stay out of the Battle set too."; Th.Tip(petsIn, tip); Th.Tip(l, tip);
    petsIn.SelectedIndexChanged += (s, e) => { if (petsSet || Lo == 0) return; int m = petsIn.SelectedIndex; bool was = loading; loading = true; pets.Checked = m > 0; loading = was; if (m > 0) st[PetsKey(Lo)] = m.ToString(); Remember(); st.Save(); tmp = null; if (B != null) { B.Pets = m > 0; if (m > 0) B.Many = m; B.Prepare(); } Say(m == 0 ? "Loadout " + Lo + " won't use pets. Click Suggest All Spells for sets without them." : "Click Suggest Set beside " + rules.NameOf("PET") + " to put your best " + (m == 1 ? "pet" : m + " pets") + " in it.", Th.Ink); }; }
  void SongLook() { BladeLook(); }
  /// Puts a list of songs in this loadout's Battle set. Null takes the songs out.
  void UseSongs(Custom c) { st[SongKey(Lo)] = c == null ? NoSongs : c.Key; st.Save(); Again(); bool pick = c != null && c.Key.StartsWith(PickKey); if (pick) { Fresh(c, Bld()); if (Bld() != null && c.Gems.All(x => x == null)) { Say("You don't have any songs this loadout can use in gems 9 to 14 yet. They'll fill in as you learn some.", Th.HueInk); Refresh2(); return; } } Say((c == null ? "Gems 9 to 14 are empty on this loadout now." : pick ? "The program picked your " + c.Ready + " songs for gems 9 to 14." : c.Name + " is in this loadout's Battle set now.") + (B == null ? " Click Suggest All Spells to see it." : " Click Save This Loadout to update the game."), Th.Ok); Refresh2(); }
  /// Refreshes the songs in the Battle set on screen. Gems 1 to 8 aren't touched.
  void Again() { tmp = null; if (B == null || pB.L == null) return; Songs(B, Lo); B.AuraInto(pB.L); pB.Show(pB.L, B); if (Any(pB.L)) pB.On.Checked = true; }
  void SongsChanged(Custom c) { if (c.Song && SongSetOf(Lo) == c) Again(); }
  void DropSongs(Custom c) { foreach (var n in LoFiles().Keys.ToList()) if (st[SongKey(n)] == c.Key) st[SongKey(n)] = ""; st.Save(); Again(); }
}
}
