import argparse
import pathlib
import subprocess
import tempfile

p = argparse.ArgumentParser()
p.add_argument("--baseline", action="store_true")
args = p.parse_args()
root = pathlib.Path(__file__).resolve().parents[2]
source = "BossMod/Modules/Endwalker/Dungeon/D04KtisisHyperboreia/D043Hermes.cs"
base = "BossMod/Encounters/Components/LineOfSightAOE.cs"
prior = "4614b0d0e1c8c34608257978a0ab6206f4af78d7"
test = pathlib.Path(__file__).resolve().parent
def read(path):
    if args.baseline:
        return subprocess.check_output(["git", "show", f"{prior}:{path}"], cwd=root).decode("utf-8-sig")
    return (root / path).read_text(encoding="utf-8-sig")
fragment = read(source).split("sealed class TrueAeroIVLOS",1)[1].split("sealed class D043HermesStates",1)[0]
nativebase = read(base).split("public abstract class CastLineOfSightAOEComplex",1)[0]
with tempfile.TemporaryDirectory() as tmp:
    dest = pathlib.Path(tmp)
    for filename in ["Base.cs.txt","Program.cs.txt"]:
        (dest / filename.removesuffix(".txt")).write_text((test / filename).read_text(encoding="utf-8"),encoding="utf-8")
    (dest / "Fragment.cs").write_text("namespace BossMod;\nsealed class TrueAeroIVLOS"+fragment,encoding="utf-8")
    (dest / "NativeBase.cs").write_text(nativebase,encoding="utf-8")
    (dest / "Test.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>',encoding="utf-8")
    proc = subprocess.run(["dotnet","run","--project",str(dest / "Test.csproj"),"-c","Release","-p:NuGetAudit=false"])
    raise SystemExit(proc.returncode)
