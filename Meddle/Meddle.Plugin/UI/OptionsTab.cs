using System.Diagnostics;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Meddle.Plugin.Models;
using Microsoft.Extensions.Logging;

namespace Meddle.Plugin.UI;

public class OptionsTab : ITab
{
    public MenuType MenuType => MenuType.Default;
    private readonly Configuration config;

    public OptionsTab(Configuration config)
    {
        this.config = config;
    }

    public void Dispose() { }

    public string Name => "Options";
    public int Order => (int) WindowOrder.Options;

    public void Draw()
    {
        var exportDirectory = config.ExportDirectory;
        if (ImGui.InputText(Loc.T("Default Export Directory"), ref exportDirectory, 256))
        {
            config.ExportDirectory = exportDirectory;
            config.Save();
        }
        
        ImGui.SameLine();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            if (ImGui.Button(FontAwesomeIcon.Redo.ToIconString()))
            {
                config.ExportDirectory = Plugin.DefaultExportDirectory;
                config.Save();
            }
        }
        
        if (exportDirectory.Contains(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
        {
            ImGui.TextColored(new Vector4(1, 0, 0, 1), Loc.T("Warning: Exporting to the temp directory may cause files to be deleted on reboot."));
        }
        
        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.Text(Loc.T("Reset to default export directory"));
            ImGui.EndTooltip();
        }
        
        if (ImGui.Button(Loc.T("Open output folder")))
        {
            Process.Start("explorer.exe", config.ExportDirectory);
        }
        
        var openOnLoad = config.OpenOnLoad;
        if (ImGui.Checkbox(Loc.T("Open Main Window on load"), ref openOnLoad))
        {
            config.OpenOnLoad = openOnLoad;
            config.Save();
        }

        var debug = config.OpenDebugMenuOnLoad;
        if (ImGui.Checkbox(Loc.T("Open Debug Window on Load"), ref debug))
        {
            config.OpenDebugMenuOnLoad = debug;
            config.Save();
        }
        
        var update = config.UpdateConfig.ShowUpdateWindow;
        if (ImGui.Checkbox(Loc.T("Show Update Window when a new version is loaded"), ref update))
        {
            config.UpdateConfig.ShowUpdateWindow = update;
            config.Save();
        }
        
        ImGui.Separator();

        // DrawExportType();

        // var includePose = config.ExportConfig.ExportPose;
        // if (ImGui.Checkbox("Include Pose", ref includePose))
        // {
        //     config.ExportConfig.ExportPose = includePose;
        //     config.Save();
        // }
        //
        // ImGui.SameLine();
        // using (ImRaii.PushFont(UiBuilder.IconFont))
        // {
        //     ImGui.Text(FontAwesomeIcon.QuestionCircle.ToIconString());
        // }
        //
        // if (ImGui.IsItemHovered())
        // {
        //     ImGui.BeginTooltip();
        //     ImGui.Text("Includes pose as a track on exported models with frame 0 as the currently applied pose.");
        //     ImGui.EndTooltip();
        // }

        // DrawPoseMode();
        // DrawCharacterTextureMode();
        
        // ImGui.Separator();
        
        var playerNameOverride = config.PlayerNameOverride;
        if (ImGui.InputText(Loc.T("Player Name Override"), ref playerNameOverride, 64))
        {
            config.PlayerNameOverride = playerNameOverride;
            config.Save();
        }
        
        ImGui.Separator();
        
        var minimumNotificationLogLevel = config.MinimumNotificationLogLevel;
        if (ImGui.BeginCombo(Loc.T("Minimum Notification Log Level"), minimumNotificationLogLevel.ToLabel()))
        {
            foreach (var level in (LogLevel[])Enum.GetValues(typeof(LogLevel)))
            {
                if (ImGui.Selectable(level.ToLabel(), level == minimumNotificationLogLevel))
                {
                    config.MinimumNotificationLogLevel = level;
                    config.Save();
                }
            }

            ImGui.EndCombo();
        }

        var disableUserUiHide = config.DisableUserUiHide;
        if (ImGui.Checkbox(Loc.T("Disable User UI Hide"), ref disableUserUiHide))
        {
            config.DisableUserUiHide = disableUserUiHide;
            config.Save();
        }

        var disableAutomaticUiHide = config.DisableAutomaticUiHide;
        if (ImGui.Checkbox(Loc.T("Disable Automatic UI Hide"), ref disableAutomaticUiHide))
        {
            config.DisableAutomaticUiHide = disableAutomaticUiHide;
            config.Save();
        }

        var disableCutsceneUiHide = config.DisableCutsceneUiHide;
        if (ImGui.Checkbox(Loc.T("Disable Cutscene UI Hide"), ref disableCutsceneUiHide))
        {
            config.DisableCutsceneUiHide = disableCutsceneUiHide;
            config.Save();
        }

        var disableGposeUiHide = config.DisableGposeUiHide;
        if (ImGui.Checkbox(Loc.T("Disable Gpose UI Hide"), ref disableGposeUiHide))
        {
            config.DisableGposeUiHide = disableGposeUiHide;
            config.Save();
        }
        
        var displayDebugInfo = config.DisplayDebugInfo;
        if (ImGui.Checkbox(Loc.T("Display Debug Info"), ref displayDebugInfo))
        {
            config.DisplayDebugInfo = displayDebugInfo;
            config.Save();
        }
        
        var openFolderOnExport = config.OpenFolderOnExport;
        if (ImGui.Checkbox(Loc.T("Open Folder on export completion"), ref openFolderOnExport))
        {
            config.OpenFolderOnExport = openFolderOnExport;
            config.Save();
        }
    }
    
    // private void DrawCharacterTextureMode()
    // {
    //     var characterTexture = config.ExportConfig.TextureMode;
    //     if (ImGui.BeginCombo("Character Texture Mode", characterTexture.ToString()))
    //     {
    //         foreach (var mode in Enum.GetValues<TextureMode>())
    //         {
    //             if (ImGui.Selectable(mode.ToString(), mode == characterTexture))
    //             {
    //                 config.ExportConfig.TextureMode = mode;
    //                 config.Save();
    //             }
    //         }
    //
    //         ImGui.EndCombo();
    //     }
    //     
    //     if (!Enum.IsDefined(typeof(TextureMode), config.ExportConfig.TextureMode))
    //     {
    //         config.ExportConfig.TextureMode = TextureMode.Bake;
    //         config.Save();
    //     }
    // }
    
    // private void DrawExportType()
    // {
    //     var exportType = config.ExportConfig.ExportType;
    //     if (ImGui.BeginCombo("Export Type", exportType.ToString()))
    //     {
    //         foreach (var type in Enum.GetValues<ExportType>())
    //         {
    //             var selected = exportType.HasFlag(type);
    //             using var style = ImRaii.PushStyle(ImGuiStyleVar.Alpha, selected ? 1 : 0.5f);
    //             if (ImGui.Selectable(type.ToString(), selected, ImGuiSelectableFlags.DontClosePopups))
    //             {
    //                 if (selected)
    //                 {
    //                     exportType &= ~type;
    //                 }
    //                 else
    //                 {
    //                     exportType |= type;
    //                 }
    //             }
    //         }
    //
    //         ImGui.EndCombo();
    //     }
    //     
    //     if (exportType == 0)
    //     {
    //         exportType = Configuration.DefaultExportType;
    //     }
    //     
    //     if (exportType != config.ExportConfig.ExportType)
    //     {
    //         config.ExportConfig.ExportType = exportType;
    //         config.Save();
    //     }
    // }
}
