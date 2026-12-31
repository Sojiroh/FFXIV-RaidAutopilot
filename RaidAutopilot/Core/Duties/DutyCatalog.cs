using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace RaidAutopilot.Core.Duties;

// Every duty of the Normal Raids roulette, read from the game's own sheets so new tiers appear without an update.
internal static class DutyCatalog
{
    private const byte InstanceContentLink = 1;

    private static IReadOnlyList<RaidDuty>? duties;
    private static IReadOnlyList<RaidTier>? tiers;

    public static IReadOnlyList<RaidDuty> Duties => duties ??= Load();

    public static IReadOnlyList<RaidTier> Tiers => tiers ??= RaidTiers.Group(Duties);

    public static RaidDuty? ById(uint id) => Duties.FirstOrDefault(duty => duty.Id == id);

    public static RaidDuty? ByTerritory(uint territoryId) => Duties.FirstOrDefault(duty => duty.TerritoryId == territoryId);

    private static List<RaidDuty> Load()
    {
        var result = new List<RaidDuty>();
        foreach (var row in Svc.Data.GetExcelSheet<ContentFinderCondition>())
        {
            if (!row.NormalRaidRoulette || row.ContentLinkType != InstanceContentLink)
            {
                continue;
            }

            var name = row.Name.ExtractText();
            if (name.Length == 0)
            {
                continue;
            }

            result.Add(new RaidDuty(
                row.RowId,
                char.ToUpperInvariant(name[0]) + name[1..],
                row.TerritoryType.RowId,
                row.Content.RowId,
                row.ClassJobLevelRequired,
                row.ItemLevelRequired));
        }

        return result;
    }
}
