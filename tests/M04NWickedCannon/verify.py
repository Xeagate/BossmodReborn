"""Compile exact native M04N source against a deliberately small event fixture."""
import argparse
import subprocess
import tempfile
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--baseline',choices=['cast','caster','extra','shell']);args=p.parse_args()
r=Path(__file__).resolve().parents[2];t=Path(__file__).resolve().parent;base='473c10cede8e379c7d18f93160985e4803b81d60'
module='BossMod/Modules/Dawntrail/Raid/M04NWickedThunder/'
with tempfile.TemporaryDirectory(prefix='m04n-native-cannon-') as d:
 d=Path(d)
 for f in ['WickedCannon.cs','M04NWickedThunderEnums.cs']:
  txt=subprocess.check_output(['git','show',base+':'+module+f],cwd=r).decode('utf-8-sig') if args.baseline else (r/module/f).read_text(encoding='utf-8-sig')
  (d/f).write_text(txt,encoding='utf-8')
 (d/'Program.cs').write_text((t/'Program.cs.txt').read_text(encoding='utf-8'),encoding='utf-8')
 (d/'Fixture.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>',encoding='utf-8')
 raise SystemExit(subprocess.run(['dotnet','run','--project',str(d/'Fixture.csproj'),'-c','Release','--',args.baseline or 'all'],cwd=d).returncode)
