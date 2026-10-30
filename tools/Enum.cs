using System; using System.Linq; using Mono.Cecil;
class E { static void Main(string[] a) { foreach (var f in a.Skip(1)) { } var m = ModuleDefinition.ReadModule(a[0]);
 foreach (var t in m.GetTypes().Where(t => t.FullName == a[1])) foreach (var f in t.Fields.Where(f=>f.HasConstant)) Console.WriteLine(f.Name + "=" + f.Constant); } }
