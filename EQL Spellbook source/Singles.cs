using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
partial class Main {
  static readonly string[] OneSpell = {"GATE","INVIS","IVU","IV2U","SOW"};
  /// Single-spell sets in this file that aren't in the chosen gem. A set with more than one spell in it is never touched.
  static List<SetList> Misplaced(string text, Rules r, int gem) { var l = new List<SetList>(); Dictionary<string,string> z; var have = Loadout.Read(text, out z);
    foreach (var k in OneSpell) { var at = r.Find(k, have.Keys); if (at == null) continue; var on = Enumerable.Range(0, 14).Where(i => have[at][i] != "-1").ToArray(); int id; if (on.Length != 1 || on[0] == gem - 1 || !int.TryParse(have[at][on[0]], out id) || id < 1) continue; var s = new SetList { Name = k }; s.G[gem - 1] = new Pick { S = new Spell { Id = id } }; l.Add(s); } return l; }
  /// After setup: offer to move the single-spell sets already in the loadouts to the gem that was picked. Asks once for each answer.
  void MoveSingles() { int gem = rules.SingleGem; string key = "singleask." + Who; if (st[key] == gem.ToString()) return;
    try { var todo = new List<string>(); var names = new List<string>(); foreach (var f in Directory.GetFiles(dir, Who + "_LO*.ini").Where(f => LoRx.IsMatch(Path.GetFileName(f)))) { var l = Misplaced(Data.L1.GetString(File.ReadAllBytes(f)), Eff(int.Parse(LoRx.Match(Path.GetFileName(f)).Groups[2].Value)), gem); if (l.Count == 0) continue; todo.Add(f); foreach (var s in l) if (!names.Contains(rules.NameOf(s.Name))) names.Add(rules.NameOf(s.Name)); }
      if (todo.Count == 0) { st[key] = gem.ToString(); st.Save(); return; }
      var a = MessageBox.Show(this, "You picked gem " + gem + " for single-spell sets. " + (todo.Count == 1 ? "One loadout has" : todo.Count + " loadouts have") + " some in a different gem:\n\n" + string.Join(", ", names.ToArray()) + "\n\nMove them to gem " + gem + " now?\n\nThe spells stay the same, only the gem changes. Sets with more than one spell aren't touched, and each loadout is backed up first.", "Move single-spell sets", MessageBoxButtons.YesNo, MessageBoxIcon.Question); st[key] = gem.ToString(); st.Save(); if (a != DialogResult.Yes) return; if (!Closed()) { st[key] = ""; st.Save(); Say("Your single-spell sets weren't moved. You'll be asked again after your next setup.", Th.HueInk); return; }
      int n = 0; try { foreach (var f in todo) { var r = Eff(int.Parse(LoRx.Match(Path.GetFileName(f)).Groups[2].Value)); Loadout.Save(f, Misplaced(Data.L1.GetString(File.ReadAllBytes(f)), r, gem), BakDir, r); n++; } lastBak = null; many.Clear(); Say("Moved your single-spell sets to gem " + gem + " in " + n + (n == 1 ? " loadout" : " loadouts") + ". You can log in now.", Th.Ok); }
      catch (Exception e) { st[key] = ""; st.Save(); lastBak = null; many.Clear(); MessageBox.Show(this, e.Message + "\n\n" + n + " loadouts were changed before this happened.", Text); } }
    catch (Exception e) { MessageBox.Show(this, e.Message, Text); } }
}
}
