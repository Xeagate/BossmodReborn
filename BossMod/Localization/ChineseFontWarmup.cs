namespace BossMod;

// Rendering readiness only. Native game/rotation actions do not depend on this gate.
public sealed class ChineseFontWarmup
{
    internal const long TimeoutMilliseconds = 5000;
    private (int LocaleVersion, int DefaultPx, float TextScale, float Dpi) _key;
    private bool _hasKey;
    private long _started;
    private int _readyFrames;
    public bool Stable { get; private set; }
    public bool TimedOut { get; private set; }
    public bool ManualFallback { get; private set; }
    // Never show an asynchronously resized M3 page merely because a timeout expired.
    public bool CanDraw => Stable || ManualFallback;

    public void Reset()
    {
        _hasKey = false;
        _readyFrames = 0;
        Stable = TimedOut = ManualFallback = false;
    }

    public void Begin(int localeVersion, int defaultPx, float textScale, float dpi, long now)
    {
        var key = (localeVersion, defaultPx, textScale, dpi);
        if (_hasKey && _key == key) return;
        Reset();
        _key = key;
        _hasKey = true;
        _started = now;
    }

    public void Observe(bool allExactAndChinese, long now)
    {
        if (!_hasKey || ManualFallback) return;
        if (Stable && allExactAndChinese) return;
        if (Stable) { Stable = false; _readyFrames = 0; _started = now; }
        _readyFrames = allExactAndChinese ? _readyFrames + 1 : 0;
        if (_readyFrames >= 2)
        {
            Stable = true;
            return;
        }
        if (now - _started >= TimeoutMilliseconds)
            TimedOut = true; // recovery panel only; do not automatically expose a resizing fallback
    }

    public void MarkFailure() => TimedOut = true;
    public void AllowManualFallback() { if (TimedOut) ManualFallback = true; }

    public static float RolePx(float logicalRole, float effectiveScale) => logicalRole * effectiveScale;

    public static int PixelKey(float px) => float.IsFinite(px) ? Math.Clamp((int)MathF.Round(px), 1, 256) : 1;
}
