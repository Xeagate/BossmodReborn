"""Compile exact existing GoldChaser production component with a mock native event host.
Known game ring/action rows and quantization are read from the formal source.
"""
import os,pathlib,subprocess,tempfile,sys
root=pathlib.Path(__file__).resolve().parents[2]
source=pathlib.Path(sys.argv[1]).resolve() if len(sys.argv)>1 else root/'BossMod/Modules/Shadowbringers/Dungeon/D05MtGulg/D055ForgivenObscenity.cs'
s=source.read_text(encoding='utf-8-sig')
enums=s[s.index('public enum OID'):s.index('sealed class Orbs')]
fragment=s[s.index('sealed class GoldChaser'):s.index('sealed class SacramentSforzando')]
q=(root/'BossMod/Util/WPosDir.cs').read_text(encoding='utf-8-sig')
a=q.index('    public readonly WPos Quantized()')
b=q.index('    public static WPos RotateAroundOrigin',a)
with tempfile.TemporaryDirectory(prefix='gulg-goldchaser-') as tmp:
 p=pathlib.Path(tmp)
 (p/'GoldChaser.cs').write_text('using System.Runtime.InteropServices;\n'+enums+fragment,encoding='utf-8')
 (p/'Program.cs').write_text(pathlib.Path(__file__).with_name('Harness.cs.txt').read_text().replace('/*ACTUAL_QUANTIZATION*/',q[a:b]))
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>preview</LangVersion><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
 sys.exit(subprocess.run([os.environ.get('DOTNET','dotnet'),'run','--project',str(p/'Test.csproj'),'-p:NuGetAudit=false']).returncode)
