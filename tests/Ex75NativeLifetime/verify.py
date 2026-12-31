"""Compile actual EX75 component and module source against a bounded native-event mock.
--baseline extracts exact formal .3907 Git source for old-failure comparison.
No actual game or external replay logs required.
"""
import os,pathlib,subprocess,tempfile,sys
root=pathlib.Path(__file__).resolve().parents[2]
base=pathlib.PurePosixPath('BossMod/Modules/Dawntrail/Extreme/Ex8Enuo')
baseline='--baseline' in sys.argv
def read(name):
    path=str(base/name)
    if baseline:
        return subprocess.check_output(['git','show',f'af011359be53b70e4a74fe06a70fbe86e03685df:{path}'],cwd=root).decode('utf-8-sig').replace('\r\n','\n')
    return (root/path).read_text(encoding='utf-8-sig')
s=read('GazeOfTheVoid.cs');gaze=s[s.index('sealed class GazeOfTheVoidSoaks'):s.index('sealed class Gauntlet')]
s=read('Ex8Enuo.cs');vac=s[s.index('sealed class VacuumAOE'):s.index('sealed class VacuumArc1')];mod=s[s.index('public sealed class Ex8Enuo'):];enums=read('Ex8EnuoEnums.cs')
# Confirm the production event ordering the mock follows. Actual loss callback
# receives previous status by ref BEFORE OpStatus overwrites the array.
actors=(root/'BossMod/World/ActorState.cs').read_text(encoding='utf-8-sig')
op=actors[actors.index('public sealed class OpStatus('):]
assert op.index('StatusLose.Fire(actor, Index)') < op.index('actor.Statuses[Index] = v;') < op.index('StatusGain.Fire(actor, Index)')
host=(root/'BossMod/Encounters/BossModule.cs').read_text(encoding='utf-8-sig')
assert 'Components[i].OnStatusLose(actor, ref actor.Statuses[index])' in host
assert 'Components[i].OnEventCast(actor, cast)' in host
assert 'cast.IsSpell()' in host[host.index('private void OnActorCastEvent'):host.index('private void OnActorEState')]
assert 'RelevantEnemies.GetValueOrDefault(actor.OID)?.Remove(actor)' in host[host.index('private void OnActorDestroyed'):host.index('private void OnActorCastStarted')]
states=read('Ex8EnuoStates.cs')
assert states.count('.ActivateOnEnter<VacuumAOE>()')==2
if not baseline:
    assert states.index('.OnEnter(_module.ResetVacuumTracking)')<states.index('.ActivateOnEnter<VacuumAOE>()')
with tempfile.TemporaryDirectory(prefix='ex75-lifetime-') as tmp:
    p=pathlib.Path(tmp)
    namespace='namespace BossMod.Dawntrail.Extreme.Ex8Enuo;\n'
    (p/'Actual.cs').write_text('using System.Runtime.InteropServices;\n'+namespace+enums.split(';',1)[1]+gaze+vac+mod,encoding='utf-8')
    (p/'Program.cs').write_text(pathlib.Path(__file__).with_name('Harness.cs.txt').read_text(),encoding='utf-8')
    (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>preview</LangVersion><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>')
    dotnet=os.environ.get('DOTNET','dotnet')
    subprocess.run([dotnet,'build',str(p/'Test.csproj'),'-c','Release','-m:1','-p:UseSharedCompilation=false','-p:NuGetAudit=false','-v','minimal'],check=True)
    sys.exit(subprocess.run([dotnet,str(p/'bin/Release/net10.0/Test.dll')]).returncode)
