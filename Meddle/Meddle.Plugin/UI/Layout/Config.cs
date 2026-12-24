using System.ComponentModel;
using System.Numerics;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Meddle.Plugin.Models;
using Meddle.Plugin.Models.Layout;
using Meddle.Plugin.Utils;

namespace Meddle.Plugin.UI.Layout;

public partial class LayoutWindow
{
    public const ParsedInstanceType DefaultDrawTypes = ParsedInstanceType.Character |
                                                       ParsedInstanceType.Housing |
                                                       ParsedInstanceType.Terrain |
                                                       ParsedInstanceType.BgPart |
                                                       ParsedInstanceType.Light |
                                                       ParsedInstanceType.SharedGroup |
                                                       ParsedInstanceType.Camera |
                                                       ParsedInstanceType.EnvLighting;

    public class LayoutConfig
    {
        // Overlay options
        public ParsedInstanceType DrawTypes { get; set; } = DefaultDrawTypes;
        public bool DrawOverlay { get; set; } = true;
        public bool DrawChildren { get; set; }
        public bool TraceToParent { get; set; } = true;
        public bool OrderByDistance { get; set; } = true;
        public bool TraceToHovered { get; set; } = true;
        public float WorldCutoffDistance { get; set; } = 100f;
        public Vector4 WorldDotColor { get; set; } = new(1f, 1f, 1f, 0.5f);
        public bool IncludeSharedGroupsWhereSubItemsAreWithinRange { get; set; } = true;
        public bool HideOffscreenCharacters { get; set; } = true;
        public int MaxItemCount { get; set; } = 100;
        
        public OriginAdjustment OriginAdjustment { get; set; } = OriginAdjustment.Camera;
    }
    
    public enum OriginAdjustment
    {
        [Description("Player")]
        Player,
        [Description("Camera")]
        Camera,
        [Description("Origin")]
        Origin
    }
    

