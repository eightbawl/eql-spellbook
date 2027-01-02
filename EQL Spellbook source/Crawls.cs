using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text.RegularExpressions; using System.Threading;
namespace EqlSets {
/// The last dungeon crawl, and whether the player can still set the XP bar for it. Was and WasN are what this zone was thought to pay before the click.
class CrawlEnd { public long T; public string Zone = ""; public int Lv, Lo; public double Before, After, Was = -1; public int WasN; public bool Sure, Shut; public DateTime Click = DateTime.MinValue; }
/// What a dungeon crawl pays. The game never says how much it was, so the program goes by what each zone and difficulty has paid before, and learns from where the player sets the bar.
public static class CrawlPay {
  /// How much bigger each level is than the one before it, from level 3 to 55.
  static readonly double[] Grow = {1.00, 1.08, 1.35, 1.48, 1.33, 1.36, 1.31, 1.27, 1.16, 1.19, 1.21, 1.17, 1.12, 1.14, 1.15, 1.12, 1.15, 1.13, 1.14, 1.13, 1.12, 1.08, 1.12, 1.08, 1.08, 1.08, 1.11, 1.11, 1.06, 1.08, 1.07, 1.07, 1.13, 1.10, 1.12, 1.12, 1.12, 1.10, 1.10, 1.09, 1.13, 1.13, 1.10, 1.12, 1.14, 1.13, 1.10, 0.93, 1.13, 1.13, 1.13, 1.14, 1.13};
  static readonly double[] size = Sizes(); static double[] Sizes() { var s = new double[56]; s[0] = s[1] = s[2] = 1; for (int i = 3; i < 56; i++) s[i] = s[i - 1] * Grow[i - 3]; double k = s[40]; for (int i = 0; i < 56; i++) s[i] /= k; return s; }
  /// The size of a level, where level 40 is 1.
  public static double Size(int lv) { return size[Math.Max(1, Math.Min(55, lv))]; }
  /// What crawls have paid, as a percent of level 40.
  static readonly Dictionary<string,double> Known = new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase) { {"Befallen (Refined)", 3.2}, {"Castle of Mistmoore", 5.8}, {"Clan Crushbone (Refined)", 1.1}, {"Karnor's Castle (Refined)", 17.6}, {"Kedge Keep", 17.7}, {"Kedge Keep (Refined)", 26.5}, {"Nagafen's Lair", 9.2}, {"Najena", 6.6}, {"Najena (Refined)", 7.3}, {"Nektropos Castle", 48.4}, {"New Sebilis Expedition (Refined)", 0.1}, {"Plane of Fear", 46.4}, {"Plane of Fear (Refined)", 59.2}, {"Plane of Hate", 58.4}, {"Plane of Hate (Refined)", 81.9}, {"Ruins of Old Guk", 17.4}, {"Ruins of Old Guk (Refined)", 15.4}, {"Ruins of Old Paineel", 106.5}, {"Ruins of Sebilis", 41.7}, {"Ruins of Sebilis (Refined)", 57.9}, {"Temple of Droga (Refined)", 26.0} };
  static readonly string[] Hard = {"", " (Awakened)", " (Adaptive)", " (Fused)", " (Refined)"}; static readonly double[] More = {1, 1.1, 1.2, 1.3, 1.4};
  /// What this zone pays, as a percent of level 40, or 0 when there's nothing to go by. Learned comes first. Another difficulty of the same zone is the next best thing.
  public static double Of(string zone, Dictionary<string,double[]> learned) { double[] l; double v; if (learned.TryGetValue(zone, out l)) return l[0]; if (Known.TryGetValue(zone, out v)) return v; int me = 0; for (int i = 1; i < 5; i++) if (zone.EndsWith(Hard[i], StringComparison.Ordinal)) me = i; string name = zone.Substring(0, zone.Length - Hard[me].Length); foreach (bool mine in new[]{true, false}) foreach (int i in Enumerable.Range(0, 5).OrderBy(i => Math.Abs(i - me))) if (mine ? learned.TryGetValue(name + Hard[i], out l) : Known.TryGetValue(name + Hard[i], out v)) return (mine ? l[0] : v) / More[i] * More[me]; return 0; }
  /// The same, as a percent of this level.
  public static double At(string zone, int lv, Dictionary<string,double[]> learned) { double v = Of(zone, learned); return v <= 0 ? 20 : v / Size(lv); }
}
}
