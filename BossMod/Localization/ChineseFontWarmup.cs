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
    public bool CanDraw => Stable || TimedOut;

    public void Reset()
    {
        _hasKey = false;
        _readyFrames = 0;
        Stable = TimedOut = false;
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
        if (!_hasKey || Stable) return;
        _readyFrames = allExactAndChinese ? _readyFrames + 1 : 0;
        if (_readyFrames >= 2)
        {
            Stable = true;
            return;
        }
        if (now - _started >= TimeoutMilliseconds)
            TimedOut = true; // keep the UI recoverable if the client cannot build an atlas
    }

    public void FailOpen() => TimedOut = true;

    public static int PixelKey(float px) => float.IsFinite(px) ? Math.Clamp((int)MathF.Round(px), 1, 256) : 1;
}
