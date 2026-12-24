using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RebornMaterial;

namespace BossMod.RebornUI;

// RebornMaterial 7.5.8.28 asynchronously creates a size-specific plugin font.
// Its Resolve fallback can return another size or ImGui.GetFont() while loading.
// Warm all 11 distinct typographic sizes (within upstream's 12-size cache) and
// the body font before displaying a new Chinese settings window.
internal static class StableChineseFonts
{
    private static readonly ChineseFontWarmup _warmup = new();
    private static readonly float[] _roles = [40, 34, 28, 26, 24, 22, 19, 16, 14, 12, 11];
    private static bool _warned;
    private static int _resetRequested;

    internal static void RequestReset() => System.Threading.Interlocked.Exchange(ref _resetRequested, 1);

    internal static bool CanDraw => Loc.Current != UILanguage.ChineseTraditional || _warmup.CanDraw;

    internal static void Reset()
    {
        _warmup.Reset();
        _warned = false;
    }

    internal static void Prepare()
    {
        try { PrepareCore(); }
        catch (Exception ex)
        {
            // Font initialization failure must never lock the settings window.
            _warmup.FailOpen();
            if (!_warned)
            {
                _warned = true;
                Service.Logger.Warning(ex, "[Localization] Chinese font initialization failed; allowing fallback UI.");
            }
        }
    }

    private static void PrepareCore()
    {
        // Multiple default-font events can arrive while the atlas loads. Do not
        // restart the timeout for an already pending or timed-out generation.
        if (System.Threading.Interlocked.Exchange(ref _resetRequested, 0) != 0 && _warmup.Stable) Reset();
        if (Loc.Current != UILanguage.ChineseTraditional)
        {
            Reset();
            return;
        }
        var now = Environment.TickCount64;
        var scale = M3.TextScale;
        var dpi = ImGuiHelpers.GlobalScale;
        var defaultPx = Service.PluginInterface.UiBuilder.FontDefaultSizePx;
        _warmup.Begin(Loc.Version, ChineseFontWarmup.PixelKey(defaultPx), scale, dpi, now);
        if (_warmup.Stable) return;

        // Resolve uses local atlas handles only; no ImGui global font/style mutation.
        var all = Exact(M3Fonts.GetDefaultFont(scale), ChineseFontWarmup.PixelKey(defaultPx * scale));
        foreach (var role in _roles)
        {
            var px = ChineseFontWarmup.PixelKey(role * scale * dpi);
            all &= Exact(M3Fonts.GetFont(role * scale * dpi), px);
        }
        _warmup.Observe(all, now);
        if (_warmup.TimedOut && !_warned)
        {
            _warned = true;
            Service.Logger.Warning("[Localization] Chinese fonts did not settle within five seconds; allowing the existing fallback UI so settings remain accessible.");
        }
    }

    private static unsafe bool Exact(ImFontPtr font, int expectedPixelSize) =>
        !font.IsNull && font.IsLoaded() && float.IsFinite(font.FontSize) &&
        MathF.Abs(font.FontSize - expectedPixelSize) < 0.51f &&
        font.FindGlyphNoFallback((ushort)'繁') != null &&
        font.FindGlyphNoFallback((ushort)'體') != null &&
        font.FindGlyphNoFallback((ushort)'設') != null;
}
