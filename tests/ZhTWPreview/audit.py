"""Conservative inventory of single-line English display candidates; not translation coverage."""
from collections import Counter
from pathlib import Path
import re

root = Path("BossMod")
ui = (root / "RebornUI/TraditionalChineseUi.cs").read_text(encoding="utf-8-sig")
translated = set(re.findall(r'^\s*\["([^"]+)"\] = "', ui.split("DutyNames =")[0], re.M))
planner = (root / "Autorotation/UIStrategyValue.cs").read_text(encoding="utf-8-sig")
options = set(re.findall(r'"([^"\n]+)" (?:or |when |=> )', planner))
literals = re.compile(r'(\$?)"((?:\\.|[^"\\])*)"')
def valid(s):
    return re.search(r'[A-Za-z]{3}', s) and not re.search(r"[\u3400-\u9fff{}]", s)
def entries(source):
    return [s.split("##")[0] for dollar, s in literals.findall(source) if not dollar and "\\" not in s and valid(s.split("##")[0])]

sets = {k: Counter() for k in ("shared", "ultimate", "encounter", "metadata", "planner", "track", "ui")}
for path in sorted(root.rglob("*.cs")):
    rel = path.relative_to(root).as_posix()
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        if line.lstrip().startswith("//"):
            continue
        code = line.split("//")[0]
        if ("hints.Add(" in code or "Hint(" in code or "string hint =" in code) and rel.startswith(("Components/", "Modules/")):
            group = "shared" if rel.startswith("Components/") else ("ultimate" if "/Ultimate/" in rel else "encounter")
            sets[group].update(entries(code))
        if "[PropertyDisplay(" in code or "[ConfigDisplay(" in code or "[PropertyCombo(" in code:
            sets["metadata"].update(entries(code))
        if ".AddOption(" in code and rel.startswith("Autorotation/"):
            sets["planner"].update(entries(code)[1:])
        if "[Option(" in code and rel.startswith("Autorotation/"):
            sets["planner"].update(entries(code)[:1])
        if "[Track(" in code and rel.startswith("Autorotation/"):
            sets["track"].update(entries(code)[:1])
        if rel.startswith(("Autorotation/UI","Autorotation/StrategyRenderer","RebornUI/","Timeline/","BossModule/BossModulePrePullHintsWindow","BossModule/BossModuleConfigWindow","AI/AIManagementWindow","Config/ConfigUI")) and re.search(r'(?:ImGui|M3Widgets|M3Text|UIMisc|ImRaii)\.(?:Button|Banner|Draw|Text\w*|RadioButton|Checkbox|InputText|Selectable|TableSetupColumn|RowSwitch|MenuItem|TreeNode|BeginMenu|CollapsingHeader)\(', code):
            sets["ui"].update(entries(code))

for key, counts in sets.items():
    known = set() if key == "ui" else translated
    if key == "planner":
        known = known | options
    if key == "track":
        known = known | set(re.findall(r'"([^"\n]+)" when Matches\(', planner))
        known = known | set(re.findall(r'"([^"\n]+)" => ActionID.MakeSpell', planner.split("private static ActionID TrackAction")[1].split("internal static string TrackText")[0]))
    if key == "track":
        known = known | set(re.findall(r'"([^"\n]+)" => \(ActionID.MakeSpell', planner.split("private static string? PairedTrackText")[1].split("internal static string TrackText")[0]))
    remaining = Counter({k: v for k, v in counts.items() if k not in known})
    print(f"Inventory {key}: {len(counts)} distinct, {sum(counts.values())} occurrences, {len(remaining)} unmatched distinct, {sum(remaining.values())} unmatched occurrences")
    for s, n in remaining.most_common(90):
        print(f"Review {key}: {n} {s[:140]}")

