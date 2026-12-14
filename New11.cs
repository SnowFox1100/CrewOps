using UnityEngine;
using Mayday;
using Mayday.Systems;
using Mayday.Flight;
using T=Mayday.PlaneTelemetry;
public static partial class CrewOps{
 static bool Avionics=>T.BatteryOn && (!NavScreenFault.Instance || !NavScreenFault.Instance.Broken);
 static Transform selector,brake,red,gearPlate,parkPlate;
 static Transform[] lenses=new Transform[4];
 static void Ledge(int side){
  var obj=Box(housing,Vector3.zero,Vector3.one,metal);
  obj.position=new Vector3(0,0,15);obj.rotation=Quaternion.identity;
  obj.name="Бортовая консоль";
  var vertices=new Vector3[24];
  float[] zs={-.93f,-.79f,.65f,1.39f},xs={2.49f,2.29f,2.21f,1.93f};
  var ids=new System.Collections.Generic.List<int>();
  for(int j=0;j<4;j++){
   float x=xs[j],w=j==3?2.83f:2.895f;
   float[] xx={x+.11f,x,x,x+.055f,w,w-.04f},yy={2.23f,2.38f,2.83f,2.89f,2.89f,2.23f};
   for(int i=0;i<6;i++){
    int a=j*6+i,b=j*6+(i+1)%6;
    vertices[a]=new Vector3(side*xx[i],yy[i],zs[j]);
    if(j<3)ids.AddRange(new[]{a,a+6,b,b,a+6,b+6});
   }
  }
  for(int i=1;i<5;i++)ids.AddRange(new[]{0,i,i+1,18,19+i,18+i});
  if(side<0)ids.Reverse();
  var m=new Mesh();m.vertices=vertices;m.triangles=ids.ToArray();m.RecalculateNormals();m.RecalculateBounds();
  obj.GetComponent<MeshFilter>().sharedMesh=m;
 }
 static Transform Plate(string name,Vector3 pos,float angle,float width,float height){
  var t=Node(housing,name,Vector3.zero);t.position=pos;t.rotation=Quaternion.Euler(angle,0,0);
  Box(t,new Vector3(0,0,.048f),new Vector3(width,height,.095f),metal);
  Box(t,new Vector3(-.04f,0,-.003f),new Vector3(.033f,height*.73f,.009f),Color.black);
  return t;
 }
 static void Beam(Transform parent,int side,bool nose){
  int i=(nose?0:2)+(side>0?1:0);
  var t=Node(parent,"Фара",nose?new Vector3(side*.142f,-.68f,.09f):Vector3.zero);
  if(!nose)t.position=new Vector3(side*4.475f,1.615f,5.25f);
  t.localRotation=Quaternion.Euler(nose?4:6,side*(nose?9:3),0);
  Box(t,Vector3.zero,new Vector3(.165f,.056f,.165f),metal,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
  var lens=lenses[i]=Box(t,new Vector3(0,0,.061f),new Vector3(.13f,.007f,.13f),Color.white,PrimitiveType.Cylinder);
  lens.localRotation=Quaternion.Euler(90,0,0);
  var l=taxi[i]=Node(t,"Луч",new Vector3(0,0,.11f)).gameObject.AddComponent<Light>();
  l.type=LightType.Spot;l.spotAngle=nose?65:38;l.range=nose?65:175;l.intensity=nose?650:3400;
  l.color=new Color(1,.95f,.84f);l.enabled=false;
 }
 static TMPro.TextMeshPro gearState,parkState;
 static Renderer[] scopes;
 static void Fit11(){
  var radars=new System.Collections.Generic.List<Renderer>();
  var annunciator=Node(housing,"Индикация шасси",Vector3.zero);
  annunciator.position=new Vector3(-.122f,3.027f,16.627f);annunciator.rotation=Quaternion.identity;
  Box(annunciator,new Vector3(0,0,.048f),new Vector3(.465f,.265f,.095f),metal);
  for(int row=-1;row<=1;row+=2)Box(annunciator,new Vector3(0,row*.06f,-.004f),new Vector3(.419f,.098f,.009f),Color.black);
  gearState=Mark(annunciator,"",.392f,.044f);parkState=Mark(annunciator,"",.392f,.044f);
  gearState.transform.localPosition=new Vector3(0,.06f,-.011f);
  parkState.transform.localPosition=new Vector3(0,-.06f,-.011f);
  gearPlate=Plate("Шасси",new Vector3(.244f,3.027f,16.627f),0,.213f,.265f);
  LabelAt(gearPlate,"УБР",.051f,.087f,.076f,.027f);
  LabelAt(gearPlate,"ВЫП",.051f,-.087f,.076f,.027f);
  selector=Node(gearPlate,"Селектор",Vector3.zero);
  Box(selector,new Vector3(0,0,-.045f),new Vector3(.022f,.023f,.09f),Color.gray);
  Box(selector,new Vector3(0,0,-.099f),new Vector3(.089f,.026f,.089f),Color.black,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
  parkPlate=Plate("Стояночный тормоз",new Vector3(-.125f,2.5308f,15.765f),91.4f,.245f,.196f);
  brake=Node(parkPlate,"Ручка",new Vector3(-.04f,0,0));
  Box(brake,new Vector3(0,0,.039f),new Vector3(.019f,.019f,.088f),Color.gray);
  Box(brake,Vector3.zero,new Vector3(.133f,.074f,.028f),new Color(.19f,.21f,.23f));
  Mark(brake,"ТОРМОЗ",.122f,.026f).transform.localPosition=new Vector3(0,0,-.016f);
  red=Box(parkPlate,new Vector3(.072f,0,-.018f),new Vector3(.053f,.02f,.053f),Color.red,PrimitiveType.Cylinder);
  red.localRotation=Quaternion.Euler(90,0,0);
  var glow=red.gameObject.AddComponent<Light>();glow.type=LightType.Point;glow.range=.18f;glow.intensity=.25f;glow.color=Color.red;
  foreach(var t in panel.transform.root.GetComponentsInChildren<Transform>(true)){
   var n=t.name;
   if(n=="ManualPocket_R"){RemoveRightHolder(t);continue;}
   if(n=="RadarScope_L"||n=="RadarScope_R")radars.AddRange(t.GetComponentsInChildren<Renderer>(true));
   if(n=="GearButton"||n=="Handbrake"||n=="NavScreen"){
    foreach(var r in t.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
    if(n!="NavScreen")foreach(var c in t.GetComponentsInChildren<Collider>(true))c.enabled=false;
   }
   if(n=="Gear_Nose"||n=="Gear_Main_L"||n=="Gear_Main_R"){
    bool nose=n=="Gear_Nose";
   if(!nose){
    var pivot=t.localPosition;
    pivot.z=PlaneLayout.MainGear[n=="Gear_Main_L"?0:1].z;
    t.localPosition=pivot;
   }
    if(!t.Find("Амортизатор")){
     ExtendGear(t,nose);
     var strut=Node(t,"Амортизатор",Vector3.zero);
     float d=nose?.204f:.264f;
     Box(strut,new Vector3(0,-.37f,0),new Vector3(d,.53f,d),Color.gray,PrimitiveType.Cylinder);
     Box(strut,new Vector3(0,-.86f,0),new Vector3(d*1.14f,.044f,d*1.14f),metal,PrimitiveType.Cylinder);
     Box(strut,new Vector3(0,-1.08f,0),new Vector3(d*.72f,nose?.26f:.34f,d*.72f),Color.white,PrimitiveType.Cylinder);
    }
    if(nose){
     Box(t,new Vector3(0,-.68f,.025f),new Vector3(.295f,.05f,.07f),metal);
     Beam(t,-1,true);Beam(t,1,true);
    }
    legs[nose?0:n.EndsWith("_L")?1:2]=t.GetComponentsInChildren<Renderer>(true);
   }
   if(!t.parent||Mathf.Abs(t.localPosition.x)<12||Mathf.Abs(t.localPosition.x)>16)continue;
   if((t.parent.name=="PlaneExterior"&&(n.StartsWith("Nacelle_")||n.StartsWith("Prop_")||n.StartsWith("PropDisc_")||n.StartsWith("Cowl_")||n.StartsWith("EngineBay_")||n.StartsWith("BaySolids_")||n.StartsWith("ANCHOR_")))||n=="Engine_L"||n=="Engine_R"){
    if(!t.Find("CrewMount11")){t.localPosition-=Vector3.forward*1.42f;Node(t,"CrewMount11",Vector3.zero);}
   }
  }
  scopes=radars.ToArray();
  Beam(aircraft.transform,-1,false);Beam(aircraft.transform,1,false);
 }

 static void Update11(Transform view,bool accessible){
  StowNose();
  bool failed=NavScreenFault.Instance&&NavScreenFault.Instance.Broken;
  if(scopes!=null)foreach(var r in scopes)if(r)r.forceRenderingOff=failed;
  if(!Avionics){
   armed=false;autopilotInfo.text="";
   if(failed){fine=false;trim=0;status.text="";}
   if(Mirror.NetworkServer.active&&aircraft.ApEngaged){
    var p=PlaneFlight.FindPilot()??PlaneFlight.FindCopilot();
    if(p)aircraft.ServerDisengageAp(p,p.EyePosition);
   }
  }
  for(int i=0;i<4;i++)if(taxi[i]){
   bool power=EnabledLamp(i<2?4:3)&&T.BatteryOn&&!T.Crashed&&(i>=2||T.GearPosition>.92f);
   taxi[i].enabled=power;lenses[i].gameObject.SetActive(power);
  }
  bool down=T.GearDownCommand,on=T.ParkingBrake;
  selector.localPosition=new Vector3(-.04f,down?-.073f:.073f,0);
  brake.localPosition=new Vector3(-.04f,0,on?-.081f:-.026f);
  red.gameObject.SetActive(on);
  gearState.text=!T.BatteryOn?"":T.GearPosition>.97f?"ШАССИ  ВЫП":T.GearPosition<.03f?"ШАССИ  УБР":"ШАССИ  ХОД";
  gearState.color=T.GearPosition>.97f?Color.green:T.GearPosition<.03f?Color.white:goldInk;
  parkState.text=!T.BatteryOn?"":on?"СТОЯН. ТОРМОЗ":T.Braking?"ТОРМОЖЕНИЕ":"ТОРМОЗ  ОТП";
  parkState.color=on?new Color(1,.32f,.18f):Color.white;
  if(!accessible||MenuUp||GameInput.Blocked)return;
  var g=Aim(gearPlate,view,-.095f);
  var b=Aim(parkPlate,view,brake.localPosition.z);
  if(Mathf.Abs(g.x+.04f)<.084f&&Mathf.Abs(g.y)<.137f){
   Hint(selector,down?"Убрать шасси":"Выпустить шасси");
   if(GameInput.InteractDown)Request(14);
  }else if(Mathf.Abs(b.x+.04f)<.095f&&Mathf.Abs(b.y)<.086f){
   Hint(brake,on?"Снять со стояночного тормоза":"Включить стояночный тормоз");
   if(GameInput.InteractDown)Request(15);
  }
 }
}

