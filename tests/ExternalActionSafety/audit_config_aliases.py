from pathlib import Path
ipc = Path("BossMod/Integrations/IPCProvider.Configuration.cs").read_text()
aliases = Path("BossMod/Integrations/LegacyAiConfigurationAliases.cs").read_text()
config = Path("BossMod/Automation/Movement/AIConfig.cs").read_text()
assert 'LegacyAiConfigurationAliases.Invoke(args, false, mapped => Service.Config.ConsoleCommand(mapped.AsSpan(), save))' in ipc
assert 'LegacyAiConfigurationAliases.Invoke(args, true, mapped => Service.Config.SetTransient(mapped.AsSpan()))' in ipc
assert 'Register("Configuration.ClearTransient", () => Service.Config.ClearTransient())' in ipc
assert '"ForbidActions" => ("AllowActions", true)' in aliases
assert '"ManualTarget" => ("ManualTarget2", false)' in aliases
assert '"DisableObstacleMaps" => ("UseObstacleMaps", true)' in aliases
assert '"MinDistance" or "MaxDistanceToTarget"' in aliases
assert 'args[0] != "AIConfig"' in aliases
assert 'bool AllowActions' in config and 'bool ManualTarget2' in config and 'bool UseObstacleMaps' in config
assert 'RoleDistanceThresholds DistanceThresholds' in config
assert 'Service.Config' not in aliases
print("PASS: exact aliases route exclusively through native configuration and transient implementations; legacy per-role distances remain unsynthesized")
