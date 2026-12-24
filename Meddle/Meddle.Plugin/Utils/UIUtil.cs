using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.Interop;
using Dalamud.Bindings.ImGui;
using Meddle.Plugin.Models;
using Meddle.Plugin.Models.Composer;
using Meddle.Plugin.Models.Skeletons;
using Meddle.Plugin.UI;
using Meddle.Plugin.UI.Layout;
using Meddle.Utils.Files.Structs.Material;
using SharpGLTF.Transforms;
using CustomizeData = Meddle.Utils.Export.CustomizeData;
using CustomizeParameter = Meddle.Utils.Export.CustomizeParameter;

namespace Meddle.Plugin.Utils;

public static class UiUtil
{
    public static void Text(string text, string? copyValue)
    {
        ImGui.Text(text);
        if (ImGui.IsItemHovered() && copyValue != null)
        {
            ImGui.SetTooltip(Loc.F("Click to copy {0}", copyValue));
            if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
            {
                ImGui.SetClipboardText(copyValue);
            }
        }
    }
    
    public static void DrawProgress(Task exportTask, ProgressWrapper? progressWrapper, CancellationTokenSource cancelToken)
    {
        if (exportTask.IsFaulted)
        {
            ImGui.TextColored(new Vector4(1, 0, 0, 1), Loc.T("Export failed"));
            ImGui.TextWrapped(exportTask.Exception?.ToString());
        }
        
        if (exportTask.IsCompleted) return;
        
        ImGui.Text(Loc.T("Export in progress...")); 
        ImGui.SameLine();
        using (var disabled = ImRaii.Disabled(cancelToken.IsCancellationRequested))
        {
            if (ImGui.Button(cancelToken.IsCancellationRequested ? Loc.T("Cancelling...") : Loc.T("Cancel")))
            {
                cancelToken.Cancel();
            }
        }
        
        if (progressWrapper is {Progress: not null})
        {
            DrawProgressRecursive(progressWrapper.Progress);
        }

        return;

        void DrawProgressRecursive(ExportProgress rProgress)
        {
            if (rProgress.IsComplete) return;
            ImGui.Text(Loc.F("{0}Exporting {1} of {2}", rProgress.Name != null ? $"{rProgress.Name} " : null, rProgress.Progress, rProgress.Total));
            ImGui.ProgressBar(rProgress.Progress / (float)rProgress.Total, new Vector2(-1, 0), rProgress.Name ?? "");
            if (rProgress.Children.Count > 0)
            {
                using var indent = ImRaii.PushIndent();
                foreach (var child in rProgress.Children)
                {
                    if (child == rProgress)
                    {
                        ImGui.Text(Loc.T("Recursive progress detected, skipping"));
                        continue;
                    }
                    DrawProgressRecursive(child);
                }
            }
        }
    }


    [Flags]
    public enum ExportConfigDrawFlags
    {
        None = 0,
        ShowExportPose = 1,
        ShowBgPartOptions = 2,
        ShowUseDeformer = 4,
        ShowSubmeshOptions = 8,
        ShowTerrainOptions = 16,
    }

