"""Compile exact Eros production classes against a bounded synthetic harness."""
import pathlib, subprocess, tempfile, os, sys
root=pathlib.Path(__file__).resolve().parents[2]
source=root/'BossMod/Modules/Shadowbringers/Dungeon/D03QitanaRavel/D033Eros.cs'
s=source.read_text(encoding='utf-8-sig')
start=s.index('class Inhale(')
end=s.index('class Glossolalia(', start)
fragment=s[start:end]
with tempfile.TemporaryDirectory(prefix='eros-poison-') as tmp:
    folder=pathlib.Path(tmp)
    (folder/'Eros.cs').write_text(fragment,encoding='utf-8')
    (folder/'Eros.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
    (folder/'Program.cs').write_text((pathlib.Path(__file__).with_name('Harness.cs.txt')).read_text())
    p=subprocess.run([os.environ.get('DOTNET','dotnet'),'run','--project',str(folder/'Eros.csproj')],check=False)
    sys.exit(p.returncode)
