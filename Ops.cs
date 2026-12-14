using System;
using UnityEngine;
using Mayday;
using Mayday.UI;
using System.Collections.Generic;
using MaydayCrew;
using Mayday.World;
using Mayday.Flight;
public static partial class CrewOps {
 static bool MenuUp {get{return TabPanel.TabletUp || TabPanel.IsOpen;}}
 static Material surface;
 static bool running,visible,drawn;
 static bool reported,deckError;
 static float trim;
 static bool fine,map;
 static int selected;
 static float next;
 static bool dirt(AirportDef d){return d.index>0 && d.index%4==1;}
 public static void Controls(ref float pitch,ref float roll,ref float yaw){
  if(PlaneTelemetry.AutopilotOn)return;
  if(task!=null && !done && realism>0)roll*=(float)task.RollResponse;
  if(fine){pitch*=.65f;roll*=.65f;yaw*=.75f;}
  pitch=Mathf.Clamp(pitch+trim,-1,1);
 }
 public static void Tick(){
  try{
   if(!running){running=true;Debug.Log("[CrewOps] 0.22 active");}
   UpdateFreecam();
   if(visible!=MenuUp){
    visible=MenuUp;map=visible;drawn=false;
    Debug.Log("[CrewOps] tablet="+TabPanel.TabletUp+" panel="+TabPanel.IsOpen);
   }
   try{UpdateNose();}catch(Exception e){noseDone=true;Debug.LogWarning(e);}
   focus=null;hintText=null;
   inSeat=PlayerNet.Local && PlayerNet.Local.CurrentSeat is PilotSeat;
   try{Shortcuts();}catch(Exception e){Debug.LogWarning(e);}
   try{Deck();}catch(Exception e){if(!deckError){deckError=true;Debug.LogWarning(e);}}
   try{Systems();}catch(Exception ex){if(!reported){reported=true;Debug.LogWarning(ex);}}
   AimDone();
   AirfieldBirds();
   var p=PlaneFlight.Instance;
   if(!p){trim=0;fine=false;task=null;bus=null;}
   if(p && task!=null && !done){
    if(!PlaneTelemetry.OnGround)departed=true;
    if(departed && (PlaneTelemetry.Crashed || (PlaneTelemetry.OnGround && Math.Abs(p.AlongNoseSpeed)<3)))done=true;
    float dt=Time.deltaTime;
    if(dt>0 && !float.IsNaN(PlaneTelemetry.Roll))task.Tick(Math.Min(1,dt),0,Mathf.Clamp(PlaneTelemetry.Roll,-180,180),!PlaneTelemetry.OnGround);
   }
   if(bus && trip<1){
    trip=Mathf.Min(1,trip+Time.deltaTime/24);
    var from=AirportLayout.Gate;
    var to=AirportLayout.Stand;
    from.y=to.y=0;
    var v=to-from;
    bus.localPosition=Vector3.Lerp(from,to,.08f+.76f*Mathf.SmoothStep(0,1,trip));
    if(v.sqrMagnitude>.1f)bus.localRotation=Quaternion.FromToRotation(Vector3.right,v.normalized);
   }
   var w=WorldManager.Instance;
   if(!w || Time.time<next)return;
   next=Time.time+2;
   foreach(var a in w.LiveAirports){
    if(a==null || !a.contentBuilt || !a.content || a.def==null || a.content.transform.Find("CrewOps"))continue;
    Decor(a);
   }
  }catch(Exception e){next=float.PositiveInfinity;Debug.LogWarning(e);}
 }
 static Transform Box(Transform parent,Vector3 pos,Vector3 size,Color color,PrimitiveType shape=PrimitiveType.Cube){
  var g=GameObject.CreatePrimitive(shape);
  var c=g.GetComponent<Collider>();c.enabled=false;UnityEngine.Object.Destroy(c);
  g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;
  var r=g.GetComponent<Renderer>();
  if(!surface){
   var shader=Shader.Find("Mayday/Stylized");
   if(shader && shader.isSupported)surface=new Material(shader);
   else surface=Mayday.Airport.AssistShapes.Material(parent);
   if(surface)Debug.Log("[CrewOps] material="+surface.shader.name);
  }
  if(surface)r.sharedMaterial=surface;
  else r.enabled=false;
  var b=new MaterialPropertyBlock();
  for(int n=1;n<=6;n++)b.SetColor("_Tint"+n,color);
  b.SetColor("_BaseColor",color);b.SetColor("_Color",color);r.SetPropertyBlock(b);return g.transform;
 }
 static void Decor(AirportRuntime a){
  var root=new GameObject("CrewOps").transform;root.SetParent(a.content.transform,false);
  var d=a.def; var amber=new Color(1,.52f,.08f);var glass=new Color(.07f,.18f,.24f);
  if(dirt(d)){
   for(int i=0;i<12;i++)foreach(int s in new[]{-1,1}){
    var v=new Vector3(Mathf.Lerp(d.XA,d.XB,i/11f),.45f,AirportLayout.RunwayZ+s*(AirportLayout.RunwayWidth*.5f+2));
    Box(root,v,new Vector3(.35f,.9f,.35f),amber);
    Box(root,v+Vector3.up*.35f,new Vector3(.38f,.16f,.38f),Color.white);
   }
  }else if(d.runwayLength>=1200){
   var coach=new GameObject("Apron bus").transform;coach.SetParent(root,false);
   var p=AirportLayout.Parking.center;coach.localPosition=new Vector3(p.x,0,p.y);
   Box(coach,new Vector3(0,1,0),new Vector3(10,1.3f,2.6f),amber);
   Box(coach,new Vector3(0,2,0),new Vector3(9.9f,1,2.55f),glass);
   Box(coach,new Vector3(0,2.6f,0),new Vector3(10,.2f,2.6f),Color.white);
   for(int i=-4;i<=4;i+=2)Box(coach,new Vector3(i,2,0),new Vector3(.12f,1,2.6f),Color.white);
   foreach(int x in new[]{-3,3})foreach(int z in new[]{-1,1})Box(coach,new Vector3(x,.46f,z*1.14f),new Vector3(.92f,.92f,.4f),Color.black);
  }
 }

