using UnityEngine;
using Mayday;
using Mayday.Flight;
using Mayday.Systems;
using Mayday.Service;
using Mirror;
using System.Collections.Generic;
public static partial class CrewOps {
 static Turnaround svc=new Turnaround();
 static Transform ports,levers;
 static Transform[] bars=new Transform[3],handles=new Transform[2];
 static TMPro.TextMeshPro[] labels=new TMPro.TextMeshPro[3];

 static readonly string[] names={"ВОДА","СТОКИ","ГИДР."};
 static readonly string[] modes={"АВТО","УБР","ВЗЛ","ПОС"};
 static PlaneFlight aircraft;
 static bool oldGear;
 static int oldFlaps;

 static bool Parked(){return aircraft && aircraft.OnGroundNow && Mathf.Abs(aircraft.AlongNoseSpeed)<.5f && PlaneTelemetry.ParkingBrake;}
 public static float GearTime(float normal){return svc.GearTime(normal);}
 public static float Drag(float normal){return svc.Drag(normal);}
 public static void Flush(){svc.Flush();}
 public static bool Manual(PlaneFlight p){
  if(svc.mode==0 || p.ApLandFlying || p.ApLandArmed)return false;
  byte val=(byte)(svc.mode-1);
  if(p.FlapSetting!=val)p.NetworkflapSetting=val;
  return true;
 }
 static Transform Node(Transform parent,string name,Vector3 pos){
  var tr=new GameObject(name).transform;tr.SetParent(parent,false);tr.localPosition=pos;return tr;
 }
 static Transform[] original=new Transform[2];
 static Vector3[] home=new Vector3[2];
 public static void Extend(ExteriorAnimator rig,float setting){
  float t=Mathf.Clamp01(setting*.5f);
  for(int i=0;i<2;i++){
   var h=i==0?rig.flapL:rig.flapR;
   if(h==null||!h.t||!h.t.parent)continue;
   var part=h.t;
   if(original[i]!=part){
    original[i]=part;home[i]=part.localPosition;
    Debug.Log("[CrewOps] flap "+part.name+" "+part.position);
   }
   var delta=new Vector3(0,-.045f*t*t,-.28f*t);
   part.localPosition=home[i]+part.parent.InverseTransformVector(delta);
  }
 }
 static Transform speedRoot;
 static void BuildPorts(){
  GroundPanel();
  Box(ports,new Vector3(0,0,.098f),new Vector3(1.13f,.48f,.19f),new Color(.23f,.27f,.28f));  Box(ports,Vector3.zero,new Vector3(1.17f,.52f,.09f),new Color(.065f,.10f,.13f));
  var colors=new[]{new Color(.04f,.63f,.99f),new Color(.86f,.49f,.13f),new Color(.81f,.15f,.31f)};
  for(int i=0;i<3;i++){
   float x=(i-1)*.38f;
   var socket=Node(ports,names[i],new Vector3(x,-.035f,-.062f));
   var ring=Box(socket,Vector3.zero,new Vector3(.21f,.048f,.21f),colors[i],PrimitiveType.Cylinder);
   ring.localRotation=Quaternion.Euler(90,0,0);
   var cap=Box(socket,new Vector3(0,0,-.055f),new Vector3(.15f,.032f,.15f),Color.gray,PrimitiveType.Cylinder);
   cap.localRotation=ring.localRotation;
   Box(socket,new Vector3(0,0,-.097f),new Vector3(.14f,.038f,.04f),colors[i]);
   bars[i]=Box(ports,new Vector3(x,-.19f,-.05f),new Vector3(.3f,.03f,.012f),colors[i]);
   labels[i]=Mark(ports,names[i],.37f,.071f);
   labels[i].enableAutoSizing=true;labels[i].fontSizeMin=.24f;labels[i].fontSizeMax=.48f;
   labels[i].transform.localPosition=new Vector3(x,.159f,-.064f);
  }
  Debug.Log("[CrewOps] service ports "+ports.position);
 }
 static Vector3 Aim(Transform root,Transform view,float depth){
  var o=root.InverseTransformPoint(view.position);var d=root.InverseTransformDirection(view.forward);
  if(o.z>=depth||o.z< -4 ||d.z<.18f)return Vector3.one*99;
  return o+d*((depth-o.z)/d.z);
 }
 static Transform upper;
 static TMPro.TextMeshPro[] knobs=new TMPro.TextMeshPro[3],gates=new TMPro.TextMeshPro[2];

