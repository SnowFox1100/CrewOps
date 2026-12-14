using UnityEngine;
using Mayday;
using Mayday.Flight;
using T=Mayday.PlaneTelemetry;
using Label=TMPro.TextMeshPro;
public static partial class CrewOps{
 static Display[] screens=new Display[3];
 static float lastVs,landingVs,floatTime,landUntil;
 static bool screenError;
 static void Panels(Transform view,bool accessible){
  if(screenError)return;
  try{
   if(!T.OnGround){lastVs=T.VerticalSpeed;floatTime+=Time.deltaTime;}
   else{
    if(floatTime>1 && T.GroundSpeed>8){landingVs=lastVs;landUntil=Time.time+14;}
    floatTime=0;
   }
   for(int i=0;i<3;i++){
    if(screens[i]==null||!screens[i].root||screens[i].root.parent!=deck.parent)screens[i]=new Display(i);
    screens[i].Refresh(view,accessible);
   }
  }catch(System.Exception e){screenError=true;Debug.LogWarning(e);}
 }
 public static int Knots(float v){return (int)System.Math.Round(v*1.94384449);}
 public static int Feet(float h){return (int)System.Math.Round(h*3.2808399);}
 static string Heading(float h){return (((int)System.Math.Round(h)%360+360)%360).ToString("000")+"°";}
 class Display{
  public Transform root;
  Transform art,horizon,arrow;
  Label top,baseLine,left,right,info,center;
  Label[] tabs=new Label[3];
  int mode;
  float refresh;
  static Color ink=new Color(.014f,.029f,.046f),cyan=new Color(.33f,.92f,1),green=new Color(.42f,1,.6f),gold=new Color(1,.75f,.22f);
  Label Text(float x,float y,float width,float height,string val,Color color){
   var txt=Mark(root,val,width,height);
   txt.transform.localPosition=new Vector3(x,y,-.023f);txt.color=color;
   return txt;
  }
  public Display(int i){
   mode=i;
   root=Node(deck.parent,"Бортовой дисплей "+i,Vector3.zero);
   int side=i==0?-1:1;
   root.position=new Vector3(side*1.29f,3.376f,16.586f);
   root.rotation=Quaternion.Euler(2,side*23,0);
   root.localScale=deck.localScale/2.18f;
   if(i==2){
    root.position=new Vector3(0,3.576f,16.554f);
    root.rotation=Quaternion.identity;root.localScale*=1.32f;
   }
   Box(root,new Vector3(0,0,.067f),new Vector3(.394f,.35f,.131f),new Color(.066f,.094f,.12f));
   Box(root,Vector3.zero,new Vector3(.37f,.283f,.008f),ink);
   for(int k=0;k<3;k++){
    float x=(k-1)*.123f;
    Box(root,new Vector3(x,-.155f,-.008f),new Vector3(.114f,.034f,.022f),new Color(.13f,.19f,.22f)).name="Страница"+k;
    tabs[k]=Text(x,-.155f,.112f,.020f,new[]{"ПОЛЁТ","МАРШРУТ","СИСТЕМЫ"}[k],cyan);
   }
   top=Text(0,.122f,.36f,.023f,"",green);
   baseLine=Text(0,-.116f,.365f,.023f,"",cyan);
   left=Text(-.127f,0,.109f,.19f,"",Color.white);
   right=Text(.127f,0,.109f,.19f,"",Color.white);
   left.fontSize=right.fontSize=.171f;
   center=Text(0,.086f,.15f,.022f,"",gold);
   info=Text(0,-.087f,.17f,.021f,"",Color.white);
   art=Node(root,"Горизонт",new Vector3(0,0,-.009f));
   horizon=Node(art,"Линия горизонта",Vector3.zero);
   Box(horizon,Vector3.zero,new Vector3(.137f,.004f,.002f),Color.white);
   for(int j=-2;j<=2;j++)if(j!=0)Box(horizon,new Vector3(0,j*.017f,0),new Vector3(Mathf.Abs(j)==2?.058f:.034f,.002f,.002f),j>0?cyan:gold);
   for(int sign=-1;sign<=1;sign+=2){
    Box(art,new Vector3(sign*.039f,0,-.006f),new Vector3(.041f,.005f,.002f),gold);
    Box(art,new Vector3(sign*.019f,-.005f,-.006f),new Vector3(.004f,.014f,.002f),gold);
   }
   arrow=Node(root,"Пеленг",new Vector3(0,0,-.012f));
   Box(arrow,Vector3.zero,new Vector3(.004f,.116f,.002f),green);
   for(int s=-1;s<=1;s+=2)Box(arrow,new Vector3(.009f*s,.045f,0),new Vector3(.004f,.031f,.002f),green).localRotation=Quaternion.Euler(0,0,35*s);
  }
  static string Power(int k){
   if(T.EngineRunning==null||T.EngineRunning.Length<=k)return "—";
   if(!T.EngineRunning[k])return "СТОП";
   if(T.ThrottleCmd==null||T.ThrottleCmd.Length<=k)return "ВКЛ";
   return (100*T.ThrottleCmd[k]).ToString("0")+"%";
  }
  public void Refresh(Transform view,bool accessible){
   var hit=Aim(root,view,-.022f);
   if(Avionics&&accessible&&!MenuUp&&Mathf.Abs(hit.y+.155f)<.024f&&Mathf.Abs(hit.x)<.183f){
    int k=hit.x<-.0615f?0:hit.x>.0615f?2:1;
    Hint(root.Find("Страница"+k),"Дисплей • "+tabs[k].text);
    if(GameInput.InteractDown){mode=k;refresh=0;}
   }
   if(Time.unscaledTime<refresh)return;
   refresh=Time.unscaledTime+.08f;
   bool powered=Avionics;
   for(int k=0;k<3;k++)tabs[k].color=powered&&k==mode?green:Color.gray;
   bool route=T.DistanceToDestination>1;
   art.gameObject.SetActive(powered&&mode==0);
   arrow.gameObject.SetActive(powered&&mode==1&&route);
   if(!powered){top.text=baseLine.text=left.text=right.text=info.text=center.text="";return;}
   int vs=Feet(T.VerticalSpeed*60);
   string gear=T.GearPosition>.97f?"ВЫП":T.GearPosition<.03f?"УБР":"ХОД";
   string warning=T.Stalling?"СВАЛИВАНИЕ":T.AutopilotFault?"ОТКАЗ АП":!T.OnGround&&T.AGL<60&&T.VerticalSpeed< -1&&T.GearPosition<.97f?"ВЫПУСТИ ШАССИ":!T.OnGround&&T.AGL<90&&vs< -1100?"СНИЖЕНИЕ":null;
   top.color=warning!=null?gold:green;
   top.text=warning??((aircraft.ApEngaged?"АП":"РУЧН")+"    "+Heading(T.Heading)+"    "+(T.OnGround?"ЗЕМЛЯ":"ПОЛЁТ"));
   baseLine.text="ШАССИ "+gear+"   ЗАКР "+T.Flaps+"   ЩИТ "+(svc.spoiler*50)+"%";
   if(mode==0){
    horizon.localRotation=Quaternion.Euler(0,0,T.Roll);
    horizon.localPosition=horizon.localRotation*new Vector3(0,-Mathf.Clamp(T.Pitch,-18,18)*.0017f,0);
    left.text="KT\n"+Knots(T.Airspeed)+"\n\nGS\n"+Knots(T.GroundSpeed);
    right.text="FT\n"+Feet(T.Altitude)+"\n\nFPM\n"+vs.ToString("+0;-0;0");
    center.text="AGL "+Feet(T.AGL);
    info.text=Time.time<landUntil?"КАС "+Feet(landingVs*60):"КРЕН "+T.Roll.ToString("0")+"°";
   }else if(mode==1){
    arrow.localRotation=Quaternion.Euler(0,0,-T.BearingToDestination);
    left.text="NM\n"+(route?(T.DistanceToDestination/1852).ToString("0.0"):"—")+"\n\nGS\n"+Knots(T.GroundSpeed);
    float closing=T.GroundSpeed*Mathf.Cos(T.BearingToDestination*0.017453293f);
    right.text="BRG\n"+(route?Heading(T.Heading+T.BearingToDestination):"—")+"\n\nМИН\n"+(route&&closing>2?(T.DistanceToDestination/closing/60).ToString("0.0"):"—");
    center.text=route?"НА ЦЕЛЬ":"НЕТ ЦЕЛИ";
    info.text=route?T.BearingToDestination.ToString("+0;-0;0")+"°":"—";
   }else{
    float fuel=0;if(T.FuelLiters!=null)foreach(float f in T.FuelLiters)fuel+=f;
    left.text="РУД 1\n"+Power(0)+"\n\nРУД 2\n"+Power(1);
    right.text="ГИДР\n"+(linked?svc.hyd.ToString("0")+"%":"—")+"\n\nОБОГР\n"+(T.DeiceOn?"ВКЛ":"ВЫКЛ");
    center.text="ТОПЛИВО";
    info.text=svc.work!=0?"СЕРВИС":T.ParkingBrake?"СТОЯНКА":"";
    baseLine.text="ТОПЛИВО "+fuel.ToString("0")+" Л     "+(T.SeatbeltSign?"РЕМНИ ВКЛ":"РЕМНИ ВЫКЛ");
   }
  }
 }
}


