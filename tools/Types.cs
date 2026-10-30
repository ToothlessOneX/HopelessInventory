// Types: list game types whose name matches (saved tool). usage: mono Types.exe <dll> <substring>
using System; using System.Linq; using Mono.Cecil;
class T { static void Main(string[] a) { var m = ModuleDefinition.ReadModule(a[0]);
 foreach (var t in m.GetTypes().Where(t => t.FullName.Contains(a[1]))) Console.WriteLine(t.FullName + " : " + (t.BaseType != null ? t.BaseType.FullName : "")); } }
