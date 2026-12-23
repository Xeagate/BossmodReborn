using BossMod.Autorotation;
using BossMod.RebornUI;
using Dalamud.Bindings.ImGui;
using RebornMaterial;

namespace BossMod.AI;

internal static class AIControls
{
    private static readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private static readonly ConfigTypeMetadata _metadata = GeneratedConfigMetadata.Get<AIConfig>();

    public static string Label(string field) => TraditionalChineseUi.Translate(_metadata.FieldsByName[field].Display?.Label ?? field);

    public static string Tooltip(string field) => TraditionalChineseUi.Translate(_metadata.FieldsByName[field].Display?.Tooltip ?? "");

    public static (string Text, M3Severity? Severity) Status(AIManager ai)
    {
        if (ai.Beh == null)
        {
            return ("關閉", null);
        }

        if (_config.ForbidMovement)
        {
            return ("啟用中，移動已暫停", M3Severity.Warning);
        }

        if (_config.MovementMode == AIMovementMode.PositionalOnly)
        {
            return ("啟用中，只調整身位", M3Severity.Success);
        }

        if (ai.MasterSlot == PartyState.PlayerSlot)
        {
            return ("啟用中，跟隨自己", M3Severity.Success);
        }

        var master = ai.WorldState.Party[ai.MasterSlot];
        return (master != null ? $"啟用中，跟隨 {master.Name}（隊伍第 {ai.MasterSlot + 1} 位）" : "啟用", M3Severity.Success);
    }

    public static string ShortStatus(AIManager ai)
        => ai.Beh == null ? "關閉" : _config.ForbidMovement ? "暫停" : _config.MovementMode == AIMovementMode.PositionalOnly ? "僅身位" : "啟用";

    public static void SetEnabled(AIManager ai, bool enabled)
    {
        if (enabled)
        {
            ai.SwitchToFollow(_config.FollowSlot);
        }
        else
        {
            ai.SwitchToIdle();
        }
    }

    public static string SlotLabel(WorldState ws, int slot)
    {
        if (slot == PartyState.PlayerSlot)
        {
            return $"第 {slot + 1} 位：自己";
        }

        var name = ws.Party[slot]?.Name;
        return name == null ? $"第 {slot + 1} 位：空位" : $"第 {slot + 1} 位：{name}";
    }

    public static int FollowedSlot(AIConfig config)
        => AIManager.Instance is { Beh: not null } ai ? ai.MasterSlot : Math.Clamp(config.FollowSlot, 0, PartyState.MaxPartySize - 1);

    public static void SetFollowSlot(AIConfig config, int slot)
    {
        config.FollowSlot = slot;
        if (AIManager.Instance is { Beh: not null } ai)
        {
            ai.SwitchToFollow(slot);
        }
    }

    public static bool FollowRow(string label, string? supporting, AIConfig config, WorldState ws, bool enabled = true)
    {
        var slot = FollowedSlot(config);
        if (!M3Widgets.RowCombo($"{label}###ai_follow", ref slot, PartyState.MaxPartySize, i => SlotLabel(ws, i), supporting, enabled: enabled))
        {
            return false;
        }

        SetFollowSlot(config, slot);
        return true;
    }

    public static bool ClassicFollowCombo(string label, AIConfig config, WorldState ws)
    {
        var slot = FollowedSlot(config);
        if (!ImGui.BeginCombo($"{label}###ai_follow", SlotLabel(ws, slot)))
        {
            return false;
        }

        var changed = false;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (ImGui.Selectable(SlotLabel(ws, i), i == slot))
            {
                SetFollowSlot(config, i);
                changed = true;
            }
        }
        ImGui.EndCombo();
        return changed;
    }

    public static void EnabledRow(AIManager ai, bool showStatus)
    {
        var on = ai.Beh != null;
        var supporting = !showStatus ? null : on ? Status(ai).Text : "開啟後會跟隨選取的隊員。也可以輸入 /bmrai on，或點選伺服器資訊列的項目。";
        if (M3Widgets.RowSwitch("自動走位###ai_enabled", ref on, supporting))
        {
            SetEnabled(ai, on);
        }
    }

    public static void PresetRow(AIManager ai, string? supporting)
    {
        var (names, index) = PresetChoices(ai);
        if (M3Widgets.RowCombo("AI 自動循環預設###ai_preset", ref index, names, supporting, search: names.Count > 12))
        {
            SelectPreset(ai, names, index);
        }
    }

    public static void ClassicPresetCombo(AIManager ai)
    {
        var (names, index) = PresetChoices(ai);
        if (ImGui.Combo("AI 自動循環預設###ai_preset", ref index, [.. names], names.Count))
        {
            SelectPreset(ai, names, index);
        }
    }

    private static (List<string> Names, int Index) PresetChoices(AIManager ai)
    {
        var presets = ai.Autorot.Database.Presets.VisiblePresets;
        var current = _config.AIAutorotPresetName;
        var count = presets.Count;
        List<string> names = [with(count + 2)];
        names.Add("不套用預設");
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var name = presets[i].Name;
            names.Add(name);
            if (name == current)
            {
                index = i + 1;
            }
        }

        if (current != null && index == 0)
        {
            names.Add(current);
            index = names.Count - 1;
        }
        return (names, index);
    }

    private static void SelectPreset(AIManager ai, List<string> names, int index)
    {
        Preset? preset = null;
        if (index > 0)
        {
            var presets = ai.Autorot.Database.Presets.VisiblePresets;
            var count = presets.Count;
            for (var i = 0; i < count; ++i)
            {
                if (presets[i].Name == names[index])
                {
                    preset = presets[i];
                    break;
                }
            }

            if (preset == null)
            {
                return;
            }
        }

        ai.SetAIPreset(preset);
        _config.Modified.Fire();
    }
}

public sealed class AIFollowSlotRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var config = (AIConfig)node;
        if (M3.IsInitialized)
        {
            return AIControls.FollowRow(attrs.Label, attrs.Tooltip.Length > 0 ? attrs.Tooltip : null, config, ws);
        }

        ConfigUI.DrawHelp(attrs.Tooltip, nested);
        return AIControls.ClassicFollowCombo(attrs.Label, config, ws);
    }
}
