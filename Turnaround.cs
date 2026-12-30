using System;
// Shared by the simulator patches in Install.cs and the CrewOps timers.
public static class FlightPace {
 public static float Duration=1, Faults=1, Requests=1, Events=1;
 public static float Distance=1;
 public static float Ticket(int tier) => Duration*(tier==3 ? 2.5f : tier==2 ? 1.5f : 1f);
 public static float Elapsed(float seconds) => seconds / Distance;
 public static float FaultInterval => Distance/Faults;
 public static float RequestInterval => Distance/Requests;
 public static float EventInterval => Distance/Events;
 public static float Rate => 1/Distance;
 public static float FaultRate => Faults/Distance;
 public static float RequestRate => Requests/Distance;
 public static float EventDelay => 1/Events;
 public static float EventRate => Events/Distance;

 // One character per completed or booked segment, in eighths of the stock distance.
 public static string Path="";
 public static float Segment(int index) => index>0 && index<=Path.Length ? (Path[index-1]-'A')/8f : 1f;
 public static void Book(int index,int tier){
  Distance=Ticket(tier);
  if(index<=0)return;
  Path=Path.PadRight(index-1,'I').Substring(0,index-1)+(char)('A'+(int)(Distance*8));
 }
 public static double RouteLength(double metres,int index) => metres*Segment(index);
}

public class Turnaround {
 public float water=62,waste=38,hyd=78,brake;
 public const float ReferenceKg=12000;
 public float massKg=ReferenceKg;
 public float MassRatio {get{return massKg/ReferenceKg;}}
 // Keep the packaging when moving individual servings into the trolley.
 public static float PackKg(float full,float unit,int capacity,int remaining){
  return Math.Max(0,full-unit*capacity)+unit*Math.Max(0,Math.Min(capacity,remaining));
 }
 public void Weigh(int passengers,int crew,float fuelLitres,float payloadKg,float equipmentKg){
  massKg=10000+80*(passengers+crew)+.8f*fuelLitres+water+waste+.3f*hyd+payloadKg+Math.Min(50,equipmentKg);
 }
 public float Acceleration(float normal){return normal/MassRatio;}
 // One independent failure roll per powered second and working lamp (5% per minute).
 public int brokenLamps;
 readonly float[] lampSeconds=new float[2];
 static readonly double bulbChance=1-Math.Pow(.95,1d/60);
 public bool LampBroken(int side){return (brokenLamps & (1<<side))!=0;}
 public void RunLamps(float dt,bool powered,Random rng,int enabled=3){
  if(!powered)return;
  for(int side=0;side<2;side++){
   if(LampBroken(side) || (enabled & (1<<side))==0)continue;
   lampSeconds[side]+=dt;
   if(lampSeconds[side]<1)continue;
   lampSeconds[side]-=1;
   if(rng.NextDouble()<bulbChance)brokenLamps|=1<<side;
  }
 }
 public void ReplaceLamp(int side){
  brokenLamps&=~(1<<side);
  lampSeconds[side]=0;
 }
 public byte mode,spoiler,work;
 public float GearTime(float normal){return normal*(1+Math.Max(0,50-hyd)/60);}
 public bool HasWater {get{return water>0;}}
 public bool CanFlush {get{return waste<100;}}
 public float Authority {get{return .25f+.75f*Math.Min(1,hyd/50);}}
 public float ActuatorSpeed {get{return .4f+.6f*Math.Min(1,hyd/50);}}
 public void MoveSpoilers(float dt){
  float step=dt*ActuatorSpeed;
  brake=Math.Max(brake-step,Math.Min(brake+step,spoiler*.5f));
 }
 public static float WheelBrake(float command){return command/1.5f;}
 // Actual travel: flaps 0..2, gear and spoilers 0..1. The game already applies speed squared.
 public float Drag(float flap,float gear){
  return 1+.32f*gear+.28f*flap+.42f*Math.Max(0,flap-1)+brake*(2.2f+1.2f*brake);
 }
 // Native stall speeds already account for flaps. Apply only the incremental lift change.
 static float FlapLift(float flap){return 1+.04f*flap;}
 public float Lift(float flap){return FlapLift(flap)*(1-.32f*brake);}
 // Reference marks use takeoff flaps at ReferenceKg. Spoilers affect the stall band only.
 public float SpeedMarkScale(float flap,float nativeStall,float takeoffStall){
  return nativeStall/takeoffStall*(float)Math.Sqrt(MassRatio*FlapLift(1)/FlapLift(flap));
 }
 public float StallSpeed(float clean,float flap){return clean/(float)Math.Sqrt(Lift(flap)/MassRatio);}
 public void Flush(){if(!CanFlush)return;waste=Math.Min(100,waste+2);}
 public void Step(float dt,bool parked,bool airborne,bool kettle,bool gear,bool flaps){
  if(!parked)work=0;
  if(airborne){
   float elapsed=FlightPace.Elapsed(dt);
   water=Math.Max(0,water-elapsed*.032f);
   waste=Math.Min(100,waste+elapsed*.026f);
  }
  if(kettle)water=Math.Max(0,water-dt*.14f);
  hyd=Math.Max(0,hyd-(gear?4:0)-(flaps?2:0));
  if(work==1){water=Math.Min(100,water+dt*6);if(water>=100)work=0;}
  if(work==2){waste=Math.Max(0,waste-dt*7);if(waste<=0)work=0;}
  if(work==3){hyd=Math.Min(100,hyd+dt*4);if(hyd>=100)work=0;}
  MoveSpoilers(dt);
 }
}
