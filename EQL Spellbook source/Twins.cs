using System; using System.Collections.Generic; using System.Linq;
namespace EqlSets {
/// "Burnout IV" in the log can be the spell with that name, or Burnout at rank 4. This works out which one it was.
public class Twins {
  /// Every spell in the player's own book.
  public static volatile HashSet<string> Mine = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  public static void Own(IEnumerable<string> book) { Mine = new HashSet<string>(book, StringComparer.OrdinalIgnoreCase); }
  readonly HashSet<string> gems = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string lo = ""; int level;
  /// A SYNC on another loadout, or logging in: what was in the gems and the level don't count anymore.
  public void Moved(string where) { if (where != "" && where == lo) return; lo = where; gems.Clear(); level = 0; }
  public void Level(int n) { level = n; }
  /// The game leaves the rank off these two lines, so they say which spell it really is.
  public void In(string spell) { gems.Add(spell); } public void Out(string spell) { gems.Remove(spell); }
  /// 1: the spell with the number in its name. 2: the other one, at that rank. 0: can't tell.
  public int Pick(string full, int fullLevel, string bare) { var m = Mine; bool a = m.Contains(full), b = m.Contains(bare); if (a != b) return a ? 1 : 2; if (!b) return 1; bool x = gems.Contains(full), y = gems.Contains(bare); if (x != y) return x ? 1 : 2; return level > 0 && level < fullLevel ? 2 : 0; }
}
}
