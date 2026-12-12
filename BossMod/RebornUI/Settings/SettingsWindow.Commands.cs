using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal sealed partial class SettingsWindow
{
    private static readonly (string, string)[] _autorotationCommands =
    [
        ( "ar clear", "清除目前的預設；沒有啟用規劃時不執行自動循環。" ),
        ( "ar disable", "強制停用自動循環；即使規劃正在執行，也不會自動施放技能。" ),
        ( "ar set Preset", "開始執行指定的預設。" ),
        ( "ar toggle", "切換強制停用；若已強制停用，則清除覆寫。" ),
        ( "ar toggle Preset", "切換指定的預設；若該預設已啟用，則清除。" ),
        ( "ar ui", "顯示或隱藏自動循環視窗。" ),
    ];

    private static readonly (string, string)[] _availableOtherCommands =
    [
        ( "", "開啟此視窗。" ),
        ( "restorerotation", "切換施放技能後恢復角色面向的設定。" ),
        ( "resetcolors", "將所有配色恢復為預設值。" ),
        ( "d", "開啟偵錯選單。" ),
        ( "r", "開啟戰鬥回放選單。" ),
        ( "r on/off", "開始或停止錄製戰鬥回放。" ),
        ( "gc", "執行記憶體回收。" ),
        ( "radar", "切換雷達顯示。" ),
        ( "radar on/off", "開啟或關閉雷達顯示。" ),
        ( "radar reset", "把雷達視窗移回畫面中央。" ),
        ( "cfg", "列出所有設定；用 /bmr cfg <config> <field> <value> 修改指定設定。" )
    ];

    private static void DrawCommands()
    {
        DrawCommandCard("cmd_general", "一般", FontAwesomeIcon.Terminal, "/bmr", _availableOtherCommands, 0);
        DrawCommandCard("cmd_ai", "自動走位", FontAwesomeIcon.Robot, "/bmrai", AI.AIManager.Commands, 1);
        DrawCommandCard("cmd_ar", "自動循環", FontAwesomeIcon.Bolt, "/bmr", _autorotationCommands, 2);
    }

    private static void DrawCommandCard(string id, string title, FontAwesomeIcon icon, string prefix, (string, string)[] commands, int index)
    {
        using var card = M3Card.Begin(id, title, icon, M3.AccentFor(index), subtitle: $"使用 {prefix} 開頭");
        using var scope = ImRaii.PushId(id);
        var button = M3Widgets.IconButtonSize;
        foreach (var (args, description) in commands)
        {
            var command = args.Length > 0 ? $"{prefix} {args}" : prefix;
            var row = M3SettingRow.Begin(command, description, new(button, button), M3.Scheme.Primary);
            ImGui.SetCursorScreenPos(row.ControlPosition);
            _ = M3Widgets.CopyIconButton($"##{command}", command, snackbar: $"已複製 {command}");
            M3SettingRow.End(row);
        }
    }
}
