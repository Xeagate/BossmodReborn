from pathlib import Path
ipc = Path("BossMod/Integrations/IPCProvider.Configuration.cs").read_text()
aliases = Path("BossMod/Integrations/LegacyAiConfigurationAliases.cs").read_text()
config = Path("BossMod/Automation/Movement/AIConfig.cs").read_text()
assert 'LegacyAiConfigurationAliases.Invoke(args, false, mapped => config.ConsoleCommand(mapped.AsSpan(), save))' in ipc
assert 'LegacyAiConfigurationAliases.Invoke(args, true, mapped => config.SetTransient(mapped.AsSpan()))' in ipc
assert 'Register("Configuration.ClearTransient", config.ClearTransient)' in ipc
assert '"ForbidActions" => ("AllowActions", true)' in aliases
assert '"ManualTarget" => ("ManualTarget2", false)' in aliases
assert '"DisableObstacleMaps" => ("UseObstacleMaps", true)' in aliases
assert '"MinDistance" or "MaxDistanceToTarget"' in aliases
assert 'args[0] != "AIConfig"' in aliases
assert 'bool AllowActions' in config and 'bool ManualTarget2' in config and 'bool UseObstacleMaps' in config
assert 'RoleDistanceThresholds DistanceThresholds' in config
assert 'Service.Config' not in aliases
print("PASS: exact aliases route exclusively through native configuration and transient implementations; legacy per-role distances remain unsynthesized")

for endpoint in ("Config.Get", "Config.Set", "Config.SetTemporary", "Config.ClearTemporary", "Config.Reset"):
    assert f'Register("{endpoint}"' in ipc, endpoint
assert '_disposeActions += subscription.Dispose' in ipc
assert '_disposeActions += modifiedSubscription.Dispose' in ipc
print("PASS: upstream native configuration IPC and subscription disposal preserved")

root = Path("BossMod/Config/ConfigRoot.cs").read_text()
legacy = root[root.index("private void ImportLegacy"):root.index("private void MarkAllDirty")]
assert legacy.index("ConfigConverter.Schema.ConvertPayload") < legacy.index("LegacyAiConfigImport.Adapt(payload)") < legacy.index("state.Node.Deserialize")
assert legacy.index("ConfigFiles.KeepPreStandardCopy(path)") < legacy.index("MarkAllDirty()")
assert "LegacyAiConfigImport.Adapt" not in root[root.index("private void LoadStandard"):root.index("private void ImportLegacy")]
assert 'bool AllowActions = false' in config
assert 'bool.TryParse(nativeResult[0], out var boolean)' in aliases
print("PASS: legacy-only adaptation after native schema conversion; new standard path unaffected")
