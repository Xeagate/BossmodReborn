using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

// Descriptions only: never mutate global scale/controls/titles/normal text.
internal static class CjkDescriptionTypography
{
    internal const float HomeDescriptionRole = 13.3f; // 70% of M3.TitleLarge (19 logical px)
    private static bool Traditional => Loc.Current == UILanguage.ChineseTraditional;

    internal static void HomeDescription(string text, M3TextStyle style)
    {
        using var font = ImRaii.PushFont(Traditional ? M3Fonts.GetFont(HomeDescriptionRole * M3.TextScale) : ImGui.GetFont(), Traditional);
        M3Text.Draw(text, style, true);
    }

    internal static void HomeBullet(string text, Vector4 accent)
    {
        using var font = ImRaii.PushFont(Traditional ? M3Fonts.GetFont(HomeDescriptionRole * M3.TextScale) : ImGui.GetFont(), Traditional);
        M3Text.Bullet(text, M3TextStyle.Muted, dot: accent);
    }

    internal static M3Card.Scope Card(string id, string title, FontAwesomeIcon icon, Vector4? accent = null, string? subtitle = null)
    {
        // M3Card.Begin draws its title with TitleMedium (16) and subtitle with
        // current font. Use BodySmall (12 = 75%) for this measured subtitle only.
        using var font = ImRaii.PushFont(Traditional ? M3.BodySmall : ImGui.GetFont(), Traditional);
        return M3Card.Begin(id, title, icon, accent, subtitle: subtitle);
    }
}
