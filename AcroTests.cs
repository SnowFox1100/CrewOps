using System;
namespace Mayday.Flight {public class FlightSim{public float Pitch,Roll,PitchRate,RollRate,YawRate,Heading,Track,Speed=75;public bool OnGround;}}
class Test{
 static void Near(float actual,float expected){
  if(!(Math.Abs(actual-expected)<.001f))throw new Exception(actual+" expected "+expected);
 }
 static void CheckBank(float bank,float input,float vertical,float turn){
  var s=new Mayday.Flight.FlightSim{Roll=bank,Heading=140,Track=135,YawRate=2,RollRate=3};
  float pr=input*34,rr=0;
  CrewOps.FreeFlight(s,input,0,ref pr,ref rr);
  s.PitchRate=pr;
  s.Pitch=CrewOps.IntegratePitch(0,pr*.02f,s,.02f);
  Near(s.Pitch,vertical*.68f);
  Near(s.Heading,140+turn*.68f);
  Near(s.Track,135+turn*.68f);
  Near(CrewOps.SnapshotPitchRate(s),vertical*34);
  Near(CrewOps.SnapshotYawRate(s),2+turn*34);
  Near(CrewOps.SnapshotRollRate(s),3+(s.Roll-bank)/.02f);
  Near(s.PitchRate,pr);
  // An automatic step without a manual command must use stock integration.
  Near(CrewOps.IntegratePitch(0,1,s,.02f),1);
  Near(CrewOps.SnapshotYawRate(s),2);
  s.OnGround=true;
  CrewOps.FreeFlight(s,input,0,ref pr,ref rr);
  Near(CrewOps.IntegratePitch(0,1,s,.02f),1);
 }
 static void CheckWingAxis(float pitch,float bank){
  const double rad=Math.PI/180;
  var s=new Mayday.Flight.FlightSim{Pitch=pitch,Roll=bank,PitchRate=34};
  float pr=34,rr=0;
  for(int i=0;i<100;i++){
   CrewOps.FreeFlight(s,1,0,ref pr,ref rr);
   s.Pitch=CrewOps.IntegratePitch(s.Pitch,.68f,s,.02f);
   CrewOps.FreePath(s.Pitch,s,.02f);
  }
  // The right wing direction in world space stays fixed during pure pitch.
  double h=s.Heading*rad,p=s.Pitch*rad,r=s.Roll*rad;
  double x=Math.Cos(r),z=Math.Sin(p)*Math.Sin(r);
  Near((float)(x*Math.Cos(h)+z*Math.Sin(h)),(float)Math.Cos(bank*rad));
  Near((float)(Math.Cos(p)*Math.Sin(r)),(float)(Math.Cos(pitch*rad)*Math.Sin(bank*rad)));
  Near((float)(z*Math.Cos(h)-x*Math.Sin(h)),(float)(Math.Sin(pitch*rad)*Math.Sin(bank*rad)));
 }
 static void Main(){
 foreach(float p in new[]{-140f,-90f,12f,85f,90f,150f})
 foreach(float r in new[]{-90f,-35f,45f,115f})CheckWingAxis(p,r);
 foreach(float sign in new[]{-1f,1f}){
  CheckBank(0,sign,sign,0);
  CheckBank(-90,sign,0,-sign);
  CheckBank(90,sign,0,sign);
  CheckBank(180,sign,-sign,0);
  CheckBank(45,sign,.707107f*sign,.707107f*sign);
 }
 Console.WriteLine("Banked pitch and snapshot rates OK");
 foreach(float sign in new[]{-1f,1f})foreach(bool loop in new[]{true,false}){
  var s=new Mayday.Flight.FlightSim();float gamma=0,total=0;
  for(int i=0;i<2000&&Math.Abs(total)<360;i++){
   float p=loop?sign:0,r=loop?0:sign,pr=p*6,rr=r*40;
   CrewOps.FreeFlight(s,p,r,ref pr,ref rr);
   s.PitchRate=pr;s.Pitch=CrewOps.IntegratePitch(s.Pitch,pr*.02f,s,.02f);
   s.Roll=CrewOps.FreeRoll(s.Roll+rr*.02f,0,0);
   gamma=CrewOps.FreePath(gamma+pr*.02f,s,.02f);
   if(Math.Abs(s.Pitch-gamma)>12||Math.Abs(s.Pitch)>180||Math.Abs(s.Roll)>180)throw new Exception();
   total+=(loop?pr:rr)*.02f;
  }
  if(!(total*sign>=360))throw new Exception();
  Console.WriteLine((loop?"loop ":"roll ")+total);
 }
 }
}
