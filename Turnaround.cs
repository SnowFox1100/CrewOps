using System;
public class Turnaround {
 public float water=62,waste=38,hyd=78,brake;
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
 public float flap;
 public void UpdateFlaps(float dt,int target){
  dt*=ActuatorSpeed;
  flap=Math.Max(flap-dt/3,Math.Min(flap+dt/3,Math.Min(2,Math.Max(0,target))));
 }
 // FlightSim also applies its own gear and flap coefficients and speed squared.
 public float Drag(float normal){return normal*(1+3.4f*brake+.23f*flap+.48f*Math.Max(0,flap-1));}
 public void Flush(){if(!CanFlush)return;waste=Math.Min(100,waste+2);}
 public void Step(float dt,bool parked,bool airborne,bool kettle,bool gear,bool flaps){
  if(!parked)work=0;
  if(airborne){water=Math.Max(0,water-dt*.032f);waste=Math.Min(100,waste+dt*.026f);}
  if(kettle)water=Math.Max(0,water-dt*.14f);
  hyd=Math.Max(0,hyd-(gear?4:0)-(flaps?2:0));
  if(work==1){water=Math.Min(100,water+dt*6);if(water>=100)work=0;}
  if(work==2){waste=Math.Max(0,waste-dt*7);if(waste<=0)work=0;}
  if(work==3){hyd=Math.Min(100,hyd+dt*4);if(hyd>=100)work=0;}
  MoveSpoilers(dt);
 }
}
