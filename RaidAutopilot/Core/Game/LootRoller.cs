using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using System.Runtime.InteropServices;
using System.Text;
using Item = Lumina.Excel.Sheets.Item;
using ObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;

namespace RaidAutopilot.Core.Game;

// AwaitingRoll: still ours to answer. Settled: answered, or never ours to answer.
internal readonly record struct LootEntry(uint Index, uint ItemId, bool Weekly, bool CanNeed, bool CanGreed, bool AwaitingRoll);

internal static unsafe class LootRoller
{
    // The game's own roll function; FFXIVClientStructs does not expose it. Same signature LazyLoot scans for.
    private const string RollSignature = "41 83 F8 ?? 0F 83 ?? ?? ?? ?? 48 89 5C 24 08";

    private const uint HighQualityOffset = 1_000_000;
    private const uint NoChest = 0xE000_0000;

    // The native function returns a one-byte bool; its value says nothing useful about the roll.
    private delegate byte RollItemDelegate(Loot* loot, RollResult option, uint index);

    private static RollItemDelegate? rollItem;
    private static bool resolved;

    public static bool Available
    {
        get
        {
            if (!resolved)
            {
                resolved = true;
                if (Svc.SigScanner.TryScanText(RollSignature, out var address))
                {
                    rollItem = Marshal.GetDelegateForFunctionPointer<RollItemDelegate>(address);
                }
                else
                {
                    RunLog.Warning("The game's loot roll function was not found; loot is left for you to roll on.");
                }
            }

            return rollItem != null;
        }
    }

    public static List<LootEntry> Read()
    {
        var entries = new List<LootEntry>();
        var loot = Loot.Instance();
        if (loot == null)
        {
            return entries;
        }

        var items = loot->Items;
        for (var index = 0; index < items.Length; index++)
        {
            ref var item = ref items[index];
            if (item.ItemId == 0 || item.ChestObjectId is 0 or NoChest)
            {
                continue;
            }

            var rollable = item.LootMode is LootMode.Normal or LootMode.GreedOnly;
            var canNeed = rollable && item.LootMode == LootMode.Normal && item.RollState == RollState.UpToNeed;
            var canGreed = rollable && item.RollState is RollState.UpToNeed or RollState.UpToGreed;
            var awaiting = rollable && item.RollResult == RollResult.UnAwarded && item.RollState is RollState.UpToNeed or RollState.UpToGreed or RollState.UpToPass;
            entries.Add(new LootEntry((uint)index, item.ItemId % HighQualityOffset, item.WeeklyLootItem, canNeed, canGreed, awaiting));
        }

        return entries;
    }

    public static void Roll(uint index, RollAction action)
    {
        if (!Available || action == RollAction.None)
        {
            return;
        }

        var option = action switch
        {
            RollAction.Need => RollResult.Needed,
            RollAction.Greed => RollResult.Greeded,
            _ => RollResult.Passed,
        };
        rollItem!(Loot.Instance(), option, index);
    }

    public static IGameObject? UnopenedChest()
        => Svc.Objects.FirstOrDefault(candidate => candidate.ObjectKind == ObjectKind.Treasure && candidate.IsTargetable && !IsOpened(candidate));

    public static string ItemName(uint itemId)
        => Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId)?.Name.ExtractText() is { Length: > 0 } name ? name : $"item {itemId}";

    // Every occupied slot of the loot window exactly as the game holds it, for the log.
    public static string Dump()
    {
        var loot = Loot.Instance();
        if (loot == null)
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        var items = loot->Items;
        for (var index = 0; index < items.Length; index++)
        {
            ref var item = ref items[index];
            if (item.ItemId == 0)
            {
                continue;
            }

            text.Append(text.Length == 0 ? string.Empty : "; ")
                .Append($"#{index} {ItemName(item.ItemId % HighQualityOffset)} x{item.ItemCount} chest={item.ChestObjectId:X} weekly={item.WeeklyLootItem} state={item.RollState} result={item.RollResult} mode={item.LootMode}");
        }

        return text.ToString();
    }

    public static string DumpCoffers()
    {
        var text = new StringBuilder();
        foreach (var candidate in Svc.Objects)
        {
            if (candidate.ObjectKind != ObjectKind.Treasure)
            {
                continue;
            }

            var treasure = (Treasure*)candidate.Address;
            text.Append(text.Length == 0 ? string.Empty : "; ")
                .Append($"{candidate.EntityId:X} base={candidate.BaseId} kind={treasure->CofferKind} state={treasure->State} flags={treasure->Flags} targetable={candidate.IsTargetable} holds=[");
            var held = treasure->LootableItemIds;
            for (var index = 0; index < treasure->ItemCount && index < held.Length; index++)
            {
                text.Append(index == 0 ? string.Empty : ", ").Append(ItemName(held[index] % HighQualityOffset));
            }

            text.Append(']');
        }

        return text.ToString();
    }

    private static bool IsOpened(IGameObject chest) => ((Treasure*)chest.Address)->Flags.HasFlag(Treasure.TreasureFlags.Opened);

    public static void Open(IGameObject chest)
        => TargetSystem.Instance()->InteractWithObject((GameObject*)chest.Address, false);
}
