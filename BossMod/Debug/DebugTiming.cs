using Dalamud.Bindings.ImGui;

namespace BossMod;

public sealed class DebugTiming
{
    uint _prevFrameCounter;
    long _prevQPC;

    public unsafe void Draw()
    {
        var fwk = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework.Instance();
        var dtReal = (double)(fwk->PerformanceCounterValue - _prevQPC) / fwk->PerformanceCounterFrequency;
        ImGui.TextUnformatted($"影格計數： {fwk->FrameCounter}");
        ImGui.TextUnformatted($"有效影格時間： {fwk->FrameDeltaTime}");
        ImGui.TextUnformatted($"影格率： {fwk->FrameRate}");
        ImGui.TextUnformatted($"強制指定影格時間： {fwk->FrameDeltaTimeOverride}");
        ImGui.TextUnformatted($"強制指定下一影格時間： {fwk->NextFrameDeltaTimeOverride}");
        ImGui.TextUnformatted($"影格時間倍率： {fwk->FrameDeltaFactor}");
        ImGui.TextUnformatted($"遊戲更新速度倍率： {fwk->GameSpeedMultiplier}");
        ImGui.TextUnformatted($"QPC 頻率： {fwk->PerformanceCounterFrequency}");
        ImGui.TextUnformatted($"QPC 計數值： {fwk->PerformanceCounterValue}");
        ImGui.TextUnformatted($"原始時間差： {fwk->RealFrameDeltaTime}");
        ImGui.TextUnformatted($"實際時間差： {dtReal} = 原始值 + {dtReal - fwk->RealFrameDeltaTime}");
        ImGui.TextUnformatted($"時間差（毫秒）： {fwk->FrameDeltaTimeMSInt} + {fwk->FrameDeltaTimeMSRem}");
        ImGui.TextUnformatted($"時間差（微秒）： {fwk->FrameDeltaTimeUSInt} + {fwk->FrameDeltaTimeUSRem}");
        ImGui.TextUnformatted($"計時器時間： {DateTime.UnixEpoch.AddSeconds(fwk->UtcTime.Timestamp)}");
        _prevFrameCounter = fwk->FrameCounter;
        _prevQPC = fwk->PerformanceCounterValue;
    }
}
