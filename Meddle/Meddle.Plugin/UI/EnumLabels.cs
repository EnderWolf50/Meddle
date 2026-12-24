using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using Meddle.Plugin.Models;
using Meddle.Plugin.Models.Layout;
using Meddle.Plugin.Models.Structs;
using Microsoft.Extensions.Logging;
using CSObjectKind = FFXIVClientStructs.FFXIV.Client.Game.Object.ObjectKind;
using DalamudObjectKind = Dalamud.Game.ClientState.Objects.Enums.ObjectKind;

namespace Meddle.Plugin.UI;

// Display names for enum values. Exports, search and saved configuration keep using the enum names.
internal static class EnumLabels
{
    public static string ToLabel(this ParsedInstanceType type) => type switch
    {
        ParsedInstanceType.Unsupported => Loc.T("Unsupported"),
        ParsedInstanceType.SharedGroup => Loc.T("SharedGroup"),
        ParsedInstanceType.Housing => Loc.T("Housing"),
        ParsedInstanceType.BgPart => Loc.T("BgPart"),
        ParsedInstanceType.Light => Loc.T("Light"),
        ParsedInstanceType.Character => Loc.T("Character"),
        ParsedInstanceType.Terrain => Loc.T("Terrain"),
        ParsedInstanceType.Camera => Loc.T("Camera"),
        ParsedInstanceType.EnvLighting => Loc.T("EnvLighting"),
        ParsedInstanceType.Decal => Loc.T("Decal"),
        _ => CombinedLabel(type)
    };

    private static string CombinedLabel(ParsedInstanceType type)
    {
        var flags = Enum.GetValues<ParsedInstanceType>().Where(x => type.HasFlag(x)).ToArray();
        // A value with no known flag, or an unknown one, shows as the number, as ToString() does.
        return flags.Length < 2 || flags.Aggregate((a, b) => a | b) != type
            ? type.ToString()
            : string.Join(", ", flags.Select(ToLabel));
    }

    public static string ToLabel(this bool value) => value ? Loc.T("True") : Loc.T("False");

    public static string ToLabel(this LightType type) => type switch
    {
        LightType.Directional => Loc.T("Directional"),
        LightType.PointLight => Loc.T("PointLight"),
        LightType.SpotLight => Loc.T("SpotLight"),
        LightType.AreaLight => Loc.T("AreaLight"),
        LightType.CapsuleLight => Loc.T("CapsuleLight"),
        _ => type.ToString()
    };

    public static string ToLabel(this LogLevel level) => level switch
    {
        LogLevel.Trace => Loc.T("Trace"),
        LogLevel.Debug => Loc.T("Debug"),
        LogLevel.Information => Loc.T("Information"),
        LogLevel.Warning => Loc.T("Warning"),
        LogLevel.Error => Loc.T("Error"),
        LogLevel.Critical => Loc.T("Critical"),
        LogLevel.None => Loc.T("None"),
        _ => level.ToString()
    };

    public static string ToLabel(this HumanModelSlotIndex slot) => slot switch
    {
        HumanModelSlotIndex.Head => Loc.T("Head"),
        HumanModelSlotIndex.Top => Loc.T("Top"),
        HumanModelSlotIndex.Arms => Loc.T("Arms"),
        HumanModelSlotIndex.Legs => Loc.T("Legs"),
        HumanModelSlotIndex.Feet => Loc.T("Feet"),
        HumanModelSlotIndex.Ear => Loc.T("Ear"),
        HumanModelSlotIndex.Neck => Loc.T("Neck"),
        HumanModelSlotIndex.Wrist => Loc.T("Wrist"),
        HumanModelSlotIndex.RFinger => Loc.T("RFinger"),
        HumanModelSlotIndex.LFinger => Loc.T("LFinger"),
        HumanModelSlotIndex.Hair => Loc.T("Hair"),
        HumanModelSlotIndex.Face => Loc.T("Face"),
        HumanModelSlotIndex.TailEars => Loc.T("TailEars"),
        HumanModelSlotIndex.Glasses => Loc.T("Glasses"),
        HumanModelSlotIndex.Extra => Loc.T("Extra"),
        _ => slot.ToString()
    };

    public static string ToLabel(this CharacterBase.ModelType type) => type switch
    {
        CharacterBase.ModelType.Human => Loc.T("Human"),
        CharacterBase.ModelType.DemiHuman => Loc.T("DemiHuman"),
        CharacterBase.ModelType.Monster => Loc.T("Monster"),
        CharacterBase.ModelType.Weapon => Loc.T("Weapon"),
        _ => type.ToString()
    };

    public static string ToLabel(this DalamudObjectKind kind) => kind switch
    {
        DalamudObjectKind.Player => Loc.T("Player"),
        DalamudObjectKind.BattleNpc => Loc.T("BattleNpc"),
        DalamudObjectKind.EventNpc => Loc.T("EventNpc"),
        DalamudObjectKind.MountType => Loc.T("MountType"),
        DalamudObjectKind.Companion => Loc.T("Companion"),
        DalamudObjectKind.Retainer => Loc.T("Retainer"),
        DalamudObjectKind.Ornament => Loc.T("Ornament"),
        _ => kind.ToString()
    };

    public static string ToLabel(this CSObjectKind kind) => kind switch
    {
        CSObjectKind.Pc => Loc.T("Pc"),
        CSObjectKind.BattleNpc => Loc.T("BattleNpc"),
        CSObjectKind.EventNpc => Loc.T("EventNpc"),
        CSObjectKind.Treasure => Loc.T("Treasure"),
        CSObjectKind.Aetheryte => Loc.T("Aetheryte"),
        CSObjectKind.GatheringPoint => Loc.T("GatheringPoint"),
        CSObjectKind.EventObj => Loc.T("EventObj"),
        CSObjectKind.Mount => Loc.T("Mount"),
        CSObjectKind.Companion => Loc.T("Companion"),
        CSObjectKind.Retainer => Loc.T("Retainer"),
        CSObjectKind.AreaObject => Loc.T("AreaObject"),
        CSObjectKind.Cutscene => Loc.T("Cutscene"),
        CSObjectKind.HousingEventObject => Loc.T("HousingEventObject"),
        CSObjectKind.Ornament => Loc.T("Ornament"),
        _ => kind.ToString()
    };
}
