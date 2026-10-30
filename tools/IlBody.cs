// IlBody: full IL of a game method (saved tool). usage: mono IlBody.exe <dll> <Type.FullName> <methodName>
using System; using System.Linq; using Mono.Cecil;
class IlBody { static void Main(string[] a) {
  var m = ModuleDefinition.ReadModule(a[0]);
  foreach (var t in m.GetTypes().Where(t => t.FullName == a[1])) foreach (var md in t.Methods.Where(x => x.Name == a[2] && x.HasBody)) {
    Console.WriteLine("== " + md.FullName); foreach (var i in md.Body.Instructions) Console.WriteLine("  " + i); } } }
