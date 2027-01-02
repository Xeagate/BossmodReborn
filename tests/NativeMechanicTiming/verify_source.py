"""Verify all three files exactly equal merged CombatReborn upstream #1450.
No plugin interface, new path calculation, predicted safe spots, or IPC changes.
"""
import pathlib,subprocess
r=pathlib.Path(__file__).resolve().parents[2]
files={
"BossMod/Modules/Dawntrail/Ultimate/FRU/P1CyclonicBreak.cs":"79c0bc670ce8441fc9f8b317736a47ffea72bf99",
"BossMod/Modules/Dawntrail/Ultimate/FRU/P4CrystallizeTime.cs":"0e3e271e5914e3a6d4d680d3cd99815009bab978",
"BossMod/Modules/Endwalker/Alliance/A12Rhalgr/RhalgrBeacon.cs":"b8877d3fda46ced35ccd308dd30b76bfc26663f4",
}
for path,expected in files.items():
    actual=subprocess.check_output(["git","hash-object",path],cwd=r,text=True).strip()
    assert actual==expected,(path,actual,expected)
    print("PASS exact upstream native source",path,actual)
