using UnityEngine;
using Mayday;
using Mayday.World;
using Mayday.Flight;
using T=Mayday.PlaneTelemetry;
public static partial class CrewOps{
 static Transform noseLeg;
 static Vector3 pivot12;
 static Renderer[][] legs=new Renderer[3][];
 static void StowNose(){
  foreach(var leg in legs)if(leg!=null)foreach(var r in leg)if(r)r.forceRenderingOff=T.GearPosition<.025f;
  if(noseLeg)noseLeg.localPosition=pivot12+Vector3.up*(.44f*Smooth(1-T.GearPosition));
 }
 // Compose with the original retract hinge, never with last frame's steering.
 public static void SteerNose(Mayday.Flight.ExteriorAnimator.Hinge hinge,float retract){
  if(!hinge.t)return;
  var plane=PlaneFlight.Instance;
  float angle=plane && plane.HasRender ? 55f*plane.Render.Steer : 0;
  hinge.t.localRotation=Quaternion.AngleAxis(retract*hinge.sign,hinge.axis)*hinge.rest*
   Quaternion.AngleAxis(angle,Vector3.up);
 }
 static void ExtendGear(Transform leg,bool nose){
  if(nose){noseLeg=leg;pivot12=leg.localPosition;}
  var filter=leg.GetComponent<MeshFilter>();
  if(!filter||!filter.sharedMesh||!filter.sharedMesh.isReadable)return;
  var m=UnityEngine.Object.Instantiate(filter.sharedMesh);
  float old=nose?.38f:.50f,r=nose?.50f:.61f,scale=r/old;
  float axle=nose?-.97f:-1.10f,drop=DeckRules.Lift-(r-old);
  var v=m.vertices;
  for(int i=0;i<v.Length;i++){
   var p=v[i];
   float w=Smooth((-p.y-.06f)/.51f);
   p.y+=w*((p.y-axle)*(scale-1)-drop);
   p.x*=1+w*(scale-1);p.z*=1+w*(scale-1);
   if(nose && v.Length==944){
    // Combined Gear_Nose mesh: fork tips and axle follow the smaller tyre's hub.
    if((i>=192 && i<240 && v[i].y<-.9f) || (i>=240 && i<276))
     p.y-=r-DeckRules.NoseRadius;
    // The moulded lamp crosses the strut's stretch gradient. Scale it about its own centre.
    if(i>=308 && i<348){
     float blend=Smooth((.34f-.06f)/.51f);
     float centre=-.34f+blend*((-.34f-axle)*(scale-1)-drop);
     p=Vector3.up*centre+(v[i]+Vector3.up*.34f)*(1+blend*(scale-1));
    }
   }
   if(nose && v.Length==944 && i>=348){
    float ratio=DeckRules.NoseRadius/r;
    float hubY=axle-drop;
    p.x*=ratio;p.z*=ratio;
    p.y=DeckRules.WheelY(p.y,hubY,r);
   }
   v[i]=p;
  }
  m.vertices=v;m.RecalculateBounds();filter.sharedMesh=m;
  var wheel=leg.Find(nose?"Brk_wheelN":leg.name.EndsWith("_L")?"Brk_wheelL":"Brk_wheelR");
  if(wheel){
   bool small=nose && v.Length==944;
   wheel.localPosition-=Vector3.up*(drop+(small?r-DeckRules.NoseRadius:0));
   wheel.localScale*=small?DeckRules.NoseRadius/old:scale;
  }
 }
 static readonly System.Random birdRng=new System.Random();
 public static Vector3 BirdHub(Vector3 original){
  original.z-=1.42f;
  return original;
 }
 static float strikeUntil;
 public static bool StrikeWindow(bool flying){
  return flying||(Time.time<strikeUntil&&T.OnGround&&T.GroundSpeed>=22&&aircraft==birdPlane);
 }
 static int pendingSeed;
 static bool crossing,rolled;
 static float stopped,ambientAt;
 static PlaneFlight birdPlane;
 static void AirfieldBirds(){
  if(!Mirror.NetworkServer.active||!aircraft||!BirdFlocks.Instance||!WorldRoot.Instance||!WorldManager.Instance)return;
  if(birdPlane!=aircraft){birdPlane=aircraft;rolled=false;strikeUntil=0;stopped=0;ambientAt=Time.time+6;}
  if(T.Crashed||!T.OnGround||Time.timeScale<=0)return;
  if(T.GroundSpeed<8){
   stopped+=Time.deltaTime;
   if(stopped>6)rolled=false;
   if(Time.time>=ambientAt){
    ambientAt=Time.time+55+birdRng.Next(55);
    FlyBy(false);
   }
  }else if(!rolled&&T.GroundSpeed>=24&&T.ThrottleCmd!=null&&System.Array.Exists(T.ThrottleCmd,v=>v>.62f)){
   rolled=true;stopped=0;
   if(birdRng.Next(100)<9)FlyBy(true);
  }
 }
 static void FlyBy(bool runway){
  crossing=runway;pendingSeed=birdRng.Next(1,int.MaxValue);
  try{BirdFlocks.Instance.ServerSpawn(BirdSpecies.Gull,180,pendingSeed,false,false,runway?4:7);}
  finally{pendingSeed=0;}
 }
 public static FlockSpawn PlaceFlock(FlockSpawn s){
  if(pendingSeed==0||s.seed!=pendingSeed)return s;
  if(crossing)strikeUntil=Time.time+6;
  var root=WorldRoot.Instance;
  var f=root.PlaneRot*Vector3.forward;f.y=0;f=f.normalized;
  var right=Vector3.Cross(Vector3.up,f)*(birdRng.Next(2)==0?1:-1);
  float distance=crossing?110:95;
  float sideways=crossing?12*distance/(T.GroundSpeed+5)+birdRng.Next(-21,22):68;
  var start=root.PlanePos+distance*f+right*sideways;
  WorldManager.Instance.WorldToAbs(start,out s.absX,out s.absZ);
  s.y=start.y+(crossing?birdRng.Next(25,92)*.1f:birdRng.Next(13,23));
  s.velocity=right*(crossing?-12:-8);
  s.lifetime=crossing?13:19;
  return s;
 }
}
