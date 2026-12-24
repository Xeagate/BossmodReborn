using System.Text.Json;
using System.Text.Json.Nodes;

namespace BossMod;

// Old Xeagate .13 snapshots use ForbidActions / ManualTarget rather than the
// upstream predecessor's ForbidActions2 / ManualTarget2. Adapt a converted
// legacy payload only; never read live settings or override modern choices.
internal static class LegacyAiConfigImport
{
    internal const string Node = "BossMod.AI.AIConfig";

    internal static void Adapt(JsonNode payload)
    {
        if (payload is not JsonObject obj || obj[Node] is not JsonObject ai)
            return;

        // Old ForbidActions=false was the default and the old serializer wrote
        // defaults. It is not affirmative permission to enable the new AI.
        // Even old true/invalid should fail closed. A valid already-converted
        // AllowActions is authoritative, including upstream ForbidActions2.
        if (ai.ContainsKey("ForbidActions") && !Boolean(ai["AllowActions"], out _))
            ai["AllowActions"] = false;

        if (!Boolean(ai["ManualTarget2"], out _) && Boolean(ai["ManualTarget"], out var manual))
            ai["ManualTarget2"] = manual;

        // Normally upstream's V13 converter handles this; retain a bounded
        // fallback for legacy snapshots missing that conversion. Do not touch
        // native modern settings or per-role distance fields.
        if (!Boolean(ai["UseObstacleMaps"], out _) && Boolean(ai["DisableObstacleMaps"], out var disabled))
            ai["UseObstacleMaps"] = !disabled;
    }

    private static bool Boolean(JsonNode? node, out bool value)
    {
        value = false;
        return node is JsonValue json && (json.GetValueKind() is JsonValueKind.True or JsonValueKind.False)
            && json.TryGetValue<bool>(out value);
    }
}