 static int page,realism=1;
 static Flight task;
 static bool departed,done;
 static Transform bus;
 static float trip;
 static List<DestCard> cards=new List<DestCard>();
 static float refresh;
 static readonly string[] pages={"Проверки","Карта","Рейсы","Задачи","Книга"};
 static readonly string[] notes={
 "Tab → CREW OPS открывает панель экипажа.",
 "Мастеры и запуск над головой. F10 — клавиши.",
 "Шаг триммера 2%. Сброс возвращает ноль.",
 "ТОЧН уменьшает отклик рулей.",
 "При включённом АП поправки отключены.",
 "Замок над пилотами. Открытие прямо на двери.",
 "Рейсы: выбор маршрута у диспетчера.",
 "АВТО рядом со щитками — выпуск при касании.",
 "Груз: закрепите паллеты перед взлётом.",
 "Крен свыше 25° снижает комфорт.",
 "На стоянке проверьте итог в «Задачах».",
 "Экраны: полёт, маршрут, системы.",
 "МАСС учитывает массу учебного груза.",
 "Закрылки слева от тяги, щитки справа.",
 "Щитки 0 / 50 / 100%. На взлёте 0.",
 "У топливной горловины: вода и стоки.",
 "ГИДР. — обслуживание гидравлики.",
 "На стоянке включите тормоз. Нажмите штуцер."
 };
 public static void Book(string[] bodies){
  for(int i=0;i<notes.Length && i<bodies.Length;i++)
   if(!string.IsNullOrEmpty(bodies[i])&&!bodies[i].Contains(notes[i]))bodies[i]+="\n"+notes[i];
 }
 static bool B(int x,int y,int width,string label){return GUI.Button(new Rect(x,y,width,30),label,GUI.skin.button);}
 static void L(int y,string label){GUI.Label(new Rect(14,y,488,44),label);}
 public static void Draw(){
  var w=WorldManager.Instance;if(!w)return;
  if(!freecam)PilotHelp();
  if(!MenuUp)return;
  if(!drawn){drawn=true;Debug.Log("[CrewOps] drawing panel");}
  int depth=0;
  GUI.depth=-100;
  int left=Math.Max(0,Screen.width-526);
  if(GUI.Button(new Rect(Screen.width-164,8,150,34),map?"CREW OPS 0.22  ×":"CREW OPS 0.22  +",GUI.skin.button))map=!map;
  if(PlayerNet.Local && GUI.Button(new Rect(Screen.width-399,8,226,34),freecam||cameraQueued?"F9   Вернуться к игроку":"F9   Свободная камера",GUI.skin.button))ToggleFreecam();
  if(!map){GUI.depth=depth;return;}
  GUI.BeginGroup(new Rect(left,46,514,390),new GUIContent(),GUI.skin.box);
  try{
   GUI.DrawTexture(new Rect(0,0,514,390),Texture2D.blackTexture);
   for(int i=0;i<5;i++)if(B(7+100*i,8,98,(page==i?"• ":"")+pages[i]))page=i;
   if(page==0){
    L(54,"ПЕРЕД ВЫРУЛИВАНИЕМ    /    Показания самолёта");
    if(!PlaneFlight.Instance){L(100,"Ожидание самолёта");return;}
    Check(92,"Батарея включена",PlaneTelemetry.BatteryOn);
    Check(124,"Стояночный тормоз установлен",PlaneTelemetry.ParkingBrake);
    Check(156,"Топливный шланг отсоединён",!PlaneTelemetry.FuelHoseConnected);
    Check(188,"Трап убран",!PlaneTelemetry.StairsDocked);
    Check(220,"Дверь и рампа закрыты",!PlaneTelemetry.MainDoorOpen&&!PlaneTelemetry.RampOpen);
    Check(252,"Табло ремней включено",PlaneTelemetry.SeatbeltSign);
    Check(284,"Триммер в нейтрали",Math.Abs(trim)<.001f);
    if(!linked){if(B(14,330,460,"Запросить данные у хоста Crew Ops 0.22"))Request(0);}
    else{
    L(320,"Вода "+svc.water.ToString("0")+"%    Отходы "+svc.waste.ToString("0")+"%    Гидравлика "+svc.hyd.ToString("0")+"%");
    L(350,"Закрылки "+modes[svc.mode]+"    Щитки "+(svc.spoiler*50)+"%    "+(svc.work==0?"":"Обслуживание"));}   }else if(page==1)Chart(w);
   else if(page==2){
    L(54,"ДИСПЕТЧЕРСКАЯ   /   Выбор рейса в штатном меню");
    if(Time.unscaledTime>=refresh){refresh=Time.unscaledTime+1;DispatchData.Read(cards);}
    if(cards.Count==0)L(100,"Сейчас нет доступных предложений.");
    for(int i=0;i<Math.Min(cards.Count,4);i++){
     var d=cards[i];
     L(100+i*66,d.code+"   "+d.name+"    "+d.km.ToString("0.0")+" км\n"+DispatchData.ContractName(d.contract)+"    •    "+d.pax+" пасс.    •    "+d.estPay);
    }
   }else if(page==3)Tasks(w);
   
   else for(int i=0;i<notes.Length;i++)L(44+i*19,notes[i]);
  }finally{GUI.EndGroup();GUI.depth=depth;}
 }
 static void Check(int y,string label,bool ok){L(y,(ok?"[OK]    ":"[  ]       ")+label);}
 static Transform deck;
 static Transform[] caps=new Transform[5];
 static TMPro.TextMeshPro status;
 static readonly string[] keys={"−","0","+","ТОЧН","МАСС"};
 static TMPro.TextMeshPro Mark(Transform parent,string label,float width,float height){
  var obj=new GameObject("Engraving",typeof(RectTransform),typeof(TMPro.TextMeshPro));
  obj.transform.SetParent(parent,false);
  var text=obj.GetComponent<TMPro.TextMeshPro>();
  if(UIFonts.Body)text.font=UIFonts.Body;
  text.rectTransform.sizeDelta=new Vector2(width,height);
  text.alignment=TMPro.TextAlignmentOptions.Center;
  text.fontSize=height*8;
  text.text=label;
  return text;
 }
 static CockpitInstruments panel;
 public static void Mount(CockpitInstruments c){panel=c;}
 static void MountPad(Transform root,float height){
  var dark=new Color(.064f,.105f,.125f);
  Box(root,new Vector3(0,0,.043f),new Vector3(.35f,height,.09f),dark);
  foreach(int side in new[]{-1,1}){
   Box(root,new Vector3(side*.166f,0,-.008f),new Vector3(.014f,height,.024f),new Color(.27f,.32f,.33f));
   foreach(int end in new[]{-1,1}){
    var screw=Box(root,new Vector3(side*.166f,end*(height*.5f-.012f),-.021f),new Vector3(.009f,.002f,.009f),Color.gray,PrimitiveType.Cylinder);
    screw.localRotation=Quaternion.Euler(90,0,0);
   }
  }
 }
 static void Deck(){
  var local=PlayerNet.Local;
  if(!panel||!local)return;
  if(!deck){
   if(!panel.horizon && !panel.yokeL && !panel.yokeR)return;
   var mid=new Vector3(.907f,4.49f,16.06f);
   deck=Node(panel.transform,"Верхний пульт",Vector3.zero);
   deck.position=mid;deck.rotation=Quaternion.Euler(-59,0,0);
   var scale=deck.lossyScale;
   deck.localScale=new Vector3(2.18f/scale.x,2.18f/scale.y,2.18f/scale.z);
   Debug.Log("[CrewOps] overhead "+mid+" scale "+deck.lossyScale);   var dark=new Color(.064f,.105f,.125f);
   MountPad(deck,.135f);   Box(deck,Vector3.zero,new Vector3(.32f,.11f,.019f),new Color(.06f,.09f,.12f));
   Debug.Log("[CrewOps] overhead ready");
   status=Mark(deck,"ТРИММЕР",.31f,.024f);
   status.transform.localPosition=new Vector3(0,.026f,-.011f);
   for(int i=0;i<5;i++){
    var cap=caps[i]=new GameObject(keys[i]).transform;cap.SetParent(deck,false);
    cap.localPosition=new Vector3((i-2)*.061f,-.019f,-.018f);
    var button=Box(cap,Vector3.zero,new Vector3(.052f,.009f,.052f),i<3?new Color(.15f,.34f,.48f):new Color(.44f,.24f,.06f),PrimitiveType.Cylinder);
    button.localRotation=Quaternion.Euler(90,0,0);
    Mark(cap,keys[i],.054f,i<3?.030f:.014f).transform.localPosition=new Vector3(0,0,-.011f);
   }
  }
  var cam=Camera.main;
  if(!cam)cam=local.GetComponentInChildren<Camera>();
  if(!status)return;
  if(!cam)return;
  var view=cam.transform;
  var origin=deck.InverseTransformPoint(view.position);
  var dir=deck.InverseTransformDirection(view.forward);
  var hit=origin+dir*((-.027f-origin.z)/Math.Max(.001f,dir.z));
  for(int i=0;i<5;i++){
   float x=(i-2)*.061f;
   bool hover=AtControls(local) && !GameInput.Blocked && !MenuUp && dir.z>.2f && origin.z<0 && Math.Abs(hit.x-x)<.0304f && Math.Abs(hit.y+.019f)<.029f;
   if(hover)Hint(caps[i],i==0?"Триммер −2%":i==1?"Нейтраль триммера":i==2?"Триммер +2%":i==3?"Точное управление":"Учёт массы");
   if(hover && GameInput.InteractDown){
    Request((byte)(26+i));
   }
   caps[i].localPosition=new Vector3(x,-.019f,hover?-.024f:(i==3&&fine||i==4&&realism==1)?-.013f:-.018f);
  }
  string msg="ТРИММЕР "+trim.ToString("+0%;-0%;0%")+(fine?"  ТОЧН":"")+(realism==1?"  МАСС":"")+(PlaneTelemetry.AutopilotOn?"  АП":"");
  if(status.text!=msg)status.text=msg;
 } 
 static void Chart(WorldManager w){
  var list=w.LiveAirports;if(list==null || list.Count==0){L(60,"Ожидание аэродромов");return;}
  double x=double.MaxValue,z=x,X=double.MinValue,Z=X;
  int n=0;
  foreach(var a in list){if(a==null||a.def==null)continue;var d=a.def;n++;x=Math.Min(x,d.absX);X=Math.Max(X,d.absX);z=Math.Min(z,d.absZ);Z=Math.Max(Z,d.absZ);}
  if(n==0)return;
  double scale=Math.Min(408/Math.Max(1,X-x),180/Math.Max(1,Z-z));
  int j=0;
  foreach(var a in list){
   if(a==null||a.def==null)continue;var d=a.def;
   int u=215+(int)((d.absX-(X+x)/2)*scale),v=146-(int)((d.absZ-(Z+z)/2)*scale);
   if(B(u,v,84,(j==selected%n?"• ":"")+d.code))selected=j;
   if(j++==selected%n)L(282,d.name+"   /   "+d.code+"    ВПП "+d.runwayLength.ToString("0")+" м    Высота "+d.elevation.ToString("0")+" м\n"+(dirt(d)?"Полевая разметка":d.elevation>=1000?"Высокогорный":d.runwayLength>=1200?"Большой аэропорт":"Региональный"));
  }
  if(B(14,340,220,"Следующий аэродром"))selected=(selected+1)%n;
 }
 static void Tasks(WorldManager w){
  L(53,"УЧЕБНЫЙ РЕЙС   /   Локальная оценка без выплат");
  var p=PlaneFlight.Instance;
  bool parked=p && p.OnGroundNow && Math.Abs(p.AlongNoseSpeed)<1;
  if(parked && (task==null||done)){
   if(B(14,88,150,"180 пассажиров"))Start(Mission.Passenger,180,0);
   if(B(170,88,150,"12 паллет"))Start(Mission.Cargo,0,12);
   if(B(326,88,166,"90 мест + 6 паллет"))Start(Mission.Combi,90,6);
  }
  if(task!=null){
   L(128,(done?"Итог":departed?"В полёте":"Подготовка")+"    "+(PlaneTelemetry.Crashed?0:task.BonusFraction*100).ToString("0")+"%    Пассажиры: "+task.Occupied+"    Паллеты: "+task.Pallets);
   L(158,"Повреждения: "+task.Damage.ToString("0")+"%    Дискомфорт: "+task.Discomfort.ToString("0")+"%");
   if(parked&&!departed && task.Loose>0 && B(14,195,240,"Закрепить паллету • ещё "+task.Loose))task.SecureOne();
   if(parked && B(275,195,180,"Снять задачу"))task=null;
  }else if(!parked)L(130,"Для выбора остановите самолёт на земле.");
  L(245,"Перронный автобус • демонстрация без посадки пассажиров");
  if(bus && trip<1){L(284,"К самолёту: "+trip.ToString("0%"));return;}
  if(parked && w.LiveAirports!=null)foreach(var a in w.LiveAirports){
   if(a==null||!a.content||!a.site||Mayday.Airport.AirportSites.PlaneDistanceTo(a.site)>350)continue;
   var coach=a.content.Find("CrewOps/Apron bus");
   if(coach){if(B(14,290,320,"Отправить автобус • "+a.def.code)){bus=coach;trip=0;}return;}
  }
  L(290,"Доступен у стоянки крупного аэропорта.");
 }
 static void Start(Mission m,int n,int k){task=new Flight(m,1,n,k);departed=done=false;}
}
