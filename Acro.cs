using System;
using Mayday.Flight;
public static partial class CrewOps {
 static float Ramp(float v,float start,float width){
  float t=Math.Min(1,Math.Max(0,(Math.Abs(v)-start)/width));
  return t*t*(3-2*t);
 }
 public static void FreeFlight(FlightSim s,float pitch,float roll,ref float pr,ref float rr){
  if(s.OnGround)return;
  float p=Ramp(s.Pitch,10,14),r=Ramp(s.Roll,35,25);
  float speed=Ramp(s.Speed,20,35);
  float pull=Ramp(pitch,.78f,.20f),bank=Ramp(roll,.78f,.20f);
  float pitchMix=Math.Max(p,Math.Max(bank*speed,r));
  float rollMix=Math.Max(r,Math.Max(p,bank*speed));
  // Retain stock response around level flight, then allow continuous rotation.
  float target=pitch*(10+24*pull)*(.42f+.58f*speed);
  pr+=(target-pr)*pitchMix;
  rr+=(roll*(38+50*bank)*(.45f+.55f*speed)-rr)*rollMix;
 }
 public static float FreePitch(float angle,float lo,float hi){return angle;}
 public static float FreeRoll(float angle,float lo,float hi){
  return angle-360f*(float)Math.Floor((angle+180)/360);
 }
 public static float FreePath(float gamma,FlightSim s,float dt){
  // Carry the path through vertical. Normalize both angles together to preserve alpha.
  float mix=Ramp(s.Pitch,12,16);
  float lag=Math.Min(10,Math.Max(-10,s.PitchRate*.18f));
  float error=s.Pitch-lag-gamma;
  gamma+=mix*error*(1-(float)Math.Exp(-14*dt));
  float wrapped=FreeRoll(s.Pitch,0,0);
  gamma+=wrapped-s.Pitch;
  s.Pitch=wrapped;
  return gamma;
 }
}
