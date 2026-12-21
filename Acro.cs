using System;
using Mayday.Flight;
using System.Runtime.CompilerServices;
public static partial class CrewOps {
 sealed class AttitudeStep {
  public bool Manual;
  public float PitchRate,HeadingRate,ExtraRollRate;
 }
 static readonly ConditionalWeakTable<FlightSim,AttitudeStep> attitudeSteps =
  new ConditionalWeakTable<FlightSim,AttitudeStep>();
 static AttitudeStep AttitudeFor(FlightSim s){
  AttitudeStep step;
  if(!attitudeSteps.TryGetValue(s,out step)){
   step=new AttitudeStep();
   attitudeSteps.Add(s,step);
  }
  return step;
 }
 static float Ramp(float v,float start,float width){
  float t=Math.Min(1,Math.Max(0,(Math.Abs(v)-start)/width));
  return t*t*(3-2*t);
 }
 public static void FreeFlight(FlightSim s,float pitch,float roll,ref float pr,ref float rr){
  AttitudeFor(s).Manual=!s.OnGround;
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
 // FlightMath.Attitude uses Euler(-pitch, heading, -roll). Rotate forward
 // towards aircraft up, keeping the wing axis fixed before applying A/D.
 public static float IntegratePitch(float pitch,float delta,FlightSim s,float dt){
  var step=AttitudeFor(s);
  bool manual=step.Manual;
  step.Manual=false;
  step.PitchRate=s.PitchRate;
  step.HeadingRate=step.ExtraRollRate=0;
  if(!manual || s.OnGround || dt<=0 || delta==0 || s.Roll==0)return pitch+delta;
  if(Math.Abs(s.Roll)==180){
   step.PitchRate=-s.PitchRate;
   return pitch-delta;
  }
  const double rad=Math.PI/180;
  double cp=Math.Cos(pitch*rad),sp=Math.Sin(pitch*rad);
  double cr=Math.Cos(s.Roll*rad),sr=Math.Sin(s.Roll*rad);
  double cd=Math.Cos(delta*rad),sd=Math.Sin(delta*rad);
  double x=sr*sd,y=sp*cd+cp*cr*sd,z=cp*cd-sp*cr*sd;
  // Choose the Euler representation nearest the old heading through loops.
  double side=z<0?-1:1;
  float yaw=(float)(Math.Atan2(side*x,side*z)/rad);
  float next=(float)(Math.Atan2(y,side*Math.Sqrt(x*x+z*z))/rad);
  float bank=(float)(Math.Atan2(side*sr*cp,side*(cr*cp*cd-sp*sd))/rad);
  step.PitchRate=FreeRoll(next-pitch,0,0)/dt;
  step.HeadingRate=yaw/dt;
  step.ExtraRollRate=FreeRoll(bank-s.Roll,0,0)/dt;
  s.Heading+=yaw;
  s.Track+=yaw;
  s.Roll=bank;
  return pitch+step.PitchRate*dt;
 }
 // Prediction uses world angles. Keep the simulation's filtered input rates intact.
 public static float SnapshotPitchRate(FlightSim s){
  AttitudeStep step;
  return !s.OnGround && attitudeSteps.TryGetValue(s,out step)?step.PitchRate:s.PitchRate;
 }
 public static float SnapshotYawRate(FlightSim s){
  AttitudeStep step;
  return s.YawRate+(!s.OnGround && attitudeSteps.TryGetValue(s,out step)?step.HeadingRate:0);
 }
 public static float SnapshotRollRate(FlightSim s){
  AttitudeStep step;
  return s.RollRate+(!s.OnGround && attitudeSteps.TryGetValue(s,out step)?step.ExtraRollRate:0);
 }
 public static float FreePitch(float angle,float lo,float hi){return angle;}
 public static float FreeRoll(float angle,float lo,float hi){
  return angle-360f*(float)Math.Floor((angle+180)/360);
 }
 public static float FreePath(float gamma,FlightSim s,float dt){
  // Carry the path through vertical. Normalize both angles together to preserve alpha.
  float mix=Ramp(s.Pitch,12,16);
  float lag=Math.Min(10,Math.Max(-10,SnapshotPitchRate(s)*.18f));
  float error=s.Pitch-lag-gamma;
  gamma+=mix*error*(1-(float)Math.Exp(-14*dt));
  float wrapped=FreeRoll(s.Pitch,0,0);
  gamma+=wrapped-s.Pitch;
  s.Pitch=wrapped;
  return gamma;
 }
}
