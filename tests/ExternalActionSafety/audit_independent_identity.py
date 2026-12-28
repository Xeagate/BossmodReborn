from pathlib import Path
import json
R = Path(__file__).resolve().parents[2]
def src(arg): return (R / arg).read_text(encoding="utf-8-sig")
identity = src("BossMod/Plugin/IndependentIdentity.cs")
plugin = src("BossMod/Plugin/Plugin.cs")
assert 'StockInternalName = "BossModReborn"' in identity
assert 'InternalName = "XaiverBossModReborn"' in identity
assert 'IpcPrefix = InternalName + "."' in identity
for path in ["manifest.json", "BossMod/XaiverBossModReborn.json"]:
    m = json.loads(src(path))
    assert m["InternalName"] == "XaiverBossModReborn"
    assert m["DalamudApiLevel"] == 15
    assert m["Author"] == "Xaiver｜Maintained by Xiaoye"
    assert "原作：The Combat Reborn Team" in m["Description"]
    assert "BSD 3-Clause" in m["Description"] and "不可與原版同時安裝" in m["Description"]
assert not (R / "BossMod/BossModReborn.json").exists()
assert "Copyright (c) The Combat Reborn Team" in src("THIRD_PARTY_NOTICES.md")
assert "Copyright (c) 2022-2024, Andrew Gilewsky" in src("LICENSE")
assert "BSD 3-Clause License" in src("LICENSE")
csproj = src("BossMod/BossModReborn.csproj")
assert "<AssemblyName>XaiverBossModReborn</AssemblyName>" in csproj
assert "<RootNamespace>BossModReborn</RootNamespace>" in csproj
assert "$(OutputPath)XaiverBossModReborn.*" in csproj
for file in (R/"BossMod/Integrations").glob("IPCProvider*.cs"):
    for line in file.read_text(encoding="utf-8-sig").splitlines():
        if "GetIpcProvider" in line:
            assert "IndependentIdentity.Ipc(" in line, line
assert 'Register("Provider.Identity", () => IndependentIdentity.InternalName)' in src("BossMod/Integrations/IPCProvider.cs")
constructor = plugin.split("public Plugin(",1)[1].split("public async Task LoadAsync",1)[0]
assert constructor.index("EnsureIndependent();") < constructor.index("IndependentConfigMigration.CopyIfAbsent(")
assert constructor.index("EnsureIndependent();") < constructor.index("Resolver.GetInstance.Setup(")
init = plugin.split("private unsafe void InitOnFrameworkThread()",1)[1].split("private int _disposed;",1)[0]
assert init.index("EnsureIndependent();") < init.index("Dx11ArenaRenderer.Initialize(")
assert init.index("EnsureIndependent();") < init.index("_ipc = new(")
assert "if (HasStock()) { DisableForConflict(); return; }" in plugin
assert "IndependentIdentity.IsStock(plugin.InternalName)" in plugin
assert "if (_dalamud.InstalledPlugins is not { } plugins) return true;" in plugin
assert "if (!HasStock()) { _frame.Run(); return; }" in plugin
assert "Interlocked.Exchange(ref _disposed, 1)" in plugin
assert "_disposeTask ??= DisposeCoreAsync()" in plugin
assert "File.Move(temp, forkFile, overwrite: false)" in identity
assert "File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: false)" in identity
assert "if (File.Exists(forkFile) || Directory.Exists(forkFile)) return false;" in identity
assert 'AddHandler("/xbmr"' in src("BossMod/Plugin/PluginCommands.cs")
assert 'AddHandler("/xbmrai"' in src("BossMod/Automation/Movement/AICommands.cs")
assert "UILanguage Language = UILanguage.ChineseTraditional" in src("BossMod/UI/InterfaceConfig.cs")
publish = src(".github/workflows/publish.yml")
assert "'xaiver-bmr-*.*.*.*'" in publish
assert "XaiverBossModReborn.zip" in publish and "latest.zip\n" not in publish.split("name: Zip Plugin")[1]
assert "LICENSE, THIRD_PARTY_NOTICES.md" in publish
print("PASS: independent manifest/assembly/resource identity, namespaced IPC and commands, conflict entry-point order, copy-only migration, release artifact isolation.")
