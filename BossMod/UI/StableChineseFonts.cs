using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using RebornMaterial;

namespace BossMod.RebornUI;

// RebornMaterial 7.5.8.29 asynchronously creates a size-specific plugin font.
// Its Resolve fallback can return another size or ImGui.GetFont() while loading.
// Warm the exact sizes M3.SizedFont actually resolves: role * effective TextScale,
// NOT an additional GlobalScale. Keep twelve distinct role sizes at most,
// plus separate default and mono caches, before showing any themed content.
internal static class StableChineseFonts
{
    private static readonly ChineseFontWarmup _warmup = new();
    private static readonly float[] _roles = [40, 34, 28, 26, 24, 22, 19, 16, CjkLayoutProfile.CardDescriptionRole, CjkLayoutProfile.HomeDescriptionRole, 12, 11];
    private static bool _warned;
    private static int _resetRequested;

    internal static void RequestReset() => System.Threading.Interlocked.Exchange(ref _resetRequested, 1);

    internal static bool CanDraw => Loc.Current != UILanguage.ChineseTraditional || _warmup.CanDraw;

    internal static bool ManualFallback => _warmup.ManualFallback;
    internal static bool TimedOut => _warmup.TimedOut;
    internal static void AllowManualFallback() => _warmup.AllowManualFallback();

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
            // A separate native-font recovery panel remains available.
            _warmup.MarkFailure();
            if (!_warned)
            {
                _warned = true;
                Service.Logger.Warning(ex, "[Localization] Chinese font initialization failed; showing recovery choice.");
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
        if (_warmup.ManualFallback) return;

        // Resolve uses local atlas handles only; no ImGui global font/style mutation.
        var all = Exact(M3.Body, ChineseFontWarmup.PixelKey(defaultPx * scale));
        // Commands use a separate mono cache; it intentionally does not carry CJK glyphs.
        // At 1x M3Fonts uses the host mono font directly, so its size is the existing host size.
        var mono = M3.Mono;
        all &= !mono.IsNull && mono.IsLoaded() && float.IsFinite(mono.FontSize)
            && (MathF.Abs(scale - 1f) < .005f || MathF.Abs(mono.FontSize - ChineseFontWarmup.PixelKey(defaultPx * scale)) < .51f);
        foreach (var role in _roles)
        {
            var requested = ChineseFontWarmup.RolePx(role, scale);
            all &= Exact(M3Fonts.GetFont(requested), ChineseFontWarmup.PixelKey(requested));
        }
        _warmup.Observe(all, now);
        if (_warmup.TimedOut && !_warned)
        {
            _warned = true;
            Service.Logger.Warning("[Localization] Chinese fonts did not settle within five seconds; recovery panel permits explicit retry or temporary fallback.");
        }
    }

    private static unsafe bool Exact(ImFontPtr font, int expectedPixelSize) =>
        !font.IsNull && font.IsLoaded() && float.IsFinite(font.FontSize) &&
        MathF.Abs(font.FontSize - expectedPixelSize) < 0.51f &&
        font.FindGlyphNoFallback((ushort)'繁') != null &&
        font.FindGlyphNoFallback((ushort)'體') != null &&
        font.FindGlyphNoFallback((ushort)'設') != null;
}
