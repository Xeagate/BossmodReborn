from pathlib import Path
import json,re
root=Path(__file__).resolve().parents[2]
def src(p):return (root/p).read_text(encoding="utf-8-sig")
en=json.loads(src("Localization/en.json")); zh=json.loads(src("Localization/zh-Hant.json"))
assert set(en)==set(zh)
# Fork-specific strings must survive upstream locale replacement.
for key in ("Ice Crystal Silver Amethyst — Special Edition", "Classic teal", "Light edition", "Select special theme", "Switch between deep icy blue and silver-white surfaces for this theme.", "Confirm /xbmrai commands in chat", "Lists all configs; /xbmr cfg <config> <field> <value> changes a setting."):
    assert key in zh and zh[key] != en[key], key
unchanged={k for k in en if en[k]==zh[k]}
assert len(en)==1825 and len(unchanged)==128,(len(en),len(unchanged))
assert all(isinstance(v,str) and v for v in zh.values())
for k,v in zh.items():
    assert sorted(re.findall(r"\{\d+(?:[^{}]*)\}",k))==sorted(re.findall(r"\{\d+(?:[^{}]*)\}",v)),k
# compare all module metadata-visible strings, not just curated examples
attributes=re.compile(r'\[(PropertyDisplay|ConfigDisplay|SectionStart|PropertyCombo)\((.*?)\)\]',re.S)
literal=re.compile(r'"((?:\\.|[^"\\])*)"')
labels=set()
for p in (root/"BossMod/Modules").rglob("*.cs"):
    source="\n".join(line for line in p.read_text(encoding="utf-8-sig").splitlines() if not line.lstrip().startswith("//"))
    for match in attributes.finditer(source):
        for l in literal.findall(match.group(2)):
            try: v=json.loads('"'+l+'"')
            except json.JSONDecodeError: continue
            if re.search(r"[A-Za-z]{3}",v): labels.add(v)
assert len(labels)==525
assert not labels-set(zh),labels-set(zh)
# Existing English service helper remains untouched; official language is verified from returned sheet.
names=src("BossMod/Localization/OfficialTraditionalDisplayNames.cs")
assert "GetExcelSheet<T>(Language.ChineseTraditional)" in names
assert "sheet?.Language == Language.ChineseTraditional" in names
assert "Language.English" in src("BossMod/Plugin/Service.cs")
assert "CollectGlyphText()" in src("BossMod/Localization/Loc.cs")
assert src("BossMod/Localization/Loc.cs").index("MetadataLabel(text)") < src("BossMod/Localization/Loc.cs").index("table.TryGetValue(text")
for name,id in (("Anemos",283),("Pagos",581),("Pyros",598),("Hydatos",639),("Bozja",735),("Zadnor",778)):
    assert f'"{name}" => {id}' in names
    code="\n".join(p.read_text(encoding="utf-8-sig") for p in (root/"BossMod/Modules").rglob(f"{name}.cs"))
    if name in ("Bozja","Zadnor"): code=src("BossMod/Modules/Shadowbringers/Foray/DuelFarm.cs")
    assert re.search(r"ZoneModuleInfo\([^\n]*\b"+str(id)+r"u?\)",code),name
viewer=src("BossMod/UI/Settings/ModuleViewer.cs")
assert "_displayLanguageVersion == Loc.Version" in viewer
assert "DisplayDutyName(module.GroupID" in viewer
assert "DisplayBNpcName(module.NameID)" in viewer
assert "public static string BNpcName(uint id) => FixCase(Service.LuminaRow" in viewer
assert "ConfigID = $\"{typeName}_cfg\"" in viewer
assert "EnableID = $\"##enable-module-{info.PrimaryActorOID:X8}\"" in viewer
assert "group.Info.SearchName.Contains(_searchText" in src("BossMod/UI/Settings/SupportedFights.cs")
assert "###{info.ModuleType.Name} config" in src("BossMod/UI/Settings/EncounterSettingsWindow.cs")
fonts=src("BossMod/UI/StableChineseFonts.cs")
assert "_warmup.MarkFailure()" in fonts and "AllowManualFallback()" in fonts
manifest=json.loads(src("BossMod/XaiverBossModReborn.json"))
assert manifest["Name"]=="Xaiver B.M.R" and manifest["InternalName"]=="XaiverBossModReborn"
assert manifest["Author"]=="Xaiver｜Maintained by Xiaoye" and "繁體中文" in manifest["Description"]
assert "原作：The Combat Reborn Team" in manifest["Description"] and "BSD 3-Clause" in manifest["Description"]
ui=src("BossMod/UI/MaterialUI.cs")
assert "Exact(M3.Body" in fonts and "ChineseFontWarmup.RolePx(role, scale)" in fonts and "M3Fonts.GetFont(requested)" in fonts
assert "role * scale * dpi" not in fonts and "DrawFontRecovery" in ui
assert "FindGlyphNoFallback" in fonts and "font.FontSize - expectedPixelSize" in fonts
assert "M3Tooltip.Handler = DrawLocalizedTooltip;" in ui and "M3Tooltip.Handler = null;" in ui
assert "dalamud.UiBuilder.DefaultFontChanged += StableChineseFonts.RequestReset;" in ui
assert "dalamud.UiBuilder.DefaultFontChanged -= StableChineseFonts.RequestReset;" in ui
assert ui.index("M3.BeginFrame();") < ui.index("StableChineseFonts.Prepare();")
assert "StableChineseFonts.CanDraw && base.DrawConditions()" in src("BossMod/UI/Windows/RebornFoldWindow.cs")
assert "StableChineseFonts.CanDraw && base.DrawConditions()" in src("BossMod/UI/Windows/RebornWindow.cs")
assert "base.DrawConditions() && _inner.DrawConditions()" in src("BossMod/UI/Windows/FoldHost.cs")
assert "_textScaleDraft is { } committedText && !ImGui.IsAnyItemActive()" in src("BossMod/UI/Settings/SettingsWindow.cs")
assert "StableChineseFonts" not in src("BossMod/Plugin/FrameUpdate.cs")
assert "FontGlobalScale" not in fonts and "GlobalScale =" not in fonts
# Do not weaken exclusive ownership with only IsLoaded, which cannot detect enabled loading.
identity=src("BossMod/Plugin/Plugin.cs")
assert "IndependentIdentity.IsStock(plugin.InternalName)" in identity
assert "plugin.IsLoaded" not in identity.split("private bool HasStock()",1)[1].split("private void EnsureIndependent",1)[0]
print(f"PASS: {len(en)} matching locale keys, {len(en)-len(unchanged)} translated, 128 deliberate retained; {len(labels)} module metadata literals present; official-sheet/display identity, local font readiness and strict conflict guard.")