# Check the production call sites, not just the lookup function.
checks = {
    "AI/AIManagementWindow.cs": ["自動走位：關閉{_windowID}", "自動走位：{(_manager.Beh", "移動至 {destination.X:f1}"],
    "RebornUI/Settings/HomePage.cs": ["提供戰鬥雷達、自動走位與技能冷卻規劃", "不要同時載入 VBM 和 BMR"],
    "Config/ConfigUI.cs": ["_tabs.Select(TabCaption(name))", 'TabCaption("Supported fights")', "Translate(props.Label)", "Translate(props.Tooltip)"],
    "RebornUI/TraditionalChineseUi.cs": ["GeneratedHint(source)", "TranslateCast(source[..(start - 1)])"],
    "Components/CleansableDebuff.cs": ["Cleanse {_affected[i].Name}! ({Noun})"],
    "Components/Dispel.cs": ["Dispel {Targets[0].Name}!"],
    "Util/UIText.cs": ["TraditionalChineseUi.TranslateHint(text)"],
    "BossModule/BossModule.cs": ["UIText.DrawHint(hints[i]", "UIText.DrawHint(hint.Item1"],
    "BossModule/ZoneModule.cs": ["UIText.DrawHint(hints[i]"],
    "BossModule/BossModulePrePullHintsWindow.cs": [
        "M3Text.Bullet(RebornUI.TraditionalChineseUi.TranslateHint(hints[i]))",
        "ImGui.TextUnformatted(RebornUI.TraditionalChineseUi.TranslateHint(hints[i]))",
    ],
    "Autorotation/UIPlanEditorWindow.cs": ["儲存###Save", "刪除###Delete"],
    "Autorotation/UIPresetDatabaseEditor.cs": [
        "另存副本###Save as copy", "尚未儲存的變更###Unsaved modifications",
        'TryGetPropertyValue("payload"', 'ContainsKey("Encounter")',
    ],
    "Autorotation/UIPresetEditor.cs": ["顯示隱藏欄位###Show hidden tracks", "UIStrategyValue.TrackText(ms.Definition.Configs[i])"],
    "Autorotation/UIStrategyValue.cs": ["ImGui.TextWrapped(UIStrategyValue.TrackText(config))", "OptionText(cfg, opt.UIName)", "PairedTrackText(track, BossMod.RebornUI.OfficialTraditionalNames.ActionName)"],
    "RebornUI/Settings/SettingsRenderer.cs": ["TraditionalChineseUi.Translate(field.Label)", "TraditionalChineseUi.Translate(field.Tooltip)"],
}
for file, markers in checks.items():
    data = (root / file).read_text(encoding="utf-8-sig")
    for marker in markers:
        if marker not in data:
            raise AssertionError(f"{file}: missing display path or identifier {marker!r}")
print(f"Passed: {sum(map(len, checks.values()))} source wiring and compatibility checks.")

# Scope the review to visible, interpolated combat hints and paired skill track declarations.
# Do not read player data, serialize translated values, or infer IDs from text.
def inventory_dynamic():
    seen = set()
    paired = []
    for path in sorted(root.rglob("*.cs")):
        rel = path.relative_to(root).as_posix()
        if not rel.startswith(("Components/", "Modules/", "Autorotation/")):
            continue
        data = path.read_text(encoding="utf-8-sig")
        for n, line in enumerate(data.splitlines(), start=1):
            code = line.strip()
            if code.startswith("//"):
                continue
            if rel.startswith("Autorotation/"):
                if "[Track(" in code and ' / ' in code:
                    paired.append(code)
                continue
            if '$"' not in code or not ("hints.Add(" in code or "Hint =" in code or "Hint(" in code):
                continue
            skel = re.sub(r"{[^{}]*}", "{}", code)
            if not re.search("[A-Za-z]{2}", skel.split('$"',1)[-1].rsplit('"',1)[0]):
                continue
            seen.add(skel)
    print("Dynamic candidates (distinct line templates, not runtime coverage):", len(seen))
    print(f"Compound declarations: {len(paired)}; with explicit Actions: {sum('Actions = [' in p for p in paired)}")
    for declaration in paired:
        name = declaration.split('"')[1]
        found = f'"{name}" => (ActionID.MakeSpell' in planner
        if found != ('Actions = [' in declaration):
            raise AssertionError(f"Missing/unverified paired track: {name}")
    print("Passed: paired label declarations with and without registered actions.")
inventory_dynamic()

# Include actual rendered field and enum declarations; no in-place translation of source metadata.
for duty in ("DMU", "FRU"):
    source = (root / f"Modules/Dawntrail/Ultimate/{duty}/{duty}Config.cs").read_text(encoding="utf-8-sig")
    labels = {entry for line in source.splitlines() if line.strip().startswith(("[PropertyDisplay(", "[SectionStart(")) for entry in entries(line)}
    unmatched = labels - translated - {"LPDU", "S>D>A"}
    if unmatched:
        raise AssertionError(f"Review new {duty} settings: {sorted(unmatched)}")
    print(f"Passed: {duty} field, enum and tooltip inventory.")
