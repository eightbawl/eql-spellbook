using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Windows.Forms;
namespace EqlSets {
/// Undo for a change that went into more than one loadout.
partial class Main {
  class Kept { public string File, Bak; public byte[] New; public Dictionary<string,string> Rec = new Dictionary<string,string>(); }
  List<Kept> many = new List<Kept>(); static readonly string[] FourKeys = {"BATTLE","BUFF","PERM","PET"};
  /// Puts back every loadout from the last save of more than one.
  void UndoMany() { if (!Closed(many.Select(k => k.File).ToArray())) return; Stash(); try { var ch = many.Where(k => !File.ReadAllBytes(k.File).SequenceEqual(k.New)).ToList(); if (ch.Count > 0 && MessageBox.Show(this, (ch.Count == 1 ? "One of those loadouts has" : ch.Count + " of those loadouts have") + " changed since you saved, probably because you played. Undo would also lose those changes. Go ahead?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return; int n = many.Count; foreach (var k in many.ToList()) { if (Locked(k.File)) throw new Exception(Loadout.BlockedText); var when = File.GetLastWriteTimeUtc(k.File); File.Copy(k.Bak, k.File, true); File.SetLastWriteTimeUtc(k.File, Path.GetFileName(k.File).StartsWith("UI_", StringComparison.OrdinalIgnoreCase) ? when : DateTime.UtcNow); Wrote(k.File); foreach (var x in k.Rec) Back(x); many.Remove(k); } TintBack(); st.Save(); shownLo = 0; Recall(); Say(n == 1 ? "Put back the way it was before the last save." : "Put " + n + " loadouts back the way they were before the last save.", Th.Ok); } catch (Exception e) { MessageBox.Show(this, e.Message, Text); } Refresh2(); }
}
}