    private void DrawOptions()
    {
        if (ImGui.CollapsingHeader(Loc.Label("Overlay Options")))
        {
            var dotColor = config.LayoutConfig.WorldDotColor;
            if (ImGui.ColorEdit4(Loc.T("Dot Color"), ref dotColor, ImGuiColorEditFlags.NoInputs))
            {
                config.LayoutConfig.WorldDotColor = dotColor;
                config.Save();
            }

            var drawOverlay = config.LayoutConfig.DrawOverlay;
            if (ImGui.Checkbox(Loc.T("Draw Overlay"), ref drawOverlay))
            {
                config.LayoutConfig.DrawOverlay = drawOverlay;
                config.Save();
            }

            var drawChildren = config.LayoutConfig.DrawChildren;
            if (ImGui.Checkbox(Loc.T("Draw Children"), ref drawChildren))
            {
                config.LayoutConfig.DrawChildren = drawChildren;
                config.Save();
            }
            
            var traceToParent = config.LayoutConfig.TraceToParent;
            if (drawChildren && ImGui.Checkbox(Loc.T("Trace to Parent"), ref traceToParent))
            {
                config.LayoutConfig.TraceToParent = traceToParent;
                config.Save();
            }

            var traceToHovered = config.LayoutConfig.TraceToHovered;
            if (ImGui.Checkbox(Loc.T("Trace to Hovered"), ref traceToHovered))
            {
                config.LayoutConfig.TraceToHovered = traceToHovered;
                config.Save();
            }
        }
        
        if (ImGui.CollapsingHeader(Loc.Label("Parse Options")))
        {
            var cutoff = config.LayoutConfig.WorldCutoffDistance;
            if (ImGui.DragFloat(Loc.T("Cutoff Distance"), ref cutoff, 1, 0, 10000))
            {
                config.LayoutConfig.WorldCutoffDistance = cutoff;
                config.Save();
            }

            ImGui.Text(Loc.F("Current Origin: (X:{0:F2}, Y:{1:F2}, Z{2:F2})", searchOrigin.X, searchOrigin.Y, searchOrigin.Z));
            var originAdjustment = config.LayoutConfig.OriginAdjustment;
            if (EnumExtensions.DrawEnumDropDown(Loc.T("Origin"), ref originAdjustment))
            {
                config.LayoutConfig.OriginAdjustment = originAdjustment;
                config.Save();
            }

            ImGui.SameLine();
            UiUtil.HintCircle(Loc.T("The origin point for layout display (does not affect exports)\nPlayer: The player's position\nCamera: The camera's position\nOrigin: 0,0,0"));

            if (config.LayoutConfig.OriginAdjustment != OriginAdjustment.Camera)
            {
                ImGui.TextColored(new Vector4(1, 0, 0, 1), Loc.T("WARNING: Using Player or Origin as the origin point may cause issues with cutscenes"));
            }

            var drawTypes = config.LayoutConfig.DrawTypes;
            if (ImGui.BeginCombo(Loc.T("Draw Types"), drawTypes.ToLabel()))
            {
                foreach (var type in Enum.GetValues<ParsedInstanceType>())
                {
                    var selected = drawTypes.HasFlag(type);
                    using var style = ImRaii.PushStyle(ImGuiStyleVar.Alpha, selected ? 1 : 0.5f);
                    if (ImGui.Selectable(type.ToLabel(), selected, ImGuiSelectableFlags.DontClosePopups))
                    {
                        if (selected)
                        {
                            drawTypes &= ~type;
                        }
                        else
                        {
                            drawTypes |= type;
                        }
                    }
                }

                ImGui.EndCombo();
            }

            if (drawTypes == 0)
            {
                drawTypes = DefaultDrawTypes;
            }

            if (drawTypes != config.LayoutConfig.DrawTypes)
            {
                config.LayoutConfig.DrawTypes = drawTypes;
                config.Save();
            }
        }

        if (ImGui.CollapsingHeader(Loc.Label("List Options")))
        {
            var includeSharedGroupsWhereSubItemsAreVisible = config.LayoutConfig.IncludeSharedGroupsWhereSubItemsAreWithinRange;
            if (ImGui.Checkbox(Loc.T("Include Shared Groups Where Sub Items Are Visible"), ref includeSharedGroupsWhereSubItemsAreVisible))
            {
                config.LayoutConfig.IncludeSharedGroupsWhereSubItemsAreWithinRange = includeSharedGroupsWhereSubItemsAreVisible;
                config.Save();
            }
            ImGui.SameLine();
            UiUtil.HintCircle(Loc.T("If enabled, shared groups will be included in the layout if any of their sub items are visible.\nThis may mean that complex shared groups will be included in the layout, even if only a small subset of the items are within the cutoff distance.\nIf disabled, shared groups will only be included if the shared group origin is within the cutoff distance."));
            
            var hideOffscreenCharacters = config.LayoutConfig.HideOffscreenCharacters;
            if (ImGui.Checkbox(Loc.T("Hide Offscreen Characters"), ref hideOffscreenCharacters))
            {
                config.LayoutConfig.HideOffscreenCharacters = hideOffscreenCharacters;
                config.Save();
            }
        
            var orderByDistance = config.LayoutConfig.OrderByDistance;
            if (ImGui.Checkbox(Loc.T("Order by Distance"), ref orderByDistance))
            {
                config.LayoutConfig.OrderByDistance = orderByDistance;
                config.Save();
            }

            var maxItemCount = config.LayoutConfig.MaxItemCount;
            if (ImGui.DragInt(Loc.T("Max Item Count"), ref maxItemCount, 1, 1, 50000))
            {
                config.LayoutConfig.MaxItemCount = maxItemCount;
                config.Save();
            }
        }
    }
    
    // private static T[] GetFlags<T>(T flags) where T : Enum
    // {
    //     var list = new List<T>();
    //     foreach (T type in Enum.GetValues(typeof(T)))
    //     {
    //         if (flags.HasFlag(type))
    //         {
    //             list.Add(type);
    //         }
    //     }
    //
    //     return list.ToArray();
    // }
}