for path, marker in (("Config/ConfigUI.cs", "UICombo.Bool(label, RebornUI.TraditionalChineseUi.DisplayChoices(combo.Values), ref v)"),
                     ("RebornUI/Settings/SettingsRenderer.cs", "DrawComboRow(row, ref index, TraditionalChineseUi.DisplayChoices(options))")):
    assert marker in (root / path).read_text(encoding="utf-8-sig"), path

# Exact producers for the M09S–M12S additions; the global/shadow hint routes are verified above.
savage_hint_producers = {
    "M09SVampFatale/SanguineScratch.cs": [
        "hints.Add(\"Too far from bat!\")"
    ],
    "M10STheXtremes/FlameFloater.cs": [
        "hints.Add(\"Stretch tether further!\")"
    ],
    "M10STheXtremes/M10STheXtremes.cs": [
        "hints.Add(\"Fire debuff\"",
        "hints.Add(\"Water debuff\""
    ],
    "M11STheTyrant/AssaultEvolved.cs": [
        "hints.Add(\"Party stack\")",
        "hints.Add(\"Spread cones, stay in donut\")"
    ],
    "M12SP1Lindwurm/GrotesquerieAct2.cs": [
        "spawnIndex < 4 ? \"Boss\" : \"Chain\"",
        "var towerNum = (spawnIndex % 4) + 1;",
        "hints.Add($\"Soak {towerType} Tower #{towerNum}\""
    ],
    "M12SP1Lindwurm/GrotesquerieAct3.cs": [
        "\"Cardinals Safe\" : \"Intercardinals Safe\"",
        "DirNorth => \"North\"",
        "DirEast => \"East\"",
        "DirSouth => \"South\"",
        "DirWest => \"West\"",
        "isSupport ? \"Support\" : \"DPS\"",
        "hints.Add($\"Add facing {dirName}, {role}\""
    ],
    "M12SP1Lindwurm/Slaughtershed.cs": [
        "Next: Cleave West -> East",
        "Next: Cleave East -> West",
        "Next: Knockback West -> East",
        "Next: Knockback East -> West",
        "hints.Add(_hintText)"
    ],
    "M12SP2Lindwurm/Replication1.cs": [
        "hints.Add(\"Avoid baiting fire!\")",
        "hints.Add(\"Avoid baiting dark!\")",
        "hints.Add($\"Assignment: {assignment}\"",
        "Assignment.None"
    ],
    "M12SP2Lindwurm/StagingAssignments.cs": [
        "hints.Add(\"Grab correct tether!\")"
    ]
}
for file, markers in savage_hint_producers.items():
    data = (root / "Modules/Dawntrail/Savage" / file).read_text(encoding="utf-8-sig")
    for marker in markers:
        if marker not in data:
            raise AssertionError(f"{file}: Savage hint source no longer matches {marker!r}")
print(f"Passed: {len(savage_hint_producers)} Savage hint producers match the display-only localization scope.")

# Classic ModuleViewer labels and stable state/configuration entry points.
viewer = (root / "Config/ModuleViewer.cs").read_text(encoding="utf-8-sig")
viewer_checks = (
    'ImGui.InputTextWithHint("##search", "例如「沙斯塔夏」"',
    'CalcTextSize("啟用")',
    'TableSetupColumn("啟用###Enabled"',
    'ImGui.TableSetupColumn("##showExpac"',
    'ImGui.TableSetupColumn("##showType"',
    'ImGui.TableSetupColumn("##fight"',
    'ImGui.TextUnformatted(TraditionalChineseUi.Translate(maturityDescription))',
    '冷卻規劃：{planning}',
    '貢獻者：{info.Contributors}',
    '###edit-plan-{plan.Guid}',
    '###new-module-plan',
    'UIPlanDatabaseEditor.StartPlanEditor(_planDB, plan)',
    'group.Info.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase)',
    'group.Info.DisplayName.Contains(_searchText, StringComparison.OrdinalIgnoreCase)',
)
for marker in viewer_checks:
    if marker not in viewer:
        raise AssertionError(f"ModuleViewer: expected display/identity marker {marker!r}")
print(f"Passed: {len(viewer_checks)} classic ModuleViewer display, search, and widget route checks.")
