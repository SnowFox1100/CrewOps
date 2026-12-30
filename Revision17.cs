using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Service;
using Mayday.Airport;
using System.Runtime.CompilerServices;

public static partial class CrewOps {
 static bool AtControls(PlayerNet player){
  if(!player||player.IsDead)return false;
  var eye=player.EyePosition;
  return DeckRules.CanReachDeck(player.CurrentSeat is PilotSeat,PlaneLayout.IsInside(eye),eye.z,eye.y);
 }
 static bool InBank(PlayerNet player){
  return player && !player.IsDead && Banked() &&
    DeckRules.LevelView(player.IsSeated || player.CurrentSeat!=null,PlaneLayout.IsInside(player.EyePosition),PlaneTelemetry.Roll);
 }
 // Rotate in scene coordinates, leaving player heading, pitch input and network movement intact.
 static Quaternion LevelFrame(){
  return Quaternion.FromToRotation(Vector3.up,-EarthDown());
 }
 public static void LevelCamera(Transform cameraRig){
  if(cameraRig && InBank(PlayerNet.Local))cameraRig.rotation=LevelFrame()*cameraRig.rotation;
 }
 sealed class DrawPose { public Quaternion original,applied;public bool active; }
 static readonly ConditionalWeakTable<Transform,DrawPose> drawPoses=new ConditionalWeakTable<Transform,DrawPose>();
 public static void RestoreAvatar(Transform root){
  DrawPose pose;
  if(!root || !drawPoses.TryGetValue(root,out pose)||!pose.active)return;
  if(root.localRotation==pose.applied)root.localRotation=pose.original;
  pose.active=false;
 }
 public static void LevelAvatar(Transform root,PlayerNet player){
  if(!root||!InBank(player)||root==player.transform)return;
  DrawPose pose;
  if(!drawPoses.TryGetValue(root,out pose)){pose=new DrawPose();drawPoses.Add(root,pose);}
  pose.original=root.localRotation;
  root.rotation=Quaternion.FromToRotation(root.up,-EarthDown())*root.rotation;
  pose.applied=root.localRotation;pose.active=true;
 }
 public static void SingleBook(ServiceDirector director){
  if(director.kit==null)return;
  var keep=director.kit.Find(e=>e!=null && e.itemId=="flight_manual" && e.socket && e.socket.name=="ManualSocket_L");
  if(keep==null)keep=director.kit.Find(e=>e!=null && e.itemId=="flight_manual");
  if(keep!=null)director.kit.RemoveAll(e=>e!=null && e.itemId=="flight_manual" && e!=keep);
 }
 static PlayerNet technician;
 static bool HasHose(PlayerNet user){
  var truck=FuelTruck.Instance;
  return user && !user.IsDead && truck && DeckRules.HoseHeld(truck.Hose==HoseState.Held,truck.Holder,user.netId);
 }
 static bool NearPorts(PlayerNet user){
  if(!ports||!user||user.IsSeated||user.IsDead)return false;
  Vector3 eye=user.EyePosition;
  return Vector3.Distance(eye,ports.position)<3.4f && ports.InverseTransformPoint(eye).z<-.14f;
 }
 static bool CanService(PlayerNet user){
  return serviceOpen && Parked() && NearPorts(user) && HasHose(user);
 }
 static void ServiceWatch(){
  if(svc.work==0){technician=null;return;}
  if(!CanService(technician)){
   svc.work=0;technician=null;refreshState=0;
  }
 }
 static void GroundPanel(){
  ports=Node(aircraft.transform,"Ground service",Vector3.zero);
  // Match the flat underside of Wing_R at the fuselage seam. The skin
  // drops 36.8 mm per metre along Z between the two panel ends.
  ports.position=new Vector3(1.635f,1.2939f,3f);
  ports.rotation=Quaternion.LookRotation(new Vector3(0,1,.0368f),Vector3.right);
  ports.localScale=Vector3.one*.76f;
  BuildServiceHatch();
 }
 static Transform speedRoot;
 static Transform[] brakeLeaves=new Transform[2];
 static void FitBrake(int i){
  var flap=original[i];if(!flap)return;
  int side=i==0?-1:1;
  var hinge=Node(speedRoot,"Щиток "+flap.name,new Vector3(side*9.05f,2.426f,1.57f));
  var shape=Node(hinge,"Профиль",Vector3.zero);
  shape.localScale=new Vector3(.80f,.23f,.54f);
  var copy=StockMesh(flap,shape);
  copy.localPosition=Vector3.zero;
  copy.localRotation=Quaternion.Euler(0,0,-side*5.02f);
  flapPaint[i]=flap.GetComponent<Renderer>();
  brakePaint[i]=copy.GetComponent<Renderer>();
  brakeLeaves[i]=hinge;
  nextPaint=0;
 }
 static Renderer[] flapPaint=new Renderer[2],brakePaint=new Renderer[2];
 static MaterialPropertyBlock paintBlock;
 static float nextPaint;
 static void SyncPaint(int i){
  var src=flapPaint[i];var dst=brakePaint[i];
  if(!src||!dst||!src.sharedMaterial)return;
  var material=src.sharedMaterial;
  if(dst.sharedMaterial!=material)dst.sharedMaterial=material;
  var liveMesh=src.GetComponent<MeshFilter>().sharedMesh;
  var filter=dst.GetComponent<MeshFilter>();
  if(filter.sharedMesh!=liveMesh)filter.sharedMesh=liveMesh;
  if(paintBlock==null)paintBlock=new MaterialPropertyBlock();
  // Per-material overrides take precedence in Unity. Read afresh so shading never compounds.
  src.GetPropertyBlock(paintBlock,0);
  if(paintBlock.isEmpty)src.GetPropertyBlock(paintBlock);
  int key=Shader.PropertyToID("_BaseColor");
  if(material.HasProperty(key)){
   var c=paintBlock.HasColor(key)?paintBlock.GetColor(key):material.GetColor(key);
   paintBlock.SetColor(key,new Color(c.r*.95f,c.g*.95f,c.b*.95f,c.a));
  }
  dst.SetPropertyBlock(paintBlock,0);
 }
 static void Spoilers(){
  if(!speedRoot||speedRoot.parent!=aircraft.transform){
   speedRoot=Node(aircraft.transform,"Щитки крыла",Vector3.zero);
   speedRoot.position=Vector3.zero;speedRoot.rotation=Quaternion.identity;
   brakeLeaves=new Transform[2];
  }
  for(int i=0;i<2;i++){
   if(!brakeLeaves[i])FitBrake(i);
   if(brakeLeaves[i])brakeLeaves[i].localRotation=Quaternion.Euler(0,0,i==0?-5.17f:5.17f)*Quaternion.Euler(-6.1f+56*svc.brake,0,0);
  }
  if(Time.unscaledTime>=nextPaint){
   nextPaint=Time.unscaledTime+.15f;
   SyncPaint(0);SyncPaint(1);SyncHatchPaint();
  }
 }
}

