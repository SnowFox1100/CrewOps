using UnityEngine;
using Mayday;
using Mayday.Flight;

public static partial class CrewOps {
 // Reuse the game's meshes and materials without registering extra Mirror switches.
 sealed class StockToggle {
  internal Transform root,bat;
  internal Renderer lens;
  internal Quaternion rest;
  int shown=-1;
  internal void Show(bool on){
   if(!root || shown==(on?1:0))return;
   shown=on?1:0;
   bat.localRotation=rest*Quaternion.AngleAxis(on?CockpitSwitches.OnAngle:0,Vector3.right);
   if(lens)Paint(lens,on?new Color(.12f,1,.38f):new Color(1,.15f,.08f));
  }
 }
 static StockToggle[] lamps16=new StockToggle[5];
 static StockToggle lock16,auto16;
 static Transform call16;
 static void Paint(Renderer r,Color color){
  var block=new MaterialPropertyBlock();
  for(int n=1;n<=6;n++)block.SetColor("_Tint"+n,color);
  block.SetColor("_BaseColor",color);block.SetColor("_Color",color);
  block.SetColor("_EmissionColor",color);r.SetPropertyBlock(block);
 }
 static Transform StockMesh(Transform src,Transform parent,bool black=false){
  var t=Node(parent,src.name,src.localPosition);
  t.localRotation=src.localRotation;t.localScale=src.localScale;
  t.gameObject.layer=src.gameObject.layer;
  t.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
  var r=t.gameObject.AddComponent<MeshRenderer>();
  r.sharedMaterials=src.GetComponent<MeshRenderer>().sharedMaterials;
  if(black){
   if(surface){
    var slots=r.sharedMaterials;
    for(int i=0;i<slots.Length;i++)slots[i]=surface;
    r.sharedMaterials=slots;
   }
   Paint(r,Color.black);
  }
  return t;
 }
 static StockToggle Toggle16(CockpitSwitches source,Transform parent,string name,Vector3 pos,float scale){
  var sw=new StockToggle();
  sw.root=StockMesh(source.transform,parent);sw.root.name=name;
  sw.root.localPosition=pos;sw.root.localRotation=Quaternion.Euler(0,180,0);
  sw.root.localScale=Vector3.one*scale;
  sw.bat=StockMesh(source.bat,sw.root);sw.rest=source.batRest;
  var lamp=source.transform.Find("Lamp_Ready1");
  if(lamp)sw.lens=StockMesh(lamp,sw.root).GetComponent<Renderer>();
  return sw;
 }
 static void StockPanel(Transform front){
  CockpitSwitches source=null;
  foreach(var sw in Object.FindObjectsByType<CockpitSwitches>(FindObjectsSortMode.None))
   if(sw.name=="Toggle_Ready1"){source=sw;break;}
  if(source && source.name=="Toggle_Ready1" && source.bat){
   for(int i=0;i<5;i++){
    float x=(i-2)*.067f;
    lamps16[i]=Toggle16(source,upper,lampNames[i],new Vector3(x,-.131f,-.015f),.42f);
    LabelAt(upper,lampNames[i],x,-.078f,.065f,.014f);
   }
   lock16=Toggle16(source,upper,"Замок",new Vector3(0,-.021f,-.015f),.42f);
   auto16=Toggle16(source,front,"АП",new Vector3(.128f,-.032f,-.054f),.81f);
  }else Debug.LogWarning("[CrewOps] Toggle_Ready1 missing");
  foreach(var ctrl in Object.FindObjectsByType<CockpitControl>(FindObjectsSortMode.None)){
   if(ctrl.name!="R_Button")continue;
   call16=StockMesh(ctrl.transform,upper,true);call16.name="Салон";
   call16.localRotation=Quaternion.Euler(0,180,0);call16.localScale=Vector3.one*.32f;
   call16.localPosition=new Vector3(-.104f,-.012f,-.021f);
   var cap=ctrl.transform.Find("Cap");
   if(cap)StockMesh(cap,call16,true);
   break;
  }
 }
 static void RemoveRightHolder(Transform holder){
  foreach(var socket in holder.GetComponentsInChildren<ItemSocket>(true)){
   if(Mirror.NetworkServer.active && socket.Current is FlightManualItem)socket.ServerConsume();
   socket.allowPlace=false;socket.allowTake=false;socket.enabled=false;
  }
  foreach(var col in holder.GetComponentsInChildren<Collider>(true))col.enabled=false;
  foreach(var r in holder.GetComponentsInChildren<Renderer>(true)){
   r.enabled=false;r.forceRenderingOff=true;
  }
  var mesh=holder.GetComponent<MeshFilter>();
  if(mesh)mesh.sharedMesh=null;
  holder.gameObject.SetActive(false);
 }
 static void MoveManuals(){
  foreach(var pocket in Object.FindObjectsByType<ManualPocket>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   var socket=pocket.socket;if(!socket)continue;
   var holder=socket.transform.parent.parent;
   if(holder.name!="ManualPocket_L" && holder.name!="ManualPocket_R")continue;
   // Keep the left socket and its original inventory and return handlers.
   if(holder.name=="ManualPocket_R"){
    RemoveRightHolder(holder);
    continue;
   }
   holder.position=new Vector3(0,2.325f,15.198f);
   holder.rotation=Quaternion.Euler(0,180,0);
   holder.localScale=Vector3.one*.71f;
   socket.range=3.2f;socket.allowTake=true;socket.allowPlace=true;
   foreach(var c in socket.GetComponents<Collider>())c.enabled=true;
   foreach(var r in holder.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=false;
   if(pocket.dockedLook)pocket.dockedLook.SetActive(!socket.IsEmpty);
  }
 }
 static void CordPart(Transform parent,Vector3 from,Vector3 to,float radius,Color shade){
  var line=Box(parent,(from+to)*.5f,new Vector3(radius,(to-from).magnitude*.5f,radius),shade,PrimitiveType.Cylinder);
  line.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
 }
 static void MountHorn(){
  CockpitHorn shared=null;
  foreach(var h in Object.FindObjectsByType<CockpitHorn>(FindObjectsSortMode.None)){
   if(h.name!="HornButton_L"&&h.name!="HornButton_R")continue;
   foreach(var r in h.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   foreach(var c in h.GetComponentsInChildren<Collider>(true))c.enabled=false;
   if(h.name=="HornButton_L")shared=h;
  }
  if(!shared)return;
  var t=shared.transform;
  t.SetParent(housing,false);t.position=new Vector3(0,4.065f,15.78f);
  t.rotation=Quaternion.identity;t.localScale=Vector3.one;
  var hit=shared.GetComponent<BoxCollider>();hit.center=Vector3.zero;
  hit.size=new Vector3(.31f,.245f,.12f);hit.enabled=true;
  shared.range=3.3f;shared.pressDir=Vector3.down;shared.pressDepth=.035f;
  Vector3 a=new Vector3(0,.105f,0),b=new Vector3(-.125f,-.08f,0),c2=new Vector3(.125f,-.08f,0);
  var brass=new Color(.94f,.59f,.16f);
  CordPart(t,a,new Vector3(0,.92f,0),.018f,new Color(.63f,.44f,.24f));
  CordPart(t,a,b,.027f,brass);CordPart(t,a,c2,.027f,brass);
  CordPart(t,b,c2,.042f,new Color(.79f,.13f,.06f));
 }
}

