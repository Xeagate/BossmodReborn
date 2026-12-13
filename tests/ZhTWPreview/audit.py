"""Conservative inventory of single-line English display candidates; not translation coverage."""
from collections import Counter
from pathlib import Path
import re

root = Path("BossMod")
ui = (root / "RebornUI/TraditionalChineseUi.cs").read_text(encoding="utf-8-sig")
translated = set(re.findall(r'^\s*\["([^"]+)"\] = "', ui.split("DutyNames =")[0], re.M))
planner = (root / "Autorotation/UIStrategyValue.cs").read_text(encoding="utf-8-sig")
options = set(re.findall(r'"([^"\n]+)" (?:or |when |=> )', planner))
literals = re.compile(r'(?<![\\$])"([^"\\]+)"')
def valid(s):
    return re.search(r'[A-Za-z]{3}', s) and not re.search(r"[\u3400-\u9fff{}]", s)
def entries(source):
    return [s.split("##")[0] for s in literals.findall(source) if valid(s.split("##")[0])]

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
            sets["planner"].update(entries(code))
        if "[Track(" in code and rel.startswith("Autorotation/"):
            sets["track"].update(entries(code))
        if rel.startswith(("Autorotation/UI","Autorotation/StrategyRenderer","RebornUI/","Timeline/")) and re.search(r'(?:ImGui|M3Widgets|UIMisc|ImRaii)\.(?:Button|Text\w*|RadioButton|Checkbox|InputText|Selectable|TableSetupColumn|RowSwitch|MenuItem|TreeNode|BeginMenu|CollapsingHeader)\(', code):
            sets["ui"].update(entries(code))

for key, counts in sets.items():
    known = set() if key == "ui" else translated
    if key == "planner":
        known = known | options
    remaining = Counter({k: v for k, v in counts.items() if k not in known})
    print(f"Inventory {key}: {len(counts)} distinct, {sum(counts.values())} occurrences, {len(remaining)} unmatched distinct, {sum(remaining.values())} unmatched occurrences")
    for s, n in remaining.most_common(90):
        print(f"Review {key}: {n} {s[:140]}")
