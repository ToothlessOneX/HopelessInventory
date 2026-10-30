// Strings: find string literals in game code and the methods that use them (saved tool). usage: mono Strings.exe <dll> <substring>
using System; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil;
class S { static void Main(string[] a) { var m = ModuleDefinition.ReadModule(a[0]);
 foreach (var t in m.GetTypes()) foreach (var md in t.Methods.Where(x => x.HasBody)) foreach (var i in md.Body.Instructions)
   if (i.OpCode.Code == Code.Ldstr && ((string)i.Operand).IndexOf(a[1], StringComparison.OrdinalIgnoreCase) >= 0) Console.WriteLine(t.FullName + "::" + md.Name + "  \"" + i.Operand + "\""); } }
