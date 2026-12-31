"""Compile exact existing Gorai event hook against mock host primitives."""
import os,pathlib,subprocess,tempfile,sys
root=pathlib.Path(__file__).resolve().parents[2]
source=root/'BossMod/Modules/Endwalker/Criterion/C02AMR/C022Gorai/ArenaChange.cs'
enumsource=root/'BossMod/Modules/Endwalker/Criterion/C02AMR/C022Gorai/C022GoraiEnums.cs'
import re
aid=re.search(r'\bUnenlightenment\s*=\s*(\d+)\b',enumsource.read_text(encoding='utf-8-sig')).group(1)
with tempfile.TemporaryDirectory(prefix='gorai-arena-') as tmp:
 p=pathlib.Path(tmp)
 (p/'ArenaChange.cs').write_text(source.read_text(encoding='utf-8-sig'))
 (p/'Program.cs').write_text((pathlib.Path(__file__).with_name('Harness.cs.txt')).read_text().replace('/*ACTUAL_AID*/',aid))
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
 sys.exit(subprocess.run([os.environ.get('DOTNET','dotnet'),'run','--project',str(p/'Test.csproj'),'-p:NuGetAudit=false']).returncode)
