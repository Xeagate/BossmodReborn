"""Compile exact production Hermes bait component against bounded native-event fixture.
Reference: AEAssistDev/AEAssist ea881442d55304a7c61e11806fe05963139ab6bb (Issue 427).
The baseline is exact published .3909. This is not a game execution test.
"""
import os, pathlib, subprocess, tempfile, sys
root=pathlib.Path(__file__).resolve().parents[2]
source="BossMod/Modules/Endwalker/Dungeon/D04KtisisHyperboreia/D043Hermes.cs"
baseline="--baseline" in sys.argv
s=(subprocess.check_output(["git","show","55c108f6627c0aefa3c4c0018ecd11468734e90f:"+source],cwd=root).decode("utf-8-sig") if baseline else (root/source).read_text(encoding="utf-8-sig"))
fragment=s[s.index("sealed class TrueAeroFirst"):s.index("sealed class TrueAeroRepeat")]
with tempfile.TemporaryDirectory(prefix="hermes-aero-") as tmp:
    p=pathlib.Path(tmp)
    (p/"Fragment.cs").write_text(fragment,encoding="utf-8")
    for name in ("Base","Program"):
        (p/(name+".cs")).write_text(pathlib.Path(__file__).with_name(name+".cs.txt").read_text(encoding="utf-8"),encoding="utf-8")
    (p/"Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>')
    dotnet=os.environ.get("DOTNET","dotnet")
    subprocess.run([dotnet,"build",str(p/"Test.csproj"),"-c","Release","-m:1","-p:UseSharedCompilation=false","-p:NuGetAudit=false","-v","minimal"],check=True)
    sys.exit(subprocess.run([dotnet,str(p/"bin/Release/net10.0/Test.dll")]).returncode)
