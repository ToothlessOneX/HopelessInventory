// IlCalls: print the calls and field accesses inside game methods (measure, don't guess). Saved tool.
// usage: mono IlCalls.exe <dll> <Type.FullName> <methodName>
using System; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil;
class IlCalls { static void Main(string[] a) {
  var m = ModuleDefinition.ReadModule(a[0]);
  foreach (var t in m.GetTypes().Where(t => t.FullName == a[1]))
    foreach (var md in t.Methods.Where(x => x.Name == a[2] && x.HasBody)) {
      Console.WriteLine("== " + md.FullName);
      foreach (var i in md.Body.Instructions)
        if (i.Operand is MethodReference || i.Operand is FieldReference || i.OpCode.Code == Code.Ldstr) Console.WriteLine("  " + i.OpCode + " " + i.Operand);
    } } }
