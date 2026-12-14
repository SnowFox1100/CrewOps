using UnityEngine;
using UnityEngine.InputSystem;
using Mayday;
using Mayday.Flight;
using Mayday.Rendering;
using Mayday.Systems;
using System.Collections.Generic;
public static partial class CrewOps{
 static byte lights=DeckRules.DefaultLights;
 public static bool LandingPower(){return EnabledLamp(3)&&PlaneTelemetry.BatteryOn&&!PlaneTelemetry.Crashed;}
 static Transform housing;
 static readonly string[] lampNames={"МАЯК","СТРОБ","БАНО","ПОСАД","РУЛЁЖ"};
 static readonly string[] lampTips={"Проблесковый маяк","Стробоскопы","Бортовые огни","Посадочные фары","Рулёжные фары"};
 static readonly object highlightOwner=new object();
 static CockpitControl apTarget;
 static Transform focus,marked;
 static HighlightParts parts=new HighlightParts();
 static string hintText;
 static bool inSeat,hideKeys;
 static Light[] taxi=new Light[4];
 static PlaneExteriorLights outside;
 static TMPro.TextMeshPro autopilotInfo;
 static float nextClean;
 static void Hint(Transform item,string label){
  if(!item||MenuUp||GameInput.Blocked)return;
  focus=item;hintText=label;
 }
 static void AimDone(){
  if(marked==focus)return;
  Highlights.Clear(highlightOwner);marked=focus;
  if(marked){
   parts.Clear();
   foreach(var r in marked.GetComponentsInChildren<MeshRenderer>())if(r.enabled&&r.GetComponent<TMPro.TextMeshPro>()==null)parts.Add(r);
   if(parts.Count>0)Highlights.SetParts(highlightOwner,parts,HighlightKind.Normal);
  }
 }
 static void PilotHelp(){
  if(MenuUp||GameInput.Blocked)return;
  if(inSeat){
   float x=Screen.width-237;
   if(!hideKeys)GUI.Box(new Rect(x,Screen.height-252,226,228),"УПРАВЛЕНИЕ   /   F10");
   if(!hideKeys){
    string[] lines={"[   ]     Закрылки  − / +",";   '     Щитки  − / +","−   =     Триммер  − / +","\\        Сброс триммера","F5       Автощитки","F6       Посадочные фары","F7       Ремни","F8       Связь с салоном"};
    for(int i=0;i<lines.Length;i++)GUI.Label(new Rect(x+14,Screen.height-226+i*24,208,24),lines[i]);
   }else GUI.Box(new Rect(x,Screen.height-50,226,26),"F10   Показать клавиши");
  }
  if(focus && !string.IsNullOrEmpty(hintText)){
   float x=Screen.width*.5f,y=Screen.height*.5f+44;
   GUI.Box(new Rect(x-178,y,356,38),"");
   GUI.Label(new Rect(x-164,y+7,332,28),"[ "+GameInput.Label("Interact")+" ]    "+hintText);
  }
 }
 static void Shortcuts(){
  var k=Keyboard.current;
  if(!AtControls(PlayerNet.Local)||MenuUp||GameInput.Blocked||k==null||Time.timeScale<=0)return;
  if(k.f10Key.wasPressedThisFrame)hideKeys=!hideKeys;
  if(k.leftBracketKey.wasPressedThisFrame)Request(11);
  if(k.rightBracketKey.wasPressedThisFrame)Request(4);
  if(k.semicolonKey.wasPressedThisFrame)Request(12);
  if(k.quoteKey.wasPressedThisFrame)Request(5);
  if(k.minusKey.wasPressedThisFrame)Request(26);
  if(k.equalsKey.wasPressedThisFrame)Request(28);
  if(k.backslashKey.wasPressedThisFrame)Request(27);
  if(k.f5Key.wasPressedThisFrame&&linked)Request(25);
  if(k.f6Key.wasPressedThisFrame)Request(23);
  if(k.f7Key.wasPressedThisFrame)Request(13);
  if(k.f8Key.wasPressedThisFrame)Request(6);
 }
 static bool EnabledLamp(int i){return (lights&(1<<i))!=0;}
 public static float Boost(float value,int slot){return EnabledLamp(slot<2?slot:slot<4?2:3)?value:0;}
 public static float SwitchLight(float value,Light l){
  if(!outside||!l)return value;
  int i=l==outside.beaconLight||l==outside.beaconBellyLight?0:l==outside.navLeftLight||l==outside.navRightLight?2:l==outside.landingLeftLight||l==outside.landingRightLight?3:1;
  return EnabledLamp(i)?value:0;
 }
 static Color metal=new Color(.065f,.092f,.117f),goldInk=new Color(1,.74f,.34f);
 static void LabelAt(Transform par,string text,float x,float y,float width,float height){
  var label=Mark(par,text,width,height);
  label.transform.localPosition=new Vector3(x,y,-.012f);
  label.color=goldInk;
 }
 static void MoveControl(Transform model,Transform basePlate,float x,float y,string text,float size){
  var original=model.GetComponent<Interactable>();if(original)original.range=Mathf.Max(original.range,3.2f);
  model.position=basePlate.TransformPoint(new Vector3(x,y,-.015f));
  model.rotation=basePlate.rotation*Quaternion.Euler(0,180,0);
  LabelAt(basePlate,text,x,y+.056f,size,.014f);
 }
 static void Conceal(){
  // Check respawned books independently of the holder, including checkpoint restores.
  foreach(var book in Object.FindObjectsByType<FlightManualItem>(FindObjectsSortMode.None)){
   if(book.IsHeld)continue;
   if(book.InSocket && book.Socket && book.Socket.name=="ManualSocket_R"){
    if(Mirror.NetworkServer.active)book.Socket.ServerConsume();
    else foreach(var r in book.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   }
  }
  foreach(var phone in UnityEngine.Object.FindObjectsByType<PAHandset>(FindObjectsSortMode.None)){
   phone.enabled=false;
   foreach(var r in phone.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   foreach(var c in phone.GetComponentsInChildren<Collider>(true))c.enabled=false;
  }

 }
 static void Arrange(){
  housing=Node(deck.parent,"Каркас потолка",Vector3.zero);
  housing.position=new Vector3(0,4.49f,16.06f);housing.rotation=deck.rotation;housing.localScale=deck.localScale/2.18f;
  foreach(int side in new[]{-1,1}){
   var par=side>0?deck:upper;
   Box(par,new Vector3(0,-.095f,.045f),new Vector3(.36f,.345f,.081f),metal);
   Box(par,new Vector3(0,-.15f,.026f),new Vector3(.356f,.181f,.064f),metal);
   for(int a=-1;a<=1;a+=2)Box(par,new Vector3(.173f*a,-.14f,-.01f),new Vector3(.004f,.17f,.005f),Color.gray);
   Ledge(side);
   var filler=Box(housing,Vector3.zero,new Vector3(.24f,.37f,.91f),metal);
   filler.rotation=Quaternion.identity;filler.position=new Vector3(side*.333f,2.477f,16.145f);
  }
  Fit11();
  MoveManuals();MountHorn();
  foreach(var obj in UnityEngine.Object.FindObjectsByType<PlaneExteriorLights>(FindObjectsSortMode.None))outside=obj;
  foreach(var sw in UnityEngine.Object.FindObjectsByType<CockpitSwitches>(FindObjectsSortMode.None)){
   int id=(int)sw.kind;
   sw.range=Mathf.Max(sw.range,3.15f);
   if(id>=2&&id<=5)MoveControl(sw.transform,deck,(id-3.5f)*.082f,-.148f,"МАСТЕР "+(id-1),.081f);
   else MoveControl(sw.transform,upper,id==0?-.132f:-.057f,-.233f,id==0?"ЩЁТКИ":"СВЕТ",.074f);
  }
  foreach(var key in UnityEngine.Object.FindObjectsByType<IgnitionKey>(FindObjectsSortMode.None))
   if(key.name=="IgnitionSwitch")MoveControl(key.transform,upper,.125f,-.233f,"ЗАПУСК",.084f);
  var front=Node(housing,"Автопилот",Vector3.zero);
  front.position=new Vector3(-.507f,3.676f,16.625f);front.rotation=Quaternion.identity;
  Box(front,Vector3.zero,new Vector3(.416f,.157f,.094f),metal);
  autopilotInfo=Mark(front,"АП",.238f,.042f);
  autopilotInfo.transform.localPosition=new Vector3(-.066f,0,-.049f);
  foreach(var ctrl in UnityEngine.Object.FindObjectsByType<CockpitControl>(FindObjectsSortMode.None)){
   if(ctrl.name=="ApButton"){
    apTarget=ctrl;
    ctrl.transform.position=front.TransformPoint(new Vector3(.128f,0,-.053f));
    ctrl.transform.rotation=Quaternion.Euler(0,180,0);ctrl.range=3.2f;
    foreach(var r in ctrl.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
    var aim=ctrl.GetComponent<BoxCollider>();
    if(aim){aim.center=new Vector3(0,0,.03f);aim.size=new Vector3(.135f,.16f,.12f);}
   }
   if(ctrl.name=="BeltButton")MoveControl(ctrl.transform,upper,.033f,-.233f,"РЕМНИ",.083f);
  }
  StockPanel(front);
  if(panel.buttons!=null)foreach(var b in panel.buttons)if(b!=null && b.t && (b.t.name=="ApButton"||b.t.name=="BeltButton"))b.restPos=b.t.localPosition;
  Debug.Log("[CrewOps] overhead controls mounted");
 }
 static void FlightDeck(Transform view,bool accessible){
  if(!upper||!deck)return;
  if(!housing||housing.parent!=deck.parent)Arrange();
  if(Time.unscaledTime>=nextClean){nextClean=Time.unscaledTime+1;Conceal();}
  if(auto16!=null){
   auto16.Show(aircraft.ApEngaged);
   var interactor=PlayerNet.Local.Interactor;
   if(accessible && apTarget){
    var aim=apTarget.GetComponent<BoxCollider>();
    RaycastHit apHit;
    bool targeted=interactor && object.ReferenceEquals(interactor.Target,apTarget);
    if(targeted || (aim && aim.Raycast(new Ray(view.position,view.forward),out apHit,apTarget.range)))
     Hint(auto16.root,aircraft.ApEngaged?"Выключить автопилот":"Включить автопилот");
   }
  }
  if(lock16!=null)lock16.Show(locked);
  if(call16)call16.localPosition=new Vector3(-.104f,-.012f,PublicAddress.IsHolder(PlayerNet.Local.netId)?-.014f:-.021f);
  if(autopilotInfo){autopilotInfo.text=aircraft.ApEngaged?"АП  ВКЛ":"АП  ВЫКЛ";autopilotInfo.color=aircraft.ApEngaged?Color.green:goldInk;}
  var hit=Aim(upper,view,-.046f);
  for(int i=0;i<5;i++){
   bool on=EnabledLamp(i);
   var sw=lamps16[i];if(sw==null)continue;
   sw.Show(on);
   if(accessible&&!MenuUp&&Mathf.Abs(hit.x-(i-2)*.067f)<.032f&&Mathf.Abs(hit.y+.121f)<.032f){
    Hint(sw.root,lampTips[i]+(on?" • выключить":" • включить"));
    if(GameInput.InteractDown)Request((byte)(20+i));
   }
  }
  Update11(view,accessible);
 }
}


