"""Compile exact production SludgeVoidzone and Voidzone base against bounded mock events.
Baseline is exact published .3908, not a reimplementation. No game is operated.
Fixture positions and timings: AEAssistDev/AEAssist b6d16c90d46b6a48cb4b55334011355b49a9cac0, #416.
"""
import os, pathlib, subprocess, tempfile, sys
root=pathlib.Path(__file__).resolve().parents[2]
source='BossMod/Modules/Dawntrail/Dungeon/D07TenderValley/D074GreatestSerpentOfTural.cs'
base='BossMod/Encounters/Components/Voidzone.cs'
baseline='--baseline' in sys.argv
def read(path):
    if baseline:
        return subprocess.check_output(['git','show','0af320f6a9464ed4779d1d78815748e892c4895e:'+path],cwd=root).decode('utf-8-sig')
    return (root/path).read_text(encoding='utf-8-sig')
s=read(source)
fragment=s[s.index('abstract class SludgeVoidzone'):s.index('sealed class DubiousTulidisasterGreatestLabyrinthFlood')]
body=read(base)
body=body[body.index('public class Voidzone('):body.index('// voidzone that appears')]
with tempfile.TemporaryDirectory(prefix='tender-sludge-') as tmp:
    p=pathlib.Path(tmp)
    (p/'Fragment.cs').write_text('using System.Runtime.InteropServices;\n'+fragment, encoding='utf-8')
    (p/'Base.cs').write_text('using System.Runtime.InteropServices;\nnamespace Components;\n'+body, encoding='utf-8')
    (p/'Program.cs').write_text(pathlib.Path(__file__).with_name('Harness.cs.txt').read_text(encoding='utf-8'), encoding='utf-8')
    (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><LangVersion>preview</LangVersion></PropertyGroup></Project>')
    dotnet=os.environ.get('DOTNET','dotnet')
    subprocess.run([dotnet,'build',str(p/'Test.csproj'),'-c','Release','-m:1','-p:UseSharedCompilation=false','-p:NuGetAudit=false','-v','minimal'],check=True)
    sys.exit(subprocess.run([dotnet,str(p/'bin/Release/net10.0/Test.dll')]).returncode)
