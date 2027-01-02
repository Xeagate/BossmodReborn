"""Exact checked-out source fragments; --baseline reproduces the old release."""
import argparse
from pathlib import Path
import subprocess
import tempfile
p=argparse.ArgumentParser();p.add_argument("--baseline", action="store_true");args=p.parse_args()
r=Path(__file__).resolve().parents[2]; test=Path(__file__).resolve().parent
base="c9b86eaa13bec338a633e64e581a145de7f855ac"
def read(path):
    return (subprocess.check_output(["git","show",base+":"+path],cwd=r).decode("utf-8-sig") if args.baseline else (r/path).read_text(encoding="utf-8-sig"))
def fragment(path,ns,start,end):
    body=read(path).split(start,1)[1]
    return "using System.Runtime.InteropServices;\nnamespace "+ns+";\n"+start+(body.split(end,1)[0] if end else body)
with tempfile.TemporaryDirectory() as temp:
    d=Path(temp)
    (d/"Cyclonic.cs").write_text(fragment("BossMod/Modules/Dawntrail/Ultimate/FRU/P1CyclonicBreak.cs","BossMod.Dawntrail.Ultimate.FRU","sealed class P1CyclonicBreakCone","sealed class P1CyclonicBreakAIBait"),encoding="utf-8")
    (d/"Maelstrom.cs").write_text(fragment("BossMod/Modules/Dawntrail/Ultimate/FRU/P4CrystallizeTime.cs","BossMod.Dawntrail.Ultimate.FRU","sealed class P4CrystallizeTimeMaelstrom","sealed class P4CrystallizeTimeDarkWater"),encoding="utf-8")
    (d/"Rhalgr.cs").write_text(fragment("BossMod/Modules/Endwalker/Alliance/A12Rhalgr/RhalgrBeacon.cs","BossMod.Endwalker.Alliance.A12Rhalgr","sealed class RhalgrBeaconKnockback",None),encoding="utf-8")
    for f in ["Stubs.cs.txt","Program.cs.txt"]:
        (d/f.removesuffix(".txt")).write_text((test/f).read_text(encoding="utf-8"),encoding="utf-8")
    (d/"Fixture.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>',encoding="utf-8")
    raise SystemExit(subprocess.run(["dotnet","run","--project",str(d/"Fixture.csproj"),"-c","Release","-p:NuGetAudit=false"],cwd=d).returncode)
