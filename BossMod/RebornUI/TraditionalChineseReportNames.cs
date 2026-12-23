namespace BossMod.RebornUI;

// Display-only fallback from the Traditional Chinese reports index, NOT a game client sheet.
// BMR ContentFinderCondition IDs are matched independently to each indexed encounter.
// See docs/zh-tw-name-provenance.md. Do not add unverified actions or duties here.
internal static class TraditionalChineseReportNames
{
    public const string DutyIndexVersion = "2026-12-12.1";

    public static string? Duty(uint cfcId) => cfcId switch
    {
        280 => "絕 巴哈姆特殲滅戰",
        539 => "絕 究極神兵破壞作戰",
        694 => "絕 亞歷山大殲滅戰",
        788 => "絕 龍詩戰爭",
        908 => "絕 歐米茄驗證戰",
        1006 => "絕 光暗未來殲滅戰",
        _ => null,
    };
}
