"""Compile actual shared Normal/Savage Sweetheart and M02N Fracture components using mocked event inputs."""
from pathlib import Path
import argparse,subprocess,tempfile
p=argparse.ArgumentParser();p.add_argument('--baseline',choices=['orb','tower']);a=p.parse_args()
root=Path(__file__).resolve().parents[2];here=Path(__file__).resolve().parent
base='a591b6666c82886e4328358a9bbe000a7ff22b14'
folder='BossMod/Modules/Dawntrail/Raid/M02NHoneyBLovely/'
def read(f):
    if a.baseline:return subprocess.check_output(['git','show',base+':'+f],cwd=root).decode('utf-8-sig')
    return (root/f).read_text(encoding='utf-8-sig')
sweet=read(folder+'Sweethearts.cs').replace('[with(34)]','[]') # capacity hint only; compiler-independent fixture
norm=read(folder+'M02NHoneyBLovely.cs')
fracture=norm[norm.index('sealed class Fracture'):norm.index('[ModuleInfo')]
savage=read('BossMod/Modules/Dawntrail/Savage/M02SHoneyBLovely/HoneyBLiveBeat.cs')
alias=next(l for l in savage.splitlines() if l.startswith('sealed class SweetheartsS'))
with tempfile.TemporaryDirectory(prefix='bmr-honey-lifecycle-') as d:
    d=Path(d)
    (d/'Sweethearts.cs').write_text(sweet)
    (d/'Normal.cs').write_text('namespace BossMod.Dawntrail.Raid.M02NHoneyBLovely;\n'+fracture)
    (d/'NormalEnums.cs').write_text(read(folder+'M02NHoneyBLovelyEnums.cs'))
    (d/'Savage.cs').write_text('namespace BossMod.Dawntrail.Savage.M02SHoneyBLovely;\n'+alias)
    (d/'SavageEnums.cs').write_text(read('BossMod/Modules/Dawntrail/Savage/M02SHoneyBLovely/M02SHoneyBLovelyEnums.cs'))
    (d/'Program.cs').write_text((here/'Program.cs.txt').read_text())
    (d/'Fixture.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>')
    subprocess.run(['dotnet','restore',str(d/'Fixture.csproj'),'--source',str(d),'-m:1'],check=True)
    subprocess.run(['dotnet','build',str(d/'Fixture.csproj'),'--no-restore','-c','Release','-m:1'],check=True)
    raise SystemExit(subprocess.run(['dotnet',str(d/'bin/Release/net10.0/Fixture.dll'),a.baseline or 'all']).returncode)
