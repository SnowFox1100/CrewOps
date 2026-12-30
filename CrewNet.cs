using Mirror;
using Mayday;
using Mayday.Flight;
using UnityEngine;
using System.Collections.Generic;
public static partial class CrewOps {
 public struct Action10:NetworkMessage{public byte id;public string entry;}
 public struct State10:NetworkMessage{public float massKg;public ulong warnings,outlook;public byte forecast,day,water,waste,hyd,mode,speed,work;public byte latch,lamps,settings,reserved;public double music;public string code;}
 static HashSet<NetworkConnectionToClient> listeners=new HashSet<NetworkConnectionToClient>();
 static bool linked;
 static float refreshState,nextHello,lastState;
 static bool boundServer,boundClient;
 static void SyncCrew(){
  if(boundServer!=NetworkServer.active||boundClient!=NetworkClient.active)BindNetwork();
  if(NetworkServer.active)return;
  if(!NetworkClient.ready||!PlayerNet.Local){linked=false;nextHello=0;return;}
  float now=Time.unscaledTime;
  if(linked&&now-lastState<4)return;
  linked=false;
  if(now<nextHello)return;
  BindNetwork();
  nextHello=now+2;
  Request(0);
 }
 static void BindNetwork(){
  boundClient=NetworkClient.active;linked=boundServer=NetworkServer.active;nextHello=refreshState=0;
  listeners.Clear();
  Writer<Action10>.write=(w,v)=>{w.WriteByte(v.id);if(v.id==36)w.WriteString(v.entry);};
  Reader<Action10>.read=r=>{byte id=r.ReadByte();return new Action10{id=id,entry=id==36?r.ReadString():null};};
  Writer<State10>.write=(w,v)=>{w.WriteByte(v.water);w.WriteByte(v.waste);w.WriteByte(v.hyd);w.WriteByte(v.mode);w.WriteByte(v.speed);w.WriteByte(v.work);w.WriteByte(v.latch);w.WriteByte(v.lamps);w.WriteDouble(v.music);w.WriteByte(v.day);w.WriteByte(v.settings);w.WriteByte(10) /* reserved State10 byte */;w.WriteString(v.code);w.WriteULong(v.warnings);w.WriteByte(v.forecast);if(v.forecast!=0)w.WriteULong(v.outlook);w.WriteFloat(v.massKg);};
  Reader<State10>.read=r=>new State10{water=r.ReadByte(),waste=r.ReadByte(),hyd=r.ReadByte(),mode=r.ReadByte(),speed=r.ReadByte(),work=r.ReadByte(),latch=r.ReadByte(),lamps=r.ReadByte(),music=r.ReadDouble(),day=r.ReadByte(),settings=r.ReadByte(),reserved=r.ReadByte(),code=r.ReadString(),warnings=r.Remaining>=8?r.ReadULong():0,forecast=r.Remaining>0?r.ReadByte():(byte)0,outlook=r.Remaining>=8?r.ReadULong():0,massKg=r.Remaining>=4?r.ReadFloat():Turnaround.ReferenceKg};
  if(NetworkServer.active)NetworkServer.ReplaceHandler<Action10>((c,v)=>{
   if(!c.identity||!aircraft)return;
   listeners.Add(c);ApplyAction(c.identity.GetComponent<PlayerNet>(),v.id,v.entry);
  },true);
  if(NetworkClient.active)NetworkClient.ReplaceHandler<State10>(v=>{
   if(NetworkServer.active||v.mode>3||v.speed>2||v.work>3)return;
   if(seenDay!=v.day){seenDay=v.day;ResetLocalDeck();}
   remoteWarnings=v.warnings;forecast=v.forecast;outlook=v.outlook;
   svc.brokenLamps=(v.settings>>1)&3;
   armed=(v.settings&1)!=0;
   serviceOpen=(v.settings&8)!=0;
   lastState=Time.unscaledTime;linked=true;lights=v.lamps;locked=v.latch==1;started=v.music;SetDoorCode(v.code);
   svc.massKg=v.massKg;svc.water=v.water;svc.waste=v.waste;svc.hyd=v.hyd;svc.mode=v.mode;svc.spoiler=v.speed;svc.work=v.work;
  },true);
 }
 static void Request(byte id,string entry=null){
  if(NetworkServer.active)ApplyAction(PlayerNet.Local,id,entry);
  else if(NetworkClient.ready && PlayerNet.Local)NetworkClient.Send(new Action10{id=id,entry=entry});
 }
 // Only accepted actions broadcast. Gear, parking brake, seat belts and AP
 // already play their own cues in PlaneFlight.
 static void ControlSound(PlayerNet user,Transform source,string clip,bool on){
  float pitch=on?1.04f:.96f;
  if(clip=="switch_click")pitch*=UnityEngine.Random.Range(.92f,1.08f);
  Sfx.PlayAll(clip,source?source.position:user.EyePosition,clip=="switch_click"?1f:.8f,pitch);
 }
 static void ApplyAction(PlayerNet user,byte id,string entry){
  if(!user||!aircraft||(PlaneTelemetry.Crashed && (id<20 || id>22)))return;
  if(id==40 || id==41)ReplaceLandingLamp(user,id-40);
  else if(id==39)BuyForecast(user);
  else if(id==36)SubmitCode(user,entry);
  else if(id==37 && NearPorts(user)){
   serviceOpen=!serviceOpen;
   ControlSound(user,serviceHinge,"switch_click",serviceOpen);
   if(!serviceOpen){svc.work=0;technician=null;}
  }
  else if(id==8 && AtControls(user) && musicKey && DeckRules.MusicInReach(Vector3.Distance(user.EyePosition,musicKey.position))){
   started=started>0?0:System.Math.Max(.001,NetworkTime.time);
   ControlSound(user,musicKey,"button_press",started>0);
  }
  else if(id==9||id==10)DoorAction(user,id);
  else if(id>=1&&id<=3){
   if(!CanService(user))return;
   technician=user;
   svc.work=(byte)(svc.work==id?0:id);
   ControlSound(user,ports,"button_press",svc.work!=0);
  }else if(AtControls(user))DeckAction(user,id);
  refreshState=0;
 }
 static void DeckAction(PlayerNet user,byte id){
  if(id>=31&&id<=34)EngineKeyAction(user,id);
  if(id==25&&Avionics){
   armed=!armed;
   ControlSound(user,levers,"switch_click",armed);
  }
  int lamp=DeckRules.LampIndex(id);
  if(lamp>=0){
   lights^=(byte)(1<<lamp);
   var sw=lamp==5 ? deckSwitch : lightSwitches[lamp];
   ControlSound(user,sw==null?overhead:sw.root,"switch_click",EnabledLamp(lamp));
  }
  if(id==4||id==11||id==35)svc.mode=DeckRules.FlapCommand(svc.mode,aircraft.FlapSetting,id);
  if(id==35)ControlSound(user,levers,"switch_click",svc.mode==0);
  if(id==4||id==11||id==5||id==12)
   ControlSound(user,handles[id==4||id==11?0:1],"lever",id==4||id==5);
  if(id==5||id==12)svc.spoiler=DeckRules.StepLever(svc.spoiler,id==5);
  if(id==14||id==15)aircraft.ServerControl(id==14?CockpitControlId.GearLever:CockpitControlId.ParkBrake,user,false,user.EyePosition);
  if(id==13)aircraft.ServerSetSeatbelt(user,!PlaneTelemetry.SeatbeltSign,user.EyePosition);

  if(id==6 && PASystem.Instance){
   PAHandset best=null;float range=7;
   foreach(var phone in UnityEngine.Object.FindObjectsByType<PAHandset>(FindObjectsSortMode.None)){
    float d=Vector3.Distance(phone.transform.position,user.EyePosition);
    if(d<range){best=phone;range=d;}
   }
   if(best){
    ControlSound(user,callButton,"button_press",!PublicAddress.IsHolder(user.netId));
    PASystem.Instance.ServerToggle(user,best.station);
   }
  }
 }
 static void Broadcast(){
  if(cabin){
   bool open=cabin.IsOpen(Mayday.Systems.DoorId.Cockpit);
   if(open){locked=false;SetDoorCode(null);}
   else if(doorCode==null)SetDoorCode(DeckRules.NewCode(codeRandom));
  }
  if(Time.unscaledTime<refreshState)return;
  refreshState=Time.unscaledTime+.12f;
  listeners.RemoveWhere(c=>!c.isReady||!c.identity);
  CheckForecast();
  if(listeners.Count==0)return;
  var state=new State10{
   massKg=svc.massKg,forecast=forecast,outlook=outlook,
   warnings=safety.Warnings,code=doorCode,day=daySerial,
   settings=(byte)((armed?1:0)|(svc.brokenLamps<<1)|(serviceOpen?8:0)),
   water=(byte)Mathf.CeilToInt(svc.water),
   waste=(byte)svc.waste,hyd=(byte)svc.hyd,work=svc.work,lamps=lights,
   latch=(byte)(locked?1:0),music=started,mode=svc.mode,speed=svc.spoiler
  };
  foreach(var c in listeners)if(c.isReady&&c.identity)c.Send(state);
 }
}