 static bool armed,hadAir;
 public static float Touch(float strength){


  return strength*(1+.45f*System.Math.Min(1,strength*2));
 }
 static void Handles(Transform view,bool accessible){
  if(!deck)return;
  var dark=new Color(.065f,.09f,.12f);
  if(!upper||upper.parent!=deck.parent){
   upper=Node(deck.parent,"Связь и посадка",Vector3.zero);
   upper.position=new Vector3(-.907f,4.49f,16.06f);upper.rotation=deck.rotation;upper.localScale=deck.localScale;
   MountPad(upper,.14f);
   Box(upper,Vector3.zero,new Vector3(.32f,.133f,.022f),dark);
   for(int i=0;i<2;i++){
    float x=(i-1)*.104f;
    knobs[i]=Mark(upper,"",.084f,.018f);
    knobs[i].transform.localPosition=new Vector3(x,.044f,-.014f);
   }
  }
  var hit=Aim(upper,view,-.043f);
  if(accessible&&!MenuUp&&Mathf.Abs(hit.y+.013f)<.043f){
   if(Mathf.Abs(hit.x+.104f)<.05f){Hint(knobs[0].transform.parent.Find("Салон"),"Громкая связь");if(GameInput.InteractDown)Request(6);}
   else if(Mathf.Abs(hit.x)<.05f){Hint(upper.Find("Замок"),locked?"Отпереть кабину":"Запереть закрытую дверь");if(GameInput.InteractDown)Request(10);}
  }
  knobs[0].text=!linked?"ТАБ":PublicAddress.IsHolder(PlayerNet.Local.netId)?"ОТБОЙ":PublicAddress.HolderNetId!=0?"ЗАНЯТО":"ВЫЗОВ";
  knobs[1].text=locked?"ЗАПЕРТО":"ЗАМОК";  
  if(!levers||levers.parent!=deck.parent){
   levers=Node(deck.parent,"Механизация крыла",Vector3.zero);
   levers.position=new Vector3(0,2.77f,16.38f);levers.rotation=Quaternion.Euler(78,0,0);
   levers.localScale=deck.localScale/2.18f;
   for(int i=0;i<2;i++){
    float x=i==0?-.341f:.341f;
    Box(levers,new Vector3(x,0,.048f),new Vector3(.214f,.43f,.12f),dark);
    Box(levers,new Vector3(x*.74f,0,.095f),new Vector3(.14f,.38f,.06f),dark);
    Box(levers,new Vector3(x,-.035f,-.014f),new Vector3(.045f,.258f,.012f),Color.black);
    Mark(levers,i==0?"ЗАКРЫЛКИ":"ЩИТКИ",.21f,.033f).transform.localPosition=new Vector3(x,.18f,-.014f);
    gates[i]=Mark(levers,"",.20f,.04f);
    gates[i].transform.localPosition=new Vector3(x,.132f,-.014f);
    int stops=i==0?4:3;
    for(int n=0;n<stops;n++)Box(levers,new Vector3(x-.063f,.070f-.214f*n/(stops-1),-.016f),new Vector3(.048f,.009f,.009f),Color.white);
    var h=handles[i]=Node(levers,i==0?"Закрылки":"Щитки",new Vector3(x,0,-.016f));
    Box(h,new Vector3(0,0,-.046f),new Vector3(.026f,.024f,.09f),Color.gray);
    var grip=Box(h,new Vector3(0,0,-.092f),new Vector3(.056f,.077f,.056f),i==0?Color.white:new Color(1,.44f,.05f),PrimitiveType.Cylinder);
    grip.localRotation=Quaternion.Euler(0,0,90);
   }
  }
  if(!knobs[2]||knobs[2].transform.parent!=levers){
   Box(levers,new Vector3(.341f,-.253f,.012f),new Vector3(.208f,.092f,.085f),dark);
   Box(levers,new Vector3(.341f,-.249f,-.039f),new Vector3(.187f,.065f,.02f),new Color(.14f,.29f,.32f)).name="Авто";
   knobs[2]=Mark(levers,"АВТО",.18f,.035f);knobs[2].transform.localPosition=new Vector3(.341f,-.249f,-.051f);
  }
  knobs[2].text=armed?"АВТО ВКЛ":"АВТО ВЫКЛ";
  var autoHit=Aim(levers,view,-.051f);
  bool autoOver=accessible&&!MenuUp&&Mathf.Abs(autoHit.x-.341f)<.10f&&Mathf.Abs(autoHit.y+.249f)<.04f;
  if(autoOver){Hint(levers.Find("Авто"),"Автовыпуск щитков при касании");if(linked&&GameInput.InteractDown)Request(25);}
  var face=Aim(levers,view,-.018f);
  var hand=Aim(levers,view,-.108f);
  for(int i=0;i<2;i++){
   float x=i==0?-.341f:.341f;
   float y=.070f-.214f*(i==0?svc.mode/3f:svc.spoiler*.5f);
   bool over=(Mathf.Abs(hand.x-x)<.092f&&Mathf.Abs(hand.y-y)<.054f)||(Mathf.Abs(face.x-x)<.103f&&Mathf.Abs(face.y)<.204f);
   handles[i].localPosition=new Vector3(x,y,over?-.025f:-.016f);
   if(accessible&&over&&!MenuUp&&!autoOver){Hint(handles[i],i==0?"Закрылки • "+modes[svc.mode]:"Щитки • "+(50*svc.spoiler)+"%");if(GameInput.InteractDown)Request((byte)(i+4));}
   gates[i].text=!linked?"СВЯЗЬ":i==0?modes[svc.mode]:(50*svc.spoiler)+"%";
  }
 } static void Systems(){
  var p=PlaneFlight.Instance;
  if(!p){aircraft=null;return;}
  if(aircraft!=p){

   if(ports)UnityEngine.Object.Destroy(ports.gameObject);
   ports=null;
   ResetLocalDeck();
   aircraft=p;svc=new Turnaround();oldGear=PlaneTelemetry.GearDownCommand;oldFlaps=p.FlapSetting;
   BindNetwork();
  }
  SyncCrew();
  AdjustBoarding();
  if(!ports)BuildPorts();
  float dt=Mathf.Min(.25f,Time.deltaTime);
  if(NetworkServer.active){
   ServiceWatch();
   if(!Avionics)armed=false;
   if(armed && hadAir && p.OnGroundNow){
    if(!PlaneTelemetry.Crashed && PlaneTelemetry.GroundSpeed>8)svc.spoiler=2;
    armed=false;
   }
   hadAir=!p.OnGroundNow;
   var k=HotWaterMachine.Current;
   svc.UpdateFlaps(dt,p.FlapSetting);
   svc.Step(dt,Parked(),!p.OnGroundNow,k&&k.Flowing,oldGear!=PlaneTelemetry.GearDownCommand,oldFlaps!=p.FlapSetting);
   oldGear=PlaneTelemetry.GearDownCommand;oldFlaps=p.FlapSetting;
   Broadcast();
  }else svc.brake=Mathf.MoveTowards(svc.brake,svc.spoiler*.5f,dt);
  Spoilers();
  var local=PlayerNet.Local;if(!local)return;
  var cam=Camera.main;if(!cam)cam=local.GetComponentInChildren<Camera>();
  if(!cam)return;
  bool accessible=AtControls(local)&&!GameInput.Blocked;
  if(deck){Handles(cam.transform,accessible);Panels(cam.transform,accessible);CabinView(cam.transform,accessible);FlightDeck(cam.transform,accessible);}
  if(!ports)return;
  var hit=Aim(ports,cam.transform,-.14f);
  for(int i=0;i<3;i++){
   float value=i==0?svc.water:i==1?svc.waste:svc.hyd;
   float x=(i-1)*.38f;
   bool over=Mathf.Abs(hit.x-x)<.177f&&Mathf.Abs(hit.y)<.22f&&!MenuUp&&!GameInput.Blocked&&NearPorts(local);
   bars[i].localScale=new Vector3(.003f*value,.03f,.012f);
   bars[i].localPosition=new Vector3(x-.15f+.0015f*value,-.19f,-.05f);
   labels[i].text=!linked?"СВЯЗЬ":(over&&!Parked()?"ТОРМ.":svc.work==i+1?"СТОП":names[i])+" "+value.ToString("0")+"%";
   if(over)Hint(ports.Find(names[i]),!Parked()?"Включите стояночный тормоз":!HasHose(local)?"Возьмите шланг топливозаправщика":svc.work==i+1?"Остановить обслуживание":i==0?"Заправить воду":i==1?"Откачать отходы":"Обслужить гидравлику");
   if(over&&Parked()&&HasHose(local)&&GameInput.InteractDown)Request((byte)(i+1));
  }
 }
}










