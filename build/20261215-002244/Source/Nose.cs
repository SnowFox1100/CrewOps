using UnityEngine;
using Mayday.Flight;
public static partial class CrewOps {
 static bool noseDone;
 static PlaneFlight nosePlane;
 static float nextNose;
 static float Smooth(float x){x=System.Math.Min(1,System.Math.Max(0,x));return x*x*(3-2*x);}
 // The side window is generated at run time. Preserve its height and thickness.
 public static void Morph(float x,ref float y,ref float z){
  if(z<=13.15f||z>=16.16f||y<=2.65f||y>=5.16f)return;
  float side=Smooth((System.Math.Abs(x)-2.08f)/.48f);
  float band=Smooth((y-2.65f)/.59f)*(1-Smooth((y-4.77f)/.39f));
  float aft=Smooth((z-13.15f)/.94f)*(1-Smooth((z-14.14f)/2.02f));
  z+=.36f*side*band*aft;
 }
 static Vector3 Shape(Vector3 a){
  Morph(a.x,ref a.y,ref a.z);
  // Keep the factory cross section on every hull segment.
  return a;
 }
 public static MeshFilter PrepareGlass(MeshFilter f){
  try{if(f)FitMesh(f);}catch(System.Exception e){Debug.LogWarning(e);}
  return f;
 }
 static void UpdateNose(){
  var p=PlaneFlight.Instance;
  if(!p)return;
  if(p!=nosePlane){nosePlane=p;noseDone=false;nextNose=0;}
  if(noseDone||!panel||Time.time<nextNose)return;
  nextNose=Time.time+3;
  var filters=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  int changed=0;
  foreach(var f in filters)if(FitMesh(f))changed++;
  noseDone=changed>0;
 }
 static bool FitMesh(MeshFilter f){
   var src=f.sharedMesh;
   if(!src||!src.isReadable)return false;
   string n=src.name.Split(' ')[0];
   bool nose=n=="Hull_Nose";
   if(src.name.EndsWith(" [Crew13]"))return nose;
   bool skin=nose||n.StartsWith("Hull_Fwd")||n.StartsWith("Hull_Mid")||n.StartsWith("Hull_Aft")||n=="Hull_Tail";
   if(!skin&&n!="PlaneInterior"&&n!="Glass_Windows"&&!n.StartsWith("Block_Side"))return false;
   if(src.bounds.max.z>20.2f)return false;
   var v=src.vertices;var normals=src.normals;
   float peak=0;bool modified=false;
   for(int i=0;i<v.Length;i++){
    var a=v[i];var target=Shape(a);
    if((a-target).sqrMagnitude<1e-12f)continue;
    if(normals.Length==v.Length){
     var b=normals[i];
     var dx=(Shape(a+Vector3.right*.001f)-Shape(a-Vector3.right*.001f))*500;
     var dy=(Shape(a+Vector3.up*.001f)-Shape(a-Vector3.up*.001f))*500;
     var dz=(Shape(a+Vector3.forward*.001f)-Shape(a-Vector3.forward*.001f))*500;
     normals[i]=(Vector3.Cross(dy,dz)*b.x+Vector3.Cross(dz,dx)*b.y+Vector3.Cross(dx,dy)*b.z).normalized;
    }
    modified=true;v[i]=target;peak=Mathf.Max(peak,target.z);
   }   if(!modified)return nose;
   var copy=UnityEngine.Object.Instantiate(src);
   copy.name=src.name+" [Crew13]";
   copy.vertices=v;if(normals.Length==v.Length)copy.normals=normals;
   copy.RecalculateBounds();f.sharedMesh=copy;

   Debug.Log("[CrewOps] nose "+src.name+" peak "+peak);

   return nose;
 }
}
