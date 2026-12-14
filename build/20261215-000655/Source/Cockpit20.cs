using UnityEngine;
using Mayday;
using Mayday.Systems;
using Mayday.Service;
using Mirror;

public static partial class CrewOps {
 public static void CheckGalley(DoorSystem doors){
  if(!NetworkServer.active || !doors.IsOpen(DoorId.Cockpit))return;
  doors.NetworkcockpitSwingIn=false;
  foreach(var fridge in Object.FindObjectsByType<FridgeStation>(FindObjectsInactive.Include,FindObjectsSortMode.None))
   for(int i=0;i<2;i++)if(fridge.DoorOpen(i))fridge.ServerToggleDoor(i);
 }
 public static bool BlockFridge(bool opening){
  return cabin && DeckRules.FridgeBlocked(opening,cabin.IsOpen(DoorId.Cockpit),cabin.CockpitDoorAngle);
 }

 static Transform[] engineKeys=new Transform[2];
 static int holdingKey=-1;
 static float keyTime;
 static bool keyStop;
 static float[] keyNext=new float[2];
 static float KeyX(int i){return i==0?.078f:.141f;}
 static Transform keySection;
 static void MountKeys(){
  if(keySection && keySection.parent==upper && engineKeys[0] && engineKeys[1])return;
  if(keySection)Object.Destroy(keySection.gameObject);
  keySection=Node(upper,"CrewOps_EngineKeys",Vector3.zero);
  Transform src=null;
  var switches=Object.FindObjectsByType<IgnitionKey>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  foreach(var stock in switches){
   var candidate=stock.key?stock.key:stock.transform.Find("Key");
   if(!candidate)continue;
   foreach(var f in candidate.GetComponentsInChildren<MeshFilter>(true)){
    if(f.sharedMesh && f.GetComponent<MeshRenderer>() && (f.transform==candidate||f.name=="Key")){
     src=f.transform;break;
    }
   }
   if(src)break;
  }
  LabelAt(keySection,"ЗАПУСК",.1095f,-.177f,.112f,.014f);
  for(int i=0;i<2;i++){
   float x=KeyX(i);
   var key=Node(keySection,"ДВИГ "+(i+1),new Vector3(x,-.215f,-.035f));
   // The collar attaches the movable key to the face of the overhead panel.
   var collar=Box(keySection,new Vector3(x,-.215f,-.013f),new Vector3(.033f,.009f,.033f),new Color(.14f,.16f,.19f),PrimitiveType.Cylinder);
   collar.localRotation=Quaternion.Euler(90,0,0);
   if(src){
    var blade=StockMesh(src,key);
    blade.localPosition=Vector3.zero;
    blade.localRotation=Quaternion.identity;
    blade.localScale=Vector3.one*.46f;
    blade.gameObject.layer=key.gameObject.layer;
   }else{
    Box(key,new Vector3(0,0,-.009f),new Vector3(.008f,.011f,.023f),Color.gray);
    Box(key,Vector3.zero,new Vector3(.014f,.037f,.012f),new Color(.82f,.79f,.69f));
   }
   key.localRotation=Quaternion.Euler(0,180,0);
   engineKeys[i]=key;
   LabelAt(keySection,"ДВИГ "+(i+1),x,-.249f,.058f,.012f);
  }
  foreach(var stock in switches){
   stock.transform.position=upper.TransformPoint(new Vector3(.1095f,-.215f,-.015f));
   foreach(var r in stock.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   foreach(var c in stock.GetComponentsInChildren<Collider>(true))c.enabled=false;
  }
  holdingKey=-1;
  Debug.Log("[CrewOps] two engine keys mounted, source="+(src?src.name:"fallback"));
 }
 static void UpdateKeys(Transform view,bool accessible){
  if(!keySection || !engineKeys[0] || !engineKeys[1])MountKeys();
  var hit=Aim(upper,view,-.035f);
  int target=-1;
  for(int i=0;i<2;i++){
   var key=engineKeys[i];
   var e=SysRefs.Engine(i);
   if(!key||!e)continue;
   float angle=e.State==EngineState.Starting?90:e.Running?45:0;
   key.localRotation=Quaternion.RotateTowards(key.localRotation,Quaternion.Euler(0,180,angle),Time.deltaTime*420);
   if(!accessible||MenuUp||GameInput.Blocked||Vector3.Distance(view.position,key.position)>3.2f||
      Mathf.Abs(hit.x-KeyX(i))>.028f||Mathf.Abs(hit.y+.215f)>.026f)continue;
   target=i;
   bool stop=e.Running;
   if(e.State==EngineState.Starting||e.State==EngineState.Dead){
    Hint(key,"Двигатель "+(i+1)+(e.State==EngineState.Starting?" • запуск":" • неисправен"));
    holdingKey=-1;continue;
   }
   if(GameInput.InteractDown){holdingKey=i;keyStop=stop;keyTime=0;}
   bool held=holdingKey==i && keyStop==stop && GameInput.InteractHeld;
   float duration=stop?(PlaneTelemetry.OnGround?.35f:IgnitionSystem.OffHoldAir):IgnitionSystem.StartHold;
   if(held)keyTime+=Time.deltaTime;
   Hint(key,(stop?"Остановить":"Запустить")+" двигатель "+(i+1)+(held?" • "+Mathf.Min(100,(int)(100*keyTime/duration))+"%":" • удерживать"));
   if(held&&keyTime>=duration){
    Request(DeckRules.KeyCommand(i,stop));
    holdingKey=-1;
   }
  }
  if(target!=holdingKey||!GameInput.InteractHeld)holdingKey=-1;
 }
 static void EngineKeyAction(PlayerNet user,byte id){
  int i=DeckRules.KeyEngine(id);
  var key=engineKeys[i];
  if(!NetworkServer.active||!key||Vector3.Distance(user.EyePosition,key.position)>3.2f||Time.time<keyNext[i])return;
  var e=SysRefs.Engine(i);
  if(!e)return;
  keyNext[i]=Time.time+.25f;
  if(DeckRules.KeyStop(id)){
   if(e.Running)e.ServerStopRequest(user);
  }else if(e.State==EngineState.Off)e.ServerStartRequest(user,true);
 }

 static Mesh brakeLens;
 static Color[] litLens,darkLens;
 static Light brakeLight;
 static void MountBrakeLight(){
  // RampFx creates this mesh lazily, even if the ramp has never opened.
  var factory=typeof(RampFx).GetMethod("LampMesh",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
  var original=(Mesh)factory.Invoke(null,null);
  if(!brakeLens){
   brakeLens=Object.Instantiate(original);
   litLens=original.colors;
   darkLens=original.colors;
   for(int i=0;i<litLens.Length;i++){
    if(litLens[i].a>.3f)continue;
    litLens[i]=new Color(1,.025f,.012f,.12f);
    darkLens[i]=new Color(.23f,.016f,.01f,.9f);
   }
   brakeLens.colors=darkLens;
  }
  red=Node(parkPlate,"Фонарь тормоза",new Vector3(.072f,0,-.001f));
  red.localRotation=Quaternion.Euler(-90,0,0);
  red.localScale=Vector3.one*.235f;
  red.gameObject.AddComponent<MeshFilter>().sharedMesh=brakeLens;
  var renderer=red.gameObject.AddComponent<MeshRenderer>();
  var fx=Object.FindFirstObjectByType<RampFx>(FindObjectsInactive.Include);
  renderer.sharedMaterial=fx && fx.beaconMaterial ? fx.beaconMaterial : surface;
  var bulb=Node(red,"Свечение",Vector3.up*.21f);
  brakeLight=bulb.gameObject.AddComponent<Light>();
  brakeLight.type=LightType.Point; brakeLight.range=.18f;
  brakeLight.intensity=.25f; brakeLight.color=Color.red;
  brakeLight.enabled=false;
  brakeLens.colors=darkLens;
 }
 static void ShowBrakeLight(bool on){
  if(!brakeLight||brakeLight.enabled==on)return;
  brakeLens.colors=on?litLens:darkLens;
  brakeLight.enabled=on;
 }
}
