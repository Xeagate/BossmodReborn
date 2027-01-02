namespace BossMod.RebornUI;

// Local presentation only: retain persisted user scale values and the normal
// Material palette. The smallest 11px type role becomes 12px at 1x text scale
// (before the user's DPI), with measured room for full-width Chinese glyphs.
// This profile never changes Dalamud or game font/style settings.
public static class CjkLayoutProfile
{
    public const float TextFactor = 12f / 11f;
    public const float ControlFactor = 1.08f;
    public const float SpacingFactor = 1.05f;
    // Dense Traditional Chinese explanatory text needs its own readable roles.
    public const float HomeDescriptionRole = 15f;
    public const float CardDescriptionRole = 14f;

    public static float Effective(float userValue, bool traditional, float factor)
        => (float.IsFinite(userValue) ? userValue : 1f) * (traditional ? factor : 1f);

    // A material component may write an effective value. Convert back to user
    // units so a read/write roundtrip never compounds the language baseline.
    public static float UserValue(float effective, bool traditional, float factor)
        => float.IsFinite(effective) ? effective / (traditional ? factor : 1f) : 1f;

    // Widths are measured with the actual active ImGui font; both text and logo
    // must fit before selecting the horizontal layout. No Latin character count.
    public static bool StackHero(float available, float logo, float gap, float title, float badges)
        => !float.IsFinite(available) || available < logo + gap + MathF.Max(title, badges);

    public static bool StackBadges(float available, float badges) => available < badges;
}
