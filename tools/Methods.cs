// Methods: list methods of a game type (saved tool). usage: mono Methods.exe <dll> <Type.FullName>
using System; using System.Linq; using Mono.Cecil;
class M { static void Main(string[] a) { var m = ModuleDefinition.ReadModule(a[0]);
 foreach (var t in m.GetTypes().Where(t => t.FullName == a[1])) foreach (var md in t.Methods) Console.WriteLine(md.Name); } }