# The CJK adaptation is a plugin-only presentation baseline; stored user values,
# the Material seed, upstream appearance choices and global ImGui remain intact.
profile=src("BossMod/UI/CjkLayoutProfile.cs")
config=src("BossMod/UI/InterfaceConfig.cs")
home=src("BossMod/UI/Settings/HomePage.cs")
assert "12f / 11f" in profile and "ControlFactor = 1.08f" in profile and "SpacingFactor = 1.05f" in profile
assert "ChineseTypography" in config and "CjkLayoutProfile.Effective" in config and "CjkLayoutProfile.UserValue" in config
assert "M3ColorMath.FromRgb" not in profile and "ImGui." not in profile
# Actual narrow explanation surfaces use the same role definitions and warmed
# exact-size glyph cache; no user scale, other language, geometry or icon mutation.
description=src("BossMod/UI/CjkDescriptionTypography.cs")
assert "HomeDescriptionRole = 15f" in profile and "CardDescriptionRole = 14f" in profile
assert description.count("M3Fonts.GetFont(CjkLayoutProfile.HomeDescriptionRole * M3.TextScale)")==2
assert "M3Fonts.GetFont(CjkLayoutProfile.CardDescriptionRole * M3.TextScale)" in description
assert "CjkLayoutProfile.CardDescriptionRole, CjkLayoutProfile.HomeDescriptionRole" in fonts
assert "M3Text.Draw(text, style, true)" in description and "M3Card.Begin(id, title, icon, accent, subtitle: subtitle)" in description
assert "Traditional ?" in description and "ImGui.GetFont(), Traditional)" in description
assert "FontGlobalScale" not in description and "SetWindowFontScale" not in description
assert "CalcTextSize(title)" in home and "CjkLayoutProfile.StackHero" in home and "CjkLayoutProfile.StackBadges" in home
assert "ImRaii.TextWrapPos(0f)" in home and "M3.TextColor(s.OnSurface)" in home
print("PASS: plugin-local CJK type scale, persisted user scale conversion, measured responsive title and theme text roles.")

ice=src("BossMod/UI/IceCrystalTheme.cs")
assert "SeedRgb = 0x87BCE8" in ice
assert "public Color AccentColor = Color.FromRGBA(IceCrystalTheme.SeedRgba)" in config
assert "state.Stored[index] = true;" in src("BossMod/Config/ConfigRoot.cs")
assert "DetectChanges(state" in src("BossMod/Config/ConfigRoot.cs")
assert "UiLightTheme" in config and "IceCrystalTheme.LightMode" in config
assert "public bool IceCrystalLight = false" in config and "IceCrystalTheme.IsSelected" in config
assert "M3Appearance.AccentPresets" in src("BossMod/UI/Settings/SettingsLayout.cs")
assert "Classic teal" in src("BossMod/UI/Settings/SettingsLayout.cs")
assert "Ice Crystal Silver Amethyst — Special Edition (default)" in src("BossMod/UI/Settings/SettingsLayout.cs")
window=src("BossMod/UI/Settings/SettingsWindow.cs")
assert "###ice-crystal" in window and "if (iceSelected)" in window and "###ice-crystal-light" in window
assert "IceCrystalTheme.SeedRgba" in window
assert "FontSize" not in ice and "ImGui" not in ice
assert "IceCrystalTheme" not in fonts
print("PASS: special palette default, explicit user colors and light/dark preference, existing font state preserved.")
