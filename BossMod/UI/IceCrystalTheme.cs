using System.Numerics;

namespace BossMod.RebornUI;

// A plugin-local, opt-in Material seed. Its generated Primary is icy blue,
// Tertiary amethyst, and the neutral scheme is silver/white. Explicitly selected
// legacy or custom colors remain unchanged.
public static class IceCrystalTheme
{
    public const uint SeedRgb = 0x87BCE8;
    public const uint SeedRgba = (SeedRgb << 8) | 0xFF;

    public static bool IsSelected(uint rgba) => rgba == SeedRgba;

    public static bool MatchesSwatch(Vector4 color) =>
        MathF.Abs(color.X - 0x87 / 255f) < .0005f &&
        MathF.Abs(color.Y - 0xBC / 255f) < .0005f &&
        MathF.Abs(color.Z - 0xE8 / 255f) < .0005f;

    public static bool LightMode(uint rgba, bool lightPreference) => IsSelected(rgba) && lightPreference;
}
