using BossMod;

var count = 0;
void Check<T>(T expected, T actual, string name)
{
    ++count;
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{name}: expected {expected}, got {actual}");
}

Check(true, ExternalActionGuard.IsOwnActor(7, 7, false), "own living actor");
Check(false, ExternalActionGuard.IsOwnActor(0, 0, false), "zero actor");
Check(false, ExternalActionGuard.IsOwnActor(7, 0, false), "missing own actor");
Check(false, ExternalActionGuard.IsOwnActor(8, 7, false), "different actor");
Check(false, ExternalActionGuard.IsOwnActor(7, 7, true), "dead actor");
for (int i = 0; i < 8; ++i)
{
    bool enabled = (i & 1) != 0, avoid = (i & 2) != 0, ai = (i & 4) != 0;
    Check(ai || (enabled && avoid), ExternalActionGuard.GazeEnabled(enabled, avoid, ai), $"gaze gates {i}");
}

Check(0, ExternalActionGuard.Evaluate(false,false,false,0,0,false,false), "no veto");
Check(1, ExternalActionGuard.Evaluate(true,true,true,2,1,true,true), "gaze first");
Check(2, ExternalActionGuard.Evaluate(false,true,true,2,1,true,true), "pyretic second");
Check(3, ExternalActionGuard.Evaluate(false,false,true,2,10,true,true), "cast hold third");
Check(3, ExternalActionGuard.Evaluate(false,false,false,2,1,true,true), "cast too long");
Check(4, ExternalActionGuard.Evaluate(false,false,true,0,1,true,true), "forbidden target fourth");
Check(5, ExternalActionGuard.Evaluate(false,false,false,1,2,false,true), "action predicate fifth");
Check(0, ExternalActionGuard.Evaluate(false,false,true,0,0,false,false), "instant not cast hold");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,1,false,false), "equal duration");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,float.PositiveInfinity,false,false), "unlimited duration");
Check(0, ExternalActionGuard.Evaluate(false,false,true,float.NaN,0,false,false), "unknown duration");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,-1,false,false), "invalid limit");
Check(0, ExternalActionGuard.Evaluate(false,false,false,1,float.NaN,false,false), "unknown limit");
Console.WriteLine($"Passed {count} isolated read-only action safety checks.");