    public static bool DrawExportConfig(Configuration.ExportConfiguration exportConfiguration, ExportConfigDrawFlags flags = ExportConfigDrawFlags.None)
    {
        bool changed = false;
        var cacheFileTypes = exportConfiguration.CacheFileTypes;
        if (EnumExtensions.DrawEnumCombo(Loc.T("Extra Cache Files"), ref cacheFileTypes))
        {
            exportConfiguration.CacheFileTypes = cacheFileTypes;
            changed = true;
        }

        ImGui.SameLine();
        HintCircle(Loc.T("Select which files to cache when exporting, this is not needed in most cases"));

        var exportType = exportConfiguration.ExportType;
        if (EnumExtensions.DrawEnumCombo(Loc.T("Export type"), ref exportType))
        {
            exportConfiguration.ExportType = exportType;
            if (exportType == 0)
            {
                exportConfiguration.ExportType = Configuration.DefaultExportType;
            }

            changed = true;
        }
        
        ImGui.SameLine();
        HintCircle(Loc.T("Select the type of export to use, GLTF is recommended for most cases.\nGLB is a binary version of GLTF, and OBJ is a legacy format that is not recommended for most cases."));

        if (exportType.HasFlag(ExportType.OBJ))
        {
            // draw warning that OBJ is not recommended
            ImGui.TextColored(new Vector4(1, 0, 0, 1), Loc.T("OBJ export is not recommended and may not work as expected."));
        }

        if (flags.HasFlag(ExportConfigDrawFlags.ShowExportPose))
        {
            var poseMode = exportConfiguration.PoseMode;
            if (EnumExtensions.DrawEnumDropDown(Loc.T("Pose Mode"), ref poseMode))
            {
                exportConfiguration.PoseMode = poseMode;
                changed = true;
            }
            
            ImGui.SameLine();
            HintCircle(Loc.F("Reference Pose ({0}): Export will not include a pose track.\nReference Pose with Scale ({1}): Export will include only scaling on the pose track.\n[default]Pose ({2}): Export will include scaling, rotation and translation on the pose track.", nameof(SkeletonUtils.PoseMode.None), nameof(SkeletonUtils.PoseMode.LocalScaleOnly), nameof(SkeletonUtils.PoseMode.Local)));
        }
        
        if (flags.HasFlag(ExportConfigDrawFlags.ShowUseDeformer))
        {
            var useDeformer = exportConfiguration.UseDeformer;
            if (ImGui.Checkbox(Loc.T("Use Deformer"), ref useDeformer))
            {
                exportConfiguration.UseDeformer = useDeformer;
                changed = true;
            }
        
            ImGui.SameLine();
            HintCircle(Loc.T("If enabled, the export will use the deformer to export the model.\nThis is recommended for most models, but will result in different deformations based on the race associated with the model."));
        }

        if (flags.HasFlag(ExportConfigDrawFlags.ShowBgPartOptions))
        {
            var skipHiddenBgParts = exportConfiguration.SkipHiddenBgParts;
            if (ImGui.Checkbox(Loc.T("Remove hidden background parts"), ref skipHiddenBgParts))
            {
                exportConfiguration.SkipHiddenBgParts = skipHiddenBgParts;
                changed = true;
            }
        
            ImGui.SameLine();
            HintCircle(Loc.T("If enabled, the export will skip any models that are not visible in the game.\nExample: if an arena changes shape throughout an encounter, the export will only include the arena that is currently visible."));
        }

        if (flags.HasFlag(ExportConfigDrawFlags.ShowSubmeshOptions))
        {
            var removeAttributeDisabledSubmeshes = exportConfiguration.RemoveAttributeDisabledSubmeshes;
            if (ImGui.Checkbox(Loc.T("Remove unused character features"), ref removeAttributeDisabledSubmeshes))
            {
                exportConfiguration.RemoveAttributeDisabledSubmeshes = removeAttributeDisabledSubmeshes;
                changed = true;
            }

            ImGui.SameLine();
            HintCircle(Loc.T("Certain character features can be toggled on and off in the character creator,\nthis will make sure the export only includes the features that are currently enabled."));
        }
        
        if (flags.HasFlag(ExportConfigDrawFlags.ShowTerrainOptions))
        {
            var limitTerrainDistance = exportConfiguration.TerrainExportDistance;
            if (ImGui.DragFloat("##TerrainExportDistance", ref limitTerrainDistance, 0.1f, 0f, 10000f))
            {
                exportConfiguration.TerrainExportDistance = limitTerrainDistance;
                changed = true;
            }
            
            ImGui.SameLine();
            
            var limitTerrainExportRange = exportConfiguration.LimitTerrainExportRange;
            if (ImGui.Checkbox(Loc.T("Limit terrain range"), ref limitTerrainExportRange))
            {
                exportConfiguration.LimitTerrainExportRange = limitTerrainExportRange;
                changed = true;
            }
            
            ImGui.SameLine();
            
            HintCircle(Loc.T("If enabled, the export will only include terrain within the specified distance from the player.\nThis is useful for reducing the size of the export, but may result in missing terrain in some areas."));
        }

        // var rootAttachHandling = exportConfiguration.RootAttachHandling;
        // if (EnumExtensions.DrawEnumDropDown("Root Attach Handling", ref rootAttachHandling))
        // {
        //     exportConfiguration.RootAttachHandling = rootAttachHandling;
        //     changed = true;
        // }
        //
        // ImGui.SameLine();
        // HintCircle("PlayerAsAttachChild: If a 'Character' has a root attach (typically a mount), export the player as a child of the root attach\n" +
        //             "Exclude: Export the root attach separately from the player");

        var enableWindingFlip = exportConfiguration.EnableWindingFlip;
        if (ImGui.Checkbox(Loc.T("Enable Winding Order Flip"), ref enableWindingFlip))
        {
            exportConfiguration.EnableWindingFlip = enableWindingFlip;
            changed = true;
        }

        ImGui.SameLine();
        HintCircle(Loc.T("Automatically flips triangle winding order when face normals don't match vertex normals.\nEnable this if exported models have inverted or incorrect face normals."));

        return changed;
    }

