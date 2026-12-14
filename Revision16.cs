using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Airport;
using Mayday.Players;
using Mirror;

public static partial class CrewOps {
 static byte daySerial,seenDay;
 static void ResetLocalDeck(){
  technician=null;trim=0;fine=false;realism=1;armed=hadAir=false;
  lights=DeckRules.DefaultLights;locked=false;started=0;
  svc.work=svc.mode=svc.spoiler=0;
  svc.brake=svc.flap=0;
 }
 // Called by both DayGo and DayReplayRetry after the checkpoint has been restored.
 public static void StartDay(){
  if(!NetworkServer.active)return;
  unchecked{daySerial++;}
  ResetLocalDeck();
  foreach(var sw in Object.FindObjectsByType<CockpitSwitches>(FindObjectsSortMode.None))
   sw.Networkon=sw.startOn;
  var ignition=Mayday.Systems.IgnitionSystem.Instance;
  if(ignition)ignition.Networkpos=0;
  var p=PlaneFlight.Instance;
  if(p){
   p.NetworkreverseGear=false;
   p.NetworkseatbeltSign=false;
   p.NetworkflapSetting=0;
   p.NetworkparkingBrake=true;
   p.NetworkgearDownCmd=true;
   p.NetworkapModes=0;
   oldGear=true;oldFlaps=0;
  }
  refreshState=0;
 }
 static bool Banked(){
  return !PlaneTelemetry.Crashed && DeckRules.Banked(PlaneTelemetry.Roll) && WorldRoot.Instance;
 }
 // Unity keeps the cabin upright. Item and ragdoll code already adds CabinAccel to gravity.
 static Vector3 EarthDown(){
  return Quaternion.Inverse(WorldRoot.Instance.PlaneRot)*Vector3.down;
 }
 public static Vector3 CabinGravity(Vector3 normal){
  return Banked()?9.81f*(EarthDown()-Vector3.down):normal;
 }
 public static Vector3 CrewGravity(Vector3 normal,Vector3 position,PlayerMotor motor){
  if(!Banked()||!PlaneLayout.IsInside(position+Vector3.up*.7f))return normal;
  var g=EarthDown()*9.81f;
  g.y+=motor.gravity;
  return g;
 }
 // Walking passengers use path integration instead of a Rigidbody.
 public static Vector3 BankWalk(Vector3 next,float dt){
  if(!Banked()||!PlaneLayout.IsInside(next+Vector3.up*.6f))return next;
  var drift=EarthDown()*(Mathf.Min(.1f,dt)*1.95f);
  drift.y=0;
  var candidate=next+drift;
  if(Mathf.Abs(candidate.x)>PlaneLayout.CabinHalfWidth-.28f || !PlaneLayout.IsInside(candidate+Vector3.up*.6f))return next;
  return candidate;
 }
 public static float StairHeight(float progress){return DeckRules.StairsY(progress);}
 public static Vector3 LooseGravity(Vector3 normal,Vector3 position){
  return Banked() && PlaneLayout.IsInside(position+Vector3.up*.15f)?CabinGravity(normal):normal;
 }
 public static void BodyGravity(Rigidbody body){
  if(Banked() && body && !body.isKinematic && body.useGravity && PlaneLayout.IsInside(body.worldCenterOfMass))
   body.AddForce(CabinGravity(Vector3.zero),ForceMode.Acceleration);
 }
 static AirStairs fittedStairs;
 static Transform rampLeaf;
 static Vector3 rampScale;
 static void AdjustBoarding(){
  var stairs=AirStairs.Instance;
  if(stairs && stairs!=fittedStairs){
   var content=stairs.transform.Find("Tilt/Content");
   if(content&&stairs.bridgePlate&&stairs.bridge){
    // Scale run and rise together so the rotated stair collider is not sheared.
    float k=DeckRules.StairScale;
    content.localScale=new Vector3(k,k,1);
    var grip=stairs.handleLocal;
    stairs.handleLocal=new Vector3(grip.x*k,grip.y*k,grip.z);
    var incline=content.Find("Colliders/Ramp");
    var ramp=incline?incline.GetComponent<BoxCollider>():null;
    if(ramp){
     // The top face meets both the apron and the platform exactly.
     var foot=new Vector3(-3.29f,0,0);
     var top=new Vector3(-1.1f,DeckRules.Floor,0);
     var along=top-foot;
     var normal=new Vector3(-along.y,along.x,0).normalized;
     incline.localRotation=Quaternion.FromToRotation(Vector3.right,along.normalized);
     incline.localPosition=(foot+top)*.5f-normal*.12f;
     ramp.center=Vector3.zero;
     ramp.size=new Vector3(along.magnitude,.24f,1f);
    }
    // Keep the bridge span independent of the longer staircase.
    var plate=stairs.bridgePlate;
    var size=plate.localScale;size.x=1.16f/k;plate.localScale=size;
    var bridge=stairs.bridge as BoxCollider;
    if(bridge&&!bridge.transform.IsChildOf(plate)){
     var ext=bridge.size;ext.x=1.19f/k;bridge.size=ext;
     var center=bridge.center;center.x=ext.x*.5f-bridge.transform.localPosition.x;bridge.center=center;
    }
    fittedStairs=stairs;
   }
  }
  if(!cabin)return;
  if(!rampLeaf){
   foreach(var t in cabin.transform.root.GetComponentsInChildren<Transform>(true))
    if(t.name=="Door_Ramp"){rampLeaf=t;rampScale=t.localScale;break;}
  }
  if(!rampLeaf)return;
  // Extend along the deck from its hinge. Preserve width and the closed skin.
  float amount=Smooth((cabin.RampFraction-.55f)/.45f);
  float extension=DeckRules.Extension(amount);
  var scale=new Vector3(rampScale.x,rampScale.y*extension,rampScale.z*extension);
  if(rampLeaf.localScale!=scale)rampLeaf.localScale=scale;
 }
}



