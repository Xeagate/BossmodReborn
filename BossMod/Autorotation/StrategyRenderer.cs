using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Autorotation;

public class TargetingRenderer : TrackRenderer
{
    public override void DrawLabel(StrategyContext context, StrategyConfig config)
    {
        ImGui.Text("選擇目標");
        ImGui.SameLine();
        UIMisc.HelpMarker("這裡只決定循環模組對誰施放技能，不會切換遊戲內選定的目標。\n\n若要自動切換目標，請使用「AI → 自動選擇目標」。");
    }

    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var ix = value.Option;
        var modified = false;
        var opt = (Targeting)ix;

        var forcepri = opt == Targeting.AutoPrimary;
        var trypri = forcepri || opt == Targeting.AutoTryPri;

        if (ImGui.RadioButton("使用玩家目前的目標###Use player's target", opt == Targeting.Manual))
        {
            value.Option = 0;
            modified = true;
        }
        if (ImGui.RadioButton("自動選擇最佳目標###Automatically pick best target", opt != Targeting.Manual))
        {
            if (opt != Targeting.Auto)
            {
                value.Option = 1;
                modified = true;
            }
        }
        using (ImRaii.Disabled(opt == Targeting.Manual))
        {
            ImGui.Indent();
            if (ImGui.Checkbox("確保命中玩家目前的目標###Make sure player's target is hit", ref trypri))
            {
                value.Option = trypri ? 3 : 1;
                modified = true;
            }
            using (ImRaii.Disabled(!trypri))
            {
                if (ImGui.Checkbox("玩家沒有目標時不出手###Do nothing if the player doesn't have a target", ref forcepri))
                {
                    value.Option = forcepri ? 2 : 3;
                    modified = true;
                }
            }
            ImGui.Unindent();
        }

        return modified;
    }
}

public class OffensiveStrategyRenderer : TrackRenderer
{
    private static readonly List<string> optionNames = ["自動", "停用", "強制"];

    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value) => UICombo.Radio(typeof(OffensiveStrategy), ref value.Option, true, i => optionNames.BoundSafeAt(i, "")!);
}

public class DefaultOnRenderer : TrackRenderer
{
    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var enabled = value.Option == 0;

        if (ImGui.Checkbox("啟用###Enabled", ref enabled))
        {
            value.Option = enabled ? 0 : 1;
            return true;
        }

        return false;
    }
}

public class DefaultOffRenderer : TrackRenderer
{
    public override bool DrawValue(StrategyContext context, StrategyConfigTrack config, ref StrategyValueTrack value)
    {
        var enabled = value.Option == 1;

        if (ImGui.Checkbox("啟用###Enabled", ref enabled))
        {
            value.Option = enabled ? 1 : 0;
            return true;
        }

        return false;
    }
}
