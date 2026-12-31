using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
if (args.Length != 2) throw new ArgumentException("usage: CompiledAudit DLL expected-version");
using var pe = new PEReader(File.OpenRead(args[0]));
var md = pe.GetMetadataReader();
if (md.GetAssemblyDefinition().Version.ToString() != args[1]) throw new Exception("assembly version mismatch");
string T(TypeDefinitionHandle h)=>md.GetString(md.GetTypeDefinition(h).Name);
string Name(EntityHandle h) => h.Kind switch {
 HandleKind.MethodDefinition => T(md.GetMethodDefinition((MethodDefinitionHandle)h).GetDeclaringType())+"."+md.GetString(md.GetMethodDefinition((MethodDefinitionHandle)h).Name),
 HandleKind.FieldDefinition => T(md.GetFieldDefinition((FieldDefinitionHandle)h).GetDeclaringType())+"."+md.GetString(md.GetFieldDefinition((FieldDefinitionHandle)h).Name),
 HandleKind.MemberReference => md.GetString(md.GetMemberReference((MemberReferenceHandle)h).Name),
 HandleKind.MethodSpecification => Name(md.GetMethodSpecification((MethodSpecificationHandle)h).Method),
 _ => h.Kind.ToString()
};
var ops = typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static).Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)!).ToDictionary(o=>unchecked((ushort)o.Value));
IEnumerable<string> Operands(MethodDefinitionHandle h)
{
 var body=pe.GetMethodBody(md.GetMethodDefinition(h).RelativeVirtualAddress).GetILBytes()!;
 for(int i=0;i<body.Length;)
 {
  ushort key=body[i++];if(key==0xfe)key=(ushort)(0xfe00|body[i++]);var op=ops[key];
  int n=op.OperandType switch {
   OperandType.InlineNone=>0, OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar=>1,
   OperandType.InlineVar=>2, OperandType.InlineI8 or OperandType.InlineR=>8,
   OperandType.InlineSwitch=>4+4*BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(i,4)), _=>4};
  if(op.OperandType is OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineTok)
   yield return Name(MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(i,4))));
  i+=n;
 }
}
var ns="BossMod.Dawntrail.Extreme.Ex8Enuo";
MethodDefinitionHandle[] Methods(string type,string method)=>md.TypeDefinitions.Select(h=>md.GetTypeDefinition(h)).Where(t=>md.GetString(t.Namespace)==ns&&md.GetString(t.Name)==type).SelectMany(t=>t.GetMethods()).Where(m=>md.GetString(md.GetMethodDefinition(m).Name)==method).ToArray();
int checks=0;
void Verify(string type,string method,params string[] operands)
{
 var methods=Methods(type,method); if(methods.Length==0)throw new Exception(type+"."+method+" absent");
 var actual=methods.SelectMany(Operands).ToArray();
 foreach(var expected in operands)
 {
  if(!actual.Any(x=>x.EndsWith(expected,StringComparison.Ordinal)))throw new Exception(type+"."+method+" missing "+expected+"; "+string.Join(",",actual));
  ++checks;
 }
 Console.WriteLine(type+"."+method+": IL operands verified "+string.Join(", ",operands));
}
Verify("GazeOfTheVoidSoaks","IsVulnerable","Statuses","get_CurrentTime","op_GreaterThan");
Verify("GazeOfTheVoidSoaks","CanSoak","IsVulnerable","IsAssigned");
if(Methods("GazeOfTheVoidSoaks","OnStatusGain").Length!=0)throw new Exception("old slot cache writer remains");
++checks;
Verify("VacuumAOE","OnEventCast","OID","InstanceID","Find","MarkVacuumDetonated");
Verify("VacuumAOE","FindVacuums","get_IsDeadOrDestroyed","Find","VacuumDetonated","Renderflags","get_LastFrameMovement");
Verify("VacuumAOE","OnActorDestroyed","ForgetVacuum");
Verify("Ex8Enuo","MarkVacuumDetonated","Add");
Verify("Ex8Enuo","VacuumDetonated","Contains");
Verify("Ex8Enuo","ForgetVacuum","Remove");
Verify("Ex8Enuo","ResetVacuumTracking","Clear");
Verify("Ex8Enuo","UpdateModule","RemoveWhere");
Verify("Ex8EnuoStates",".ctor","ResetVacuumTracking");
Console.WriteLine($"Compiled EX75 IL audit {checks} checks PASS, assembly {args[1]}");
