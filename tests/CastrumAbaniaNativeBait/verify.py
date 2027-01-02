"""Compile actual D052 SparkingCurrent component with the native actor lifecycle callback surface."""
from pathlib import Path
import argparse, subprocess, tempfile
p=argparse.ArgumentParser(); p.add_argument('--baseline',action='store_true'); a=p.parse_args()
root=Path(__file__).resolve().parents[2]; here=Path(__file__).resolve().parent
rel='BossMod/Modules/Stormblood/Dungeon/D05CastrumAbania/D052SubjectNumberXXIV.cs'
ref='228104699d7b1da56619a4af7b583259e62d87ae'
if subprocess.run(['git','cat-file','-e',ref],cwd=root,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL).returncode: ref='4d68156b9011786b7b73875cab6f66224cd87856' # byte-identical local tree
s=(subprocess.check_output(['git','show',ref+':'+rel],cwd=root).decode('utf-8-sig') if a.baseline else (root/rel).read_text(encoding='utf-8-sig'))
component=s[s.index('sealed class SparkingCurrent'):s.index('sealed class ThunderII')]
enums=s[s.index('public enum AID'):s.index('public enum IconID')]
with tempfile.TemporaryDirectory(prefix='bmr-castrum-bait-') as d:
 d=Path(d)
 (d/'Component.cs').write_text('namespace BossMod.Stormblood.Dungeon.D05CastrumAbania.D052SubjectNumberXXIV;\n'+enums+component)
 (d/'Program.cs').write_text((here/'Program.cs.txt').read_text())
 (d/'Fixture.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>')
 subprocess.run(['dotnet','restore',str(d/'Fixture.csproj'),'--source',str(d),'-m:1'],check=True)
 subprocess.run(['dotnet','build',str(d/'Fixture.csproj'),'--no-restore','-c','Release','-m:1'],check=True)
 raise SystemExit(subprocess.run(['dotnet',str(d/'bin/Release/net10.0/Fixture.dll')]).returncode)