    public static void HintCircle(string text)
    {
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            ImGui.Text(FontAwesomeIcon.QuestionCircle.ToIconString());
        }
        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.Text(text);
            ImGui.EndTooltip();
        }
    }

    public static void DrawCustomizeParams(CustomizeParameter? customize)
    {
        if (customize == null)
        {
            ImGui.Text(Loc.T("No CustomizeParameter"));
            return;
        }
        ImGui.ColorEdit3(Loc.T("Skin Color"), ref customize.SkinColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4(Loc.T("Lip Color"), ref customize.LipColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit3(Loc.T("Main Color"), ref customize.MainColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit3(Loc.T("Mesh Color"), ref customize.MeshColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4(Loc.T("Left Color"), ref customize.LeftColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4(Loc.T("Right Color"), ref customize.RightColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit3(Loc.T("Option Color"), ref customize.OptionColor, ImGuiColorEditFlags.NoInputs);
        ImGui.ColorEdit4(Loc.T("DecalColor"), ref customize.DecalColor, ImGuiColorEditFlags.NoInputs);
        using var width = ImRaii.ItemWidth(100);
        ImGui.InputFloat(Loc.T("Face Paint UV Offset"), ref customize.FacePaintUvOffset, flags: ImGuiInputTextFlags.ReadOnly);
        ImGui.InputFloat(Loc.T("Face Paint UV Multiplier"), ref customize.FacePaintUvMultiplier, flags: ImGuiInputTextFlags.ReadOnly);
    }
    
    public static void DrawCustomizeData(CustomizeData? customize)
    {
        if (customize == null)
        {
            ImGui.Text(Loc.T("No CustomizeData"));
            return;
        }
        ImGui.Text(Loc.F("Lipstick: {0}", customize.LipStick.ToLabel()));
        ImGui.Text(Loc.F("Highlights: {0}", customize.Highlights.ToLabel()));
        ImGui.Text(Loc.F("FacePaintReversed: {0}", customize.FacePaintReversed.ToLabel()));
    }

    public static void DrawColorTable(IColorTableSet table)
    {
        if (table is ColorTableSet set)
        {
            DrawColorTable(set.ColorTable, set.ColorDyeTable);
        }
        else
        {
            ImGui.Text(Loc.T("Unsupported ColorTableSet"));
        }
    }

    public static void DrawColorTable(ColorTable table, ColorDyeTable? dyeTable = null)
    {
        DrawColorTable(table.Rows, dyeTable);
    }

    private static readonly (string ColumnName, int ColumnWidth, ImGuiTableColumnFlags ColumnFlags, Action<int, ColorTableRow, ColorDyeTableRow?> Draw)[] ColumnDefs =
    [
        ("Row", 50, ImGuiTableColumnFlags.WidthFixed, (i, _, _) =>
            {
                ImGui.Text($"{i}");
            }),
        ("Diffuse", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.ColorButton("##rowdiff", new Vector4(row.Diffuse, 1f), ImGuiColorEditFlags.NoAlpha);
            }),
        ("Specular", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.ColorButton("##rowspec", new Vector4(row.Specular, 1f), ImGuiColorEditFlags.NoAlpha);
            }),
        ("Emissive", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.ColorButton("##rowemm", new Vector4(row.Emissive, 1f), ImGuiColorEditFlags.NoAlpha);
            }),
        ("Sheen Rate", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.SheenRate:0.##}");
            }),
        ("Sheen Tint", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.SheenTint:0.##}");
            }),
        ("Sheen Apt.", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.SheenAptitude:0.##}");
            }),
        ("Roughness", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.Roughness:0.##}");
            }),
        ("Metalness", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.Metalness:0.##}");
            }),
        ("Anisotropy", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.Anisotropy:0.##}");
            }),
        ("Sphere Mask", 50, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"{row.SphereMask:0.##}");
            }),
        ("Sphere Idx", 50, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"{row.SphereIndex}");
            }),
        ("Shader Idx", 50, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"{row.ShaderId}");
            }),
        ("(L)Gloss", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.GlossStrength:0.##}");
            }),
        ("(L)Spec Str", 50, ImGuiTableColumnFlags.WidthFixed, (_, row, _) =>
            {
                ImGui.Text($"{row.SpecularStrength:0.##}");
            }),
        ("Tile Matrix", 100, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"UU: {row.TileMatrix.UU:0.##}, UV: {row.TileMatrix.UV:0.##}, VU: {row.TileMatrix.VU:0.##}, VV: {row.TileMatrix.VV:0.##}");
            }),
        ("Tile Idx", 50, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"{row.TileIndex}");
            }),
        ("Tile Alpha", 50, ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.DefaultHide, (_, row, _) =>
            {
                ImGui.Text($"{row.TileAlpha:0.##}");
            }),
    ];

    public static void DrawColorTable(ReadOnlySpan<ColorTableRow> tableRows, ColorDyeTable? dyeTable = null)
    {
        using var mainTable = ImRaii.Table("ColorTable", ColumnDefs.Length, ImGuiTableFlags.Resizable |
                                                                            ImGuiTableFlags.Reorderable | ImGuiTableFlags.Hideable);

        foreach (var (name, width, flags, _) in ColumnDefs)
        {
            ImGui.TableSetupColumn(Loc.T(name), flags, width);
        }

        ImGui.TableHeadersRow();

        for (var i = 0; i < tableRows.Length; i++)
        {
            var row = tableRows[i];
            var dye = dyeTable?.Rows[i];
            ImGui.TableNextRow();
            for (var j = 0; j < ColumnDefs.Length; j++)
            {
                ImGui.TableSetColumnIndex(j);
                ColumnDefs[j].Draw(i, row, dye);
            }
        }
    }
    
    public static unsafe void DrawCharacterAttaches(Pointer<Character> characterPointer)
    {
        if (characterPointer == null || characterPointer.Value == null)
        {
            ImGui.Text(Loc.T("Character is null"));
            return;
        }

        var drawObject = characterPointer.Value->GameObject.GetDrawObject();
        if (drawObject == null)
        {
            ImGui.Text(Loc.T("DrawObject is null"));
            return;
        }

        var objectType = drawObject->GetObjectType();
        if (objectType != ObjectType.CharacterBase)
        {
            ImGui.Text(Loc.F("Character is not a CharacterBase ({0})", objectType));
            return;
        }

        using var table = ImRaii.Table("AttachTable", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.Resizable);
        ImGui.TableSetupColumn(Loc.T("Name"), ImGuiTableColumnFlags.WidthFixed, 100);
        ImGui.TableSetupColumn(Loc.T("Model Type"), ImGuiTableColumnFlags.WidthFixed, 100);
        ImGui.TableSetupColumn(Loc.T("Skeleton"));
        ImGui.TableHeadersRow();

        var cBase = (CharacterBase*)characterPointer.Value->GameObject.DrawObject;
        DrawCharacterBase(cBase, Loc.T("Main"));
        DrawOrnamentContainer(characterPointer.Value->OrnamentData);
        //DrawCompanionContainer(characterPointer.Value->CompanionData);
        DrawMountContainer(characterPointer.Value->Mount);
        DrawDrawDataContainer(characterPointer.Value->DrawData);
    }

    private static unsafe void DrawDrawDataContainer(DrawDataContainer drawDataContainer)
    {
        if (drawDataContainer.OwnerObject == null)
        {
            ImGui.Text(Loc.T("[DrawDataContainer] Owner is null"));
            return;
        }

        var ownerObject = drawDataContainer.OwnerObject;
        if (ownerObject == null)
        {
            ImGui.Text(Loc.T("[DrawDataContainer] Owner is null"));
            return;
        }

        var weaponData = drawDataContainer.WeaponData;
        foreach (var weapon in weaponData)
        {
            var weaponDrawObject = weapon.DrawObject;
            if (weaponDrawObject == null)
            {
                continue;
            }

            var objectType = weaponDrawObject->GetObjectType();
            if (objectType != ObjectType.CharacterBase)
            {
                ImGui.Text(Loc.F("[Weapon:{0}] Weapon is not a CharacterBase ({1})", weapon.ModelId.Id, objectType));
                return;
            }

            DrawCharacterBase((CharacterBase*)weaponDrawObject, Loc.T("Weapon"));
        }
    }

    private static unsafe void DrawCompanionContainer(CompanionContainer companionContainer)
    {
        var owner = companionContainer.OwnerObject;
        if (owner == null)
        {
            ImGui.Text(Loc.F("[Companion:{0}] Owner is null", companionContainer.CompanionId));
            return;
        }

        var companion = companionContainer.CompanionObject;
        if (companion == null)
        {
            return;
        }

        var objectType = companion->DrawObject->GetObjectType();
        if (objectType != ObjectType.CharacterBase)
        {
            ImGui.Text(Loc.F("[Companion:{0}] Companion is not a CharacterBase ({1})", companionContainer.CompanionId, objectType));
            return;
        }

        DrawCharacterBase((CharacterBase*)companion->DrawObject, Loc.T("Companion"));
    }

    private static unsafe void DrawMountContainer(MountContainer mountContainer)
    {
        var owner = mountContainer.OwnerObject;
        if (owner == null)
        {
            ImGui.Text(Loc.F("[Mount:{0}] Owner is null", mountContainer.MountId));
            return;
        }

        var mount = mountContainer.MountObject;
        if (mount == null)
        {
            return;
        }

        var drawObject = mount->DrawObject;
        if (drawObject == null)
        {
            ImGui.Text(Loc.F("[Mount:{0}] DrawObject is null", mountContainer.MountId));
            return;
        }

        var objectType = drawObject->GetObjectType();
        if (objectType != ObjectType.CharacterBase)
        {
            ImGui.Text(Loc.F("[Mount:{0}] Mount is not a CharacterBase ({1})", mountContainer.MountId, objectType));
            return;
        }

        DrawCharacterBase((CharacterBase*)drawObject, Loc.T("Mount"));
    }

    private static unsafe void DrawOrnamentContainer(OrnamentContainer ornamentContainer)
    {
        var owner = ornamentContainer.OwnerObject;
        if (owner == null)
        {
            ImGui.Text(Loc.F("[Ornament:{0}] Owner is null", ornamentContainer.OrnamentId));
            return;
        }

        var ornament = ornamentContainer.OrnamentObject;
        if (ornament == null)
        {
            return;
        }

        DrawCharacterBase((CharacterBase*)ornament->DrawObject, Loc.T("Ornament"));
    }

    private static unsafe void DrawCharacterBase(Pointer<CharacterBase> characterPointer, string name)
    {
        if (characterPointer == null || characterPointer.Value == null)
            return;
        var character = characterPointer.Value;
        var skeleton = character->Skeleton;
        if (skeleton == null)
            return;

        var attach = characterPointer.Value->Attach;
        ParsedAttach attachPoint;
        try
        {
            attachPoint = new ParsedAttach(attach);
        }
        catch (Exception e)
        {
            ImGui.Text(Loc.F("Failed to parse attach: {0}", e));
            return;
        }

        var modelType = character->GetModelType();
        var attachType = attachPoint.ExecuteType switch
        {
            0 => Loc.T("Root"),
            3 => Loc.T("Owner Attach"),
            4 => Loc.T("Skeleton Attach"),
            _ => Loc.T("Unknown")
        };


        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.Text(name);
        ImGui.TableSetColumnIndex(1);
        ImGui.Text(modelType.ToLabel());
        ImGui.TableSetColumnIndex(2);

        string attachHeader;
        if (attachPoint.ExecuteType != 0)
        {
            var attachedPartialSkeleton = attachPoint.OwnerSkeleton!.PartialSkeletons[attachPoint.PartialSkeletonIdx];
            var boneName = attachedPartialSkeleton.HkSkeleton!.BoneNames[(int)attachPoint.BoneIdx];
            attachHeader = Loc.F("[{0}]{1} at {2}", attachPoint.ExecuteType, attachType, boneName);
        }
        else
        {
            attachHeader = $"[{attachPoint.ExecuteType}]{attachType}";
        }
        if (ImGui.CollapsingHeader(attachHeader))
        {
            using var attachId = ImRaii.PushId($"{(nint)character:X8}_Attach");
            DrawAttachInfo(character, attachPoint);
            if (attachPoint.TargetSkeleton != null &&
                ImGui.CollapsingHeader(Loc.F("Target Skeleton {0:X8}", (nint)attach.TargetSkeleton)))
            {
                using var id = ImRaii.PushId($"{(nint)character:X8}_Target");
                DrawSkeleton(attachPoint.TargetSkeleton);
            }

            if (attachPoint.OwnerSkeleton != null &&
                ImGui.CollapsingHeader(Loc.F("Owner Skeleton {0:X8}", (nint)attach.OwnerSkeleton)))
            {
                using var id = ImRaii.PushId($"{(nint)character:X8}_Owner");
                DrawSkeleton(attachPoint.OwnerSkeleton);
            }
        }
    }

    private static unsafe void DrawAttachInfo(Pointer<CharacterBase> characterPointer, ParsedAttach attachPoint)
    {
        if (characterPointer == null || characterPointer.Value == null)
            return;
        var character = characterPointer.Value;
        var position = character->Position;
        var rotation = character->Rotation;
        var scale = character->Scale;
        var aTransform = new AffineTransform(scale, rotation, position);
        var transform = new Transform(aTransform);
        ImGui.Text(Loc.F("Attachment Count: {0}", attachPoint.AttachmentCount));
        ImGui.Text(Loc.F("ExecuteType: {0}", attachPoint.ExecuteType));
        ImGui.Text(Loc.F("SkeletonIdx: {0}", attachPoint.PartialSkeletonIdx));
        ImGui.Text(Loc.F("BoneIdx: {0}", attachPoint.BoneIdx));
        ImGui.Text(Loc.F("World Transform: {0}", transform));
        ImGui.Text(Loc.F("Root: {0}", attachPoint.OffsetTransform?.ToString() ?? Loc.T("None")));
        if (attachPoint.TargetSkeleton != null)
        {
            ImGui.Text(Loc.F("Skeleton Transform: {0}", attachPoint.TargetSkeleton.Transform));
            ImGui.Text(Loc.F("Partial Skeletons: {0}", attachPoint.TargetSkeleton.PartialSkeletons.Count));
            DrawSkeleton(attachPoint.TargetSkeleton);
        }
        else
        {
            var characterSkeleton = characterPointer.GetParsedSkeleton();
            ImGui.Text(Loc.F("Skeleton Transform: {0}", characterSkeleton.Transform));
            ImGui.Text(Loc.F("Partial Skeletons: {0}", characterSkeleton.PartialSkeletons.Count));
            DrawSkeleton(characterSkeleton);
        }
    }

    public static void DrawSkeleton(ParsedSkeleton skeleton)
    {
        for (var i = 0; i < skeleton.PartialSkeletons.Count; i++)
        {
            var partial = skeleton.PartialSkeletons[i];
            if (partial.HandlePath == null)
            {
                continue;
            }

            using var partialId = ImRaii.PushId(i);
            if (ImGui.CollapsingHeader(Loc.F("[{0}]Partial: {1}", i, partial.HandlePath)))
            {
                ImGui.Text(Loc.F("Connected Bone Index: {0}", partial.ConnectedBoneIndex));
                var poseData = partial.Poses.FirstOrDefault();
                if (poseData == null) continue;
                for (var j = 0; j < poseData.Pose.Count; j++)
                {
                    var transform = poseData.Pose[j];
                    var boneName = partial.HkSkeleton?.BoneNames[j] ?? Loc.T("Bone");
                    ImGui.Text($"[{j}]{boneName} {transform}");
                    if (ImGui.IsItemHovered())
                    {
                        var parent = partial.HkSkeleton?.BoneParents[j] ?? -1;
                        if (parent != -1)
                        {
                            var parentName = partial.HkSkeleton?.BoneNames[parent] ?? Loc.T("Bone");
                            ImGui.SetTooltip(Loc.F("Parent: {0} ({1})", parentName, parent));
                        }
                        else
                        {
                            ImGui.SetTooltip(Loc.T("No Parent"));
                        }
                    }
                }
            }

            if (ImGui.CollapsingHeader(Loc.F("[{0}]Partial tree: {1}", i, partial.HandlePath)))
            {
                ImGui.Text(Loc.F("Connected Bone Index: {0}", partial.ConnectedBoneIndex));
                for (var poseIdx = 0; poseIdx < partial.Poses.Count; poseIdx++)
                {
                    using var poseId = ImRaii.PushId(poseIdx);
                    var pose = partial.Poses[poseIdx];
                    if (ImGui.CollapsingHeader(Loc.F("Pose: {0}", poseIdx)))
                    {
                        var roots = new List<int>();
                        for (var j = 0; j < pose.Pose.Count; j++)
                        {
                            if (partial.HkSkeleton?.BoneParents[j] == -1)
                            {
                                roots.Add(j);
                            }
                        }

                        foreach (var root in roots)
                        {
                            using var rootId = ImRaii.PushId(root);
                            DrawBoneTree(partial, pose, root);
                        }
                    }
                }
            }
        }
    }

    private static void DrawBoneTree(ParsedPartialSkeleton partial, ParsedHkaPose pose, int root)
    {
        var boneName = partial.HkSkeleton?.BoneNames[root] ?? Loc.T("Bone");
        var transform = pose.Pose[root];

        var children = new List<int>();
        for (var i = 0; i < partial.HkSkeleton!.BoneParents.Count; i++)
        {
            if (partial.HkSkeleton.BoneParents[i] == root)
            {
                children.Add(i);
            }
        }

        var flags = ImGuiTreeNodeFlags.OpenOnArrow;
        if (children.Count == 0)
        {
            flags |= ImGuiTreeNodeFlags.Leaf;
        }

        if (!ImGui.TreeNodeEx($"[{root}] {boneName} {transform}###{root}", flags))
        {
            return;
        }

        foreach (var child in children)
        {
            DrawBoneTree(partial, pose, child);
        }

        ImGui.TreePop();
    }

    // public static Vector4 ConvertU32ColorToVector4(uint color)
    // {
    //     var r = (color & 0xFF) / 255f;
    //     var g = ((color >> 8) & 0xFF) / 255f;
    //     var b = ((color >> 16) & 0xFF) / 255f;
    //     var a = ((color >> 24) & 0xFF) / 255f;
    //     return new Vector4(r, g, b, a);
    // }

    /// <summary> Square stores its colors as BGR values so R and B need to be shuffled and Alpha set to max. </summary>
    public static uint SeColorToRgba(uint color)
        => ((color & 0xFF) << 16) | ((color >> 16) & 0xFF) | (color & 0xFF00) | 0xFF000000;

    public static string GetCharacterName(this string? name, Configuration config, ObjectKind kind, string? suffix = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return $"Unknown{suffix}";
        }
        
        if (!string.IsNullOrWhiteSpace(config.PlayerNameOverride) && kind == ObjectKind.Pc)
        {
            return $"{config.PlayerNameOverride}{suffix}";
        }

        return name;
    }
}
