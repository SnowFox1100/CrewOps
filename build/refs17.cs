using System;
using Mono.Cecil;
using System.Linq;
using System.Text.RegularExpressions;
class Dump {
 static System.IO.StreamWriter w=new System.IO.StreamWriter("build/refs17.txt"); static void Log(object o){w.WriteLine(o);} static void Main(string[] a){
 var asm=ModuleDefinition.ReadModule("../MaydayAirways_Data/Managed/"+(a.Length>2?a[2]:"Assembly-CSharp")+".dll");
 foreach(var t in asm.GetTypes()){
 if(a[0]=="fields"){if(Regex.IsMatch(t.FullName,a[1])) Log(t+" "+string.Join(" ",t.Fields.Select(f=>f.Name)));continue;}
 foreach(var m in t.Methods.Where(x=>x.HasBody)){
 var name=t.FullName+"::"+m.Name;
 if(!Regex.IsMatch(name,a[0]))continue;
 var ins=m.Body.Instructions;
 if(a.Length==1){Log(name);foreach(var i in ins)Log(i);}
 else for(int j=0;j<ins.Count;j++)if(Regex.IsMatch(ins[j].ToString(),a[1]))Log(name+" "+string.Join(" | ",ins.Skip(Math.Max(j-2,0)).Take(4)));
 }}w.Close();}
}


