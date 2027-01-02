using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

// Descriptions only: never mutate global scale/controls/titles/normal text.
internal static class CjkDescriptionTypography
{
    private static bool Traditional => Loc.Current == UILanguage.ChineseTraditional;

    internal static void HomeDescription(string text, M3TextStyle style)
    {
        using var font = ImRaii.PushFont(Traditional ? M3Fonts.GetFont(CjkLayoutProfile.HomeDescriptionRole * M3.TextScale) : ImGui.GetFont(), Traditional);
        M3Text.Draw(text, style, true);
    }

    internal static void HomeBullet(string text, Vector4 accent)
    {
        using var font = ImRaii.PushFont(Traditional ? M3Fonts.GetFont(CjkLayoutProfile.HomeDescriptionRole * M3.TextScale) : ImGui.GetFont(), Traditional);
        M3Text.Bullet(text, M3TextStyle.Muted, dot: accent);
    }

    internal static M3Card.Scope Card(string id, string title, FontAwesomeIcon icon, Vector4? accent = null, string? subtitle = null)
    {
        // M3Card.Begin draws its title with TitleMedium (16) and subtitle with
        // current font. Use a 14px Traditional Chinese role for this wrapped subtitle only.
        using var font = ImRaii.PushFont(Traditional ? M3Fonts.GetFont(CjkLayoutProfile.CardDescriptionRole * M3.TextScale) : ImGui.GetFont(), Traditional);
        return M3Card.Begin(id, title, icon, accent, subtitle: subtitle);
    }
}
