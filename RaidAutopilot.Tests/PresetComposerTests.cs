using RaidAutopilot.Core.Combat;
using System.Text.Json.Nodes;
using Xunit;

namespace RaidAutopilot.Tests;

public class PresetComposerTests
{
    private const string Whm = "BossMod.Autorotation.xan.WHM";

    private const string Rotations = """
        {"Name":"VBM Default","Modules":{
          "BossMod.Autorotation.xan.WHM":[{"Track":"Buffs","Option":"Automatic"},{"Track":"Buffs","Option":"Delay","Mod":"Shift, Ctrl"}]}}
        """;

    private const string Ai = """
        {"Name":"VBM AI","Modules":{
          "BossMod.Autorotation.MiscAI.AutoTarget":[{"Track":"Retarget","Option":"Hostiles"},{"Track":"FATE","Option":"Enabled"}],
          "BossMod.Autorotation.xan.HealerAI":[{"Track":"Raise","Option":"Swiftcast"},{"Track":"RaiseTargets","Option":"Alliance"},{"Track":"Heal","Option":"Enabled"}],
          "BossMod.Autorotation.xan.TankAI":[{"Track":"Stance","Option":"Enabled"},{"Track":"Stance","Option":"LeechMode","Mod":"Alt"},{"Track":"Ranged GCD","Option":"Enabled"}]}}
        """;

    private static JsonObject Modules(RaiseMode raise = RaiseMode.SwiftcastOnly)
    {
        var preset = JsonNode.Parse(PresetComposer.Compose(Rotations, Ai, raise)!)!;
        Assert.Equal(PresetComposer.PresetName, (string?)preset["Name"]);
        return preset["Modules"]!.AsObject();
    }

    private static string[] Options(JsonObject modules, string module, string track)
        => modules[module]!.AsArray()
            .Where(setting => (string?)setting!["Track"] == track && setting["Mod"] is null)
            .Select(setting => (string)setting!["Option"]!)
            .ToArray();

    [Fact]
    public void CarriesEveryModuleOfBothDefaults()
    {
        var modules = Modules();

        Assert.Equal(4, modules.Count);
        Assert.Equal(2, modules[Whm]!.AsArray().Count);
        Assert.Equal(["Enabled"], Options(modules, PresetComposer.HealerAi, "Heal"));
        Assert.Equal(["Enabled"], Options(modules, PresetComposer.TankAi, "Ranged GCD"));
    }

    [Fact]
    public void TargetsAnythingTheBossModuleWantsButNoFates()
    {
        var modules = Modules();

        Assert.Equal(["Always"], Options(modules, PresetComposer.AutoTarget, "Retarget"));
        Assert.Empty(Options(modules, PresetComposer.AutoTarget, "FATE"));
    }

    [Fact]
    public void StanceStartsOffAndTheUsersModifierBindingSurvives()
    {
        var stance = Modules()[PresetComposer.TankAi]!.AsArray().Where(setting => (string?)setting!["Track"] == "Stance").ToList();

        Assert.Equal(2, stance.Count);
        Assert.Contains(stance, setting => (string?)setting!["Option"] == "Disabled" && setting["Mod"] is null);
        Assert.Contains(stance, setting => (string?)setting!["Option"] == "LeechMode" && (string?)setting["Mod"] == "Alt");
    }

    [Theory]
    [InlineData(RaiseMode.SwiftcastOnly, "Swiftcast")]
    [InlineData(RaiseMode.AllowHardcast, "Slowcast")]
    [InlineData(RaiseMode.Never, "None")]
    public void RaisesPartyMembersTheWayTheSettingSays(RaiseMode mode, string option)
    {
        var modules = Modules(mode);

        Assert.Equal([option], Options(modules, PresetComposer.HealerAi, "Raise"));
        Assert.Equal(["Party"], Options(modules, PresetComposer.HealerAi, "RaiseTargets"));
    }

    private static JsonObject Movement(MovementStyle style)
    {
        var preset = JsonNode.Parse(PresetComposer.ComposeMovement(style, Ai)!)!;
        Assert.Equal(PresetComposer.PresetName, (string?)preset["Name"]);
        return preset["Modules"]!.AsObject();
    }

    [Theory]
    [InlineData(MovementStyle.Healer, "20")]
    [InlineData(MovementStyle.Ranged, "15")]
    [InlineData(MovementStyle.Melee, "2.6")]
    [InlineData(MovementStyle.Tank, "2.6")]
    public void TheMovementPresetWalksAndStaysInReachOfTheTarget(MovementStyle style, string reach)
    {
        var modules = Movement(style);

        Assert.Equal([reach], Options(modules, PresetComposer.StayCloseToTarget, "range"));
        Assert.Equal(["Pathfind"], Options(modules, PresetComposer.NormalMovement, "Destination"));
        Assert.DoesNotContain(PresetComposer.HealerAi, modules.Select(module => module.Key));
        Assert.DoesNotContain(PresetComposer.AutoTarget, modules.Select(module => module.Key));
    }

    [Fact]
    public void OnlyMeleeGoesBehindTheBoss()
    {
        Assert.Equal(["Rear"], Options(Movement(MovementStyle.Melee), PresetComposer.GoToPositional, "Positional"));
        Assert.DoesNotContain(PresetComposer.GoToPositional, Movement(MovementStyle.Ranged).Select(module => module.Key));
        Assert.DoesNotContain(PresetComposer.GoToPositional, Movement(MovementStyle.Tank).Select(module => module.Key));
    }

    [Fact]
    public void ATankKeepsTheHelperWithStanceOffAndNoRangedFiller()
    {
        var modules = Movement(MovementStyle.Tank);

        Assert.Equal(["Disabled"], Options(modules, PresetComposer.TankAi, "Stance"));
        Assert.Equal(["Disabled"], Options(modules, PresetComposer.TankAi, "Ranged GCD"));
        Assert.DoesNotContain(PresetComposer.TankAi, Movement(MovementStyle.Melee).Select(module => module.Key));
        Assert.Null(PresetComposer.ComposeMovement(MovementStyle.Tank, "{\"Name\":\"VBM AI\",\"Modules\":{}}"));
    }

    [Theory]
    [InlineData(1, MovementStyle.Tank)]
    [InlineData(2, MovementStyle.Melee)]
    [InlineData(3, MovementStyle.Ranged)]
    [InlineData(4, MovementStyle.Healer)]
    public void EveryFightingJobHasAPlaceToStand(byte classJobRole, MovementStyle style)
        => Assert.Equal(style, PresetComposer.StyleOf(classJobRole));

    [Fact]
    public void ACrafterHasNoPlaceInAFight() => Assert.Null(PresetComposer.StyleOf(0));

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"Name\":\"VBM AI\"}")]
    [InlineData("[]")]
    public void SomethingThatIsNotAPresetYieldsNothing(string broken)
    {
        Assert.Null(PresetComposer.Compose(broken, Ai, RaiseMode.SwiftcastOnly));
        Assert.Null(PresetComposer.Compose(Rotations, broken, RaiseMode.SwiftcastOnly));
    }
}
