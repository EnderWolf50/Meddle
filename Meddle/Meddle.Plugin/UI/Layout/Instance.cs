using System.Numerics;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Meddle.Plugin.Models.Layout;
using Meddle.Plugin.Utils;
using Meddle.Utils.Export;
using Meddle.Utils.Helpers;

namespace Meddle.Plugin.UI.Layout;

public partial class LayoutWindow
{
    private void DrawInstanceTable(IEnumerable<ParsedInstance> instances, Action<Stack<ParsedInstance>, ParsedInstance>? additionalOptions = null)
    {
        using var table =
            ImRaii.Table("##layoutTable", 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | 
                                             ImGuiTableFlags.Reorderable);
        ImGui.TableSetupColumn(Loc.T("Data"), ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn(Loc.T("Options"));
        
        foreach (var instance in instances
                     .Take(config.LayoutConfig.MaxItemCount))
        {
            DrawInstance(instance, [], additionalOptions);
        }
    }
    
    private void DrawInstance(ParsedInstance instance, Stack<ParsedInstance> stack, Action<Stack<ParsedInstance>, ParsedInstance>? additionalOptions = null)
    {
        if (stack.Count > 10)
        {
            ImGui.Text(Loc.T("Max depth reached"));
            return;
        }

        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        using var stackScope = stack.PushScoped(instance);
        using var id = ImRaii.PushId(instance.Id);
        var infoHeader = instance switch
        {
            ParsedHousingInstance housingObject => $"{housingObject.Type.ToLabel()} - {housingObject.Name}",
            ParsedBgPartsInstance bgObject => $"{bgObject.Type.ToLabel()} - {bgObject.Path.GamePath} - {(bgObject.IsVisible ? Loc.T("Visible") : Loc.T("Hidden"))}",
            ParsedUnsupportedInstance unsupported => $"{unsupported.Type.ToLabel()} - {unsupported.InstanceType}",
            ParsedCharacterInstance character => $"{character.Type.ToLabel()} - {character.Kind.ToLabel()}",
            _ => instance.Type.ToLabel()
        };
        
        if (instance is ParsedCharacterInstance ci)
        {
            infoHeader += $" - {ci.Name}";
        }
        
        if (instance is ParsedSharedInstance {Children.Count: > 0} shared)
        {
            var childTypeGroups = shared.Children.GroupBy(x => x.Type);
            // type[count], type[count]
            var childTypes = string.Join(", ", childTypeGroups.Select(x => $"{x.Key.ToLabel()}[{x.Count()}]"));
            infoHeader += $" ({childTypes})";
        }
        
        var distance = Vector3.Distance(instance.Transform.Translation, searchOrigin);
        using var displayInner = ImRaii.TreeNode($"[{distance:F1}y] {infoHeader}###{instance.Id}");
        if (displayInner.Success)
        {
            UiUtil.Text(Loc.F("Id: {0}", instance.Id), $"{instance.Id:X8}");
            ImGui.Text(Loc.F("Type: {0}", instance.Type.ToLabel()));
            ImGui.Text(Loc.F("Position: {0}", instance.Transform.Translation));
            ImGui.Text(Loc.F("Rotation: {0}", instance.Transform.Rotation));
            ImGui.Text(Loc.F("Scale: {0}", instance.Transform.Scale));
            
            if (instance is IPathInstance pathedInstance)
            {
                UiUtil.Text(Loc.F("Full Path: {0}", pathedInstance.Path.FullPath), pathedInstance.Path.FullPath);
                UiUtil.Text(Loc.F("Game Path: {0}", pathedInstance.Path.GamePath), pathedInstance.Path.GamePath);
            }
            
            if (instance is ParsedLightInstance light)
            {
                ImGui.ColorButton(Loc.T("Color"), new Vector4(light.Light.Color.Rgb, light.Light.Color.Intensity));
            }
        
            if (instance is ParsedEnvLightInstance envLight)
            {
                var lt = envLight.Lighting;
                ImGui.ColorButton(Loc.T("Sunlight"), new Vector4(lt.SunLightColor.Rgb, lt.SunLightColor.HdrIntensity));
                ImGui.ColorButton(Loc.T("Moonlight"), new Vector4(lt.MoonLightColor.Rgb, lt.MoonLightColor.HdrIntensity));
                ImGui.ColorButton(Loc.T("Ambient"), new Vector4(lt.Ambient.Rgb, lt.Ambient.HdrIntensity));
            }

            if (instance is ParsedWorldDecalInstance decal)
            {
                UiUtil.Text(Loc.F("Diffuse Path: {0}", decal.Diffuse.FullPath), decal.Diffuse.FullPath);
                UiUtil.Text(Loc.F("Normal Path: {0}", decal.Normal.FullPath), decal.Normal.FullPath);
                UiUtil.Text(Loc.F("Specular Path: {0}", decal.Specular.FullPath), decal.Specular.FullPath);
            }

            if (instance is ParsedCameraInstance cameraInstance)
            {
                ImGui.Text(Loc.F("FoV: {0}", cameraInstance.FoV));
                ImGui.Text(Loc.F("Aspect Ratio: {0}", cameraInstance.AspectRatio));
                ImGui.Text(Loc.F("Actual Rotation: {0}", cameraInstance.Rotation));
            }
            
            if (instance is ParsedHousingInstance ho)
            {
                ImGui.Text(Loc.F("Kind: {0}", ho.Kind.ToLabel()));
                ImGui.Text(Loc.F("Object Name: {0}", ho.Name));
                //ImGui.Text($"Item Name: {ho.Item?.Name}");
                if (ho.Stain != null)
                {
                    ImGui.Text(Loc.F("Stain ({0})", ho.Stain.RowId));
                    ImGui.SameLine();
                    ImGui.ColorButton(Loc.T("Stain"), ho.Stain.Color);
                }
                else
                {
                    ImGui.Text(Loc.T("No Stain"));
                }
                
                ImGui.Text(Loc.F("Default Stain {0}", ho.DefaultStain.RowId));
                ImGui.SameLine();
                ImGui.ColorButton(Loc.T("Default Stain"), ho.DefaultStain.Color);
            }
            else if (instance is IStainableInstance stainable)
            {
                if (stainable.Stain != null)
                {
                    ImGui.Text(Loc.T("Stain"));
                    ImGui.SameLine();
                    ImGui.ColorButton(Loc.T("Stain"), stainable.Stain.Color);
                }
                else
                {
                    ImGui.Text(Loc.T("No Stain"));
                }
            }
            
            if (instance is ParsedBgPartsInstance bgPart)
            {        
                if (bgPart.BgChangeMaterial != null)
                {
                    ImGui.Text(Loc.F("BgChangeMaterialPath: {0}", bgPart.BgChangeMaterial.Value.MaterialPath));
                }
            }

            if (instance is ParsedCharacterInstance character)
            {
                DrawCharacter(character);
            }

            if (instance is ParsedTerrainInstance terrain)
            {
                DrawTerrain(terrain);
            }
        }
        
        ImGui.TableSetColumnIndex(1);
        additionalOptions?.Invoke(stack, instance);
        
        if (displayInner.Success && instance is ParsedSharedInstance childShared)
        {
            foreach (var obj in childShared.Children)
            {
                DrawInstance(obj, stack, additionalOptions);
            }
        }
    }

    private void DrawTerrain(ParsedTerrainInstance terrain)
    {
        if (terrain.Data == null) return;
        var file = terrain.Data.TeraFile;
        ImGui.Text(Loc.F("Plate Count: {0}", file.Header.PlateCount));
        ImGui.Text(Loc.F("Plate Size: {0}", file.Header.PlateSize));
        ImGui.Text(Loc.F("Clip Distance: {0}", file.Header.ClipDistance));

        using var treeNode = ImRaii.TreeNode(Loc.Label("Plates"));
        if (treeNode.Success)
        {
            for (int i = 0; i < file.Header.PlateCount; i++)
            {
                using var plateNode = ImRaii.TreeNode(Loc.F("Plate {0}", i));
                if (!plateNode.Success) continue;
                var position = file.GetPlatePosition(i);
                ImGui.Text(Loc.F("Position: {0}", position));
                if (!terrain.Data.ResolvedPlates.TryGetValue(i, out var plate))
                {
                    var path = $"{terrain.Path.GamePath}/bgplate/{i:D4}.mdl";
                    plate = resolverService.ParseModelFromPath(path);
                    terrain.Data.ResolvedPlates[i] = plate;
                }
                
                if (plate == null)
                {
                    ImGui.Text(Loc.T("No plate data"));
                    continue;
                }
                UiUtil.Text(Loc.F("Model Path: {0}", plate.Path.FullPath), plate.Path.FullPath);
                UiUtil.Text(Loc.F("Game Path: {0}", plate.Path.GamePath), plate.Path.GamePath);
                
                foreach (var material in plate.Materials)
                {
                    if (material == null) continue;
                    using var materialNode = ImRaii.TreeNode(Loc.F("Material: {0}", material.Path.GamePath));
                    if (!materialNode.Success) continue;
                    UiUtil.Text(Loc.F("Material Path: {0}", material.Path.FullPath), material.Path.FullPath);
                    UiUtil.Text(Loc.F("Game Path: {0}", material.Path.GamePath), material.Path.GamePath);
                    UiUtil.Text(Loc.F("Shader Path: {0}", material.Shpk), material.Shpk);
                    ImGui.Text(Loc.F("Texture Count: {0}", material.Textures.Length));
                    foreach (var texture in material.Textures)
                    {
                        using var textureNode = ImRaii.TreeNode(Loc.F("Texture: {0}", texture.Path.GamePath));
                        if (!textureNode.Success) continue;
                        UiUtil.Text(Loc.F("Texture Path: {0}", texture.Path.FullPath), texture.Path.FullPath);
                        UiUtil.Text(Loc.F("Game Path: {0}", texture.Path.GamePath), texture.Path.GamePath);
                        DrawTexture(texture.Path.FullPath, texture.Resource);
                    }
                }
            }
        }
    }

    private void DrawCharacter(ParsedCharacterInstance character)
    {
        ImGui.Text(Loc.F("Kind: {0}", character.Kind.ToLabel()));
        ImGui.Text(Loc.F("Name: {0}", character.Name));
        if (character.CharacterInfo == null) return;
        ImGui.Text(Loc.T("Models"));
        foreach (var modelInfo in character.CharacterInfo.Models)
        {
            using var treeNode = ImRaii.TreeNode(Loc.F("Model: {0}", modelInfo.Path.GamePath));
            if (treeNode.Success)
            {
                UiUtil.Text(Loc.F("Model Path: {0}", modelInfo.Path.FullPath), modelInfo.Path.FullPath);
                UiUtil.Text(Loc.F("Game Path: {0}", modelInfo.Path.GamePath), modelInfo.Path.GamePath);
                if (modelInfo.Deformer != null)
                {
                    UiUtil.Text(Loc.F("Deformer Path: {0}", modelInfo.Deformer.Value.PbdPath), modelInfo.Deformer.Value.PbdPath);
                    ImGui.Text(Loc.F("Deformer Id: {0}", modelInfo.Deformer.Value.DeformerId));
                    ImGui.Text(Loc.F("Race Sex Id: {0}", modelInfo.Deformer.Value.RaceSexId));
                }

                foreach (var materialInfo in modelInfo.Materials)
                {
                    if (materialInfo == null) continue;
                    using var materialNode = ImRaii.TreeNode(Loc.F("Material: {0}", materialInfo.Path.GamePath));
                    if (materialNode.Success)
                    {
                        UiUtil.Text(Loc.F("Material Path: {0}", materialInfo.Path.FullPath), materialInfo.Path.FullPath);
                        UiUtil.Text(Loc.F("Game Path: {0}", materialInfo.Path.GamePath), materialInfo.Path.GamePath);
                        UiUtil.Text(Loc.F("Shader Path: {0}", materialInfo.Shpk), materialInfo.Shpk);
                        ImGui.Text(Loc.F("Texture Count: {0}", materialInfo.Textures.Length));
                        foreach (var textureInfo in materialInfo.Textures)
                        {
                            using var textureNode = ImRaii.TreeNode(Loc.F("Texture: {0}", textureInfo.Path.GamePath));
                            if (textureNode.Success)
                            {
                                UiUtil.Text(Loc.F("Texture Path: {0}", textureInfo.Path.FullPath), textureInfo.Path.FullPath);
                                UiUtil.Text(Loc.F("Game Path: {0}", textureInfo.Path.GamePath), textureInfo.Path.GamePath);
                                DrawTexture(textureInfo.Path.FullPath, textureInfo.Resource);
                            }
                        }
                    }
                }
            }
        }
    }

    private void DrawTexture(string path, TextureResource resource)
    {
        ImGui.Text(Loc.F("Width: {0}", resource.Width));
        ImGui.Text(Loc.F("Height: {0}", resource.Height));
        ImGui.Text(Loc.F("Format: {0}", resource.Format));
        ImGui.Text(Loc.F("Mipmap Count: {0}", resource.MipLevels));
        ImGui.Text(Loc.F("Array Count: {0}", resource.ArraySize));
        
        
        var wrap = textureCache.GetOrAdd(path, () =>
        {
            var texture = resource.ToBitmap();
            var wrap = textureProvider.CreateFromRaw(
                RawImageSpecification.Rgba32(texture.Width, texture.Height), texture.GetPixelSpan());
            return wrap;
        });
        
        var availableWidth = ImGui.GetContentRegionAvail().X;
        float displayWidth = wrap.Width;
        float displayHeight = wrap.Height;
        if (displayWidth > availableWidth)
        {
            var ratio = availableWidth / displayWidth;
            displayWidth *= ratio;
            displayHeight *= ratio;
        }
        
        ImGui.Image(wrap.Handle, new Vector2(displayWidth, displayHeight));
    }
}
