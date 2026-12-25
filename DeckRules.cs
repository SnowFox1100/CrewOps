using System;
public sealed class FlightSafety {
 public const int Signals=1, RunwayLights=2, Dazzle=4, StandStrobe=8, Belts=16, TaxiLights=32, OffTakeoff=64, OffLanding=128;
 public const int Count=6;
 public const float Grace=20f;
 readonly float[] elapsed=new float[Count];
 public ulong Warnings {get;private set;}
 public static int Tenths(ulong warnings,int i){return (int)((warnings>>(8*i))&255);}
 public static bool AtStand(bool runway,bool guided,bool geometric,bool starting,bool brake,float speed){
  return !runway && (guided || geometric || (starting && brake && speed<.5f));
 }
 int charged,leg=-1;
 bool rolling,wasAirborne,approaching;
 float climbTime;

 public bool BeltPhase(float dt,bool runway,bool airborne,bool landing,float speed,bool power){
  if(airborne){
   if(!wasAirborne && (rolling || (speed>10 && !landing))) climbTime=Grace+5;
   approaching=landing;
   rolling=false;
  }else{
   climbTime=0;
   if(speed<=10) { rolling=false; approaching=false; }
   else if(runway && power && !approaching) rolling=true;
   else if(!power) rolling=false;
  }
  wasAirborne=airborne;
  bool required=rolling || approaching || climbTime>0;
  climbTime=Math.Max(0,climbTime-dt);
  return required;
 }

 // Preserve restraint enforcement. Only the complaint clock is suppressed.
 public static bool BeltRequired(bool ground,bool runway,bool parked,float speed,float agl,float target,bool gear,float vertical){
  if(ground)return runway || !parked || speed>1;
  return target==50 || target==55 || target==45 || agl<120 || (gear && vertical<-.5f);
 }

 public void Reset(){
  charged=0;leg=-1;Warnings=0;rolling=wasAirborne=approaching=false;climbTime=0;
  Array.Clear(elapsed,0,elapsed.Length);
 }

 public int Step(float dt,int currentLeg,int lamps,bool runway,bool airborne,bool landing,bool stand,bool beltPhase,bool belts,bool taxi=false,bool liftoff=false,bool touchdown=false,bool onStrip=true){
  if(currentLeg!=leg){
   // Arrival can advance the leg while the aircraft is still on the same stand.
   charged=stand ? charged & (Dazzle|StandStrobe) : 0;
   leg=currentLeg;
  }
  int violations=0;
  if((runway||airborne) && (lamps&7)!=7)violations|=Signals;
  if((runway||landing) && (lamps&24)!=24)violations|=RunwayLights;
  if(stand && (lamps&8)!=0)violations|=Dazzle;
  if(stand && (lamps&2)!=0)violations|=StandStrobe;
  if((beltPhase||landing) && !belts)violations|=Belts;
  if(taxi && !runway && !airborne && (lamps&16)==0)violations|=TaxiLights;
  int due=0;Warnings=0;
  if(!onStrip){
   if(liftoff)due|=OffTakeoff;
   if(touchdown)due|=OffLanding;
   due&=~charged;
  }
  for(int i=0;i<elapsed.Length;i++){
   int bit=1<<i;
   if((violations&bit)==0 || (charged&bit)!=0){elapsed[i]=0;continue;}
   elapsed[i]+=dt;
   if(elapsed[i]>=Grace)due|=bit;
   else if(elapsed[i]>0)Warnings|=(ulong)Math.Ceiling((Grace-elapsed[i])*10)<<(8*i);
  }
  charged|=due;
  return due;
 }
}

public static class DeckRules {
 public const int CodeLength=16;
 // PlaneFlight.ComputeTargetSpeed returns m/s and zero on the ground.
 public static string SpeedCue(bool ground,bool rollout,float groundSpeed,float throttle,
                               float target,float vertical,float rotate,float cruise,float approach,out float speed){
  if(ground){
   if(throttle<.65f && (rollout || groundSpeed>1)){
    speed=5;
    return "TAXI";
   }
   speed=rotate;
   return "TO";
  }
  speed=target>0?target:cruise;
  if(speed<=approach)return "FIN";
  if(speed<=50)return "CLB";
  if(speed<cruise)return "APP";
  if(vertical < -2){speed=55;return "DES";}
  if(vertical > 2){speed=50;return "CLB";}
  return "CRZ";
 }
 public static string NewCode(Random random){
  var digits=new char[CodeLength];
  for(int i=0;i<digits.Length;i++)digits[i]=(char)('0'+random.Next(10));
  return new string(digits);
 }
 public static bool CodeMatches(string code,string input){
  return code!=null&&code.Length==CodeLength&&code==input;
 }
 public static string KeyInput(string input,int key){
  if(key==9)return "";
  if(key<0||key>10||input.Length>=CodeLength)return input;
  return input+(key==10?"0":(key+1).ToString());
 }
 public static int DigitIndex(string input){return Math.Min(input.Length,CodeLength);}
 public static int FlapStop(int mode,int actual){
  return Math.Max(0,Math.Min(2,mode==0?actual:mode-1));
 }
 public static byte FlapCommand(int mode,int actual,int command){
  int stop=FlapStop(mode,actual);
  if(command==35)return (byte)(mode==0?stop+1:0);
  return (byte)(1+(stop+(command==4?1:2))%3);
 }
 public const float Lift=.64f;
 public const float Floor=1.8f;
 public const float StairScale=(Floor+Lift)/Floor;
 public const float MusicReach=2.65f;
 public const float NoseRadius=.38f;
 public static float WheelY(float oldY,float axle,float radius){
  return axle-radius+(oldY-axle+radius)*(NoseRadius/radius);
 }
 public static bool MusicInReach(float distance){return distance>=0 && distance<=MusicReach;}
 public static bool LevelView(bool seated,bool inside,float roll){return !seated && inside && Banked(roll);}
 public const byte DefaultLights=0;
 public static float ToggleEase(float t){
  t=Math.Min(1,Math.Max(0,t))-1;
  return 1+t*t*(2.2f*t+1.2f);
 }
 public static bool Banked(float roll){return Math.Abs(roll)>15f;}
 public static bool CanReachDeck(bool pilot,bool inside,float z,float y){
  return pilot || (inside && z>14.03f && y>2.2f && y<5.12f);
 }
 public static float CameraSpeed(float speed,float scroll){
  return (float)Math.Max(.25,Math.Min(60,speed*Math.Pow(1.25,Math.Sign(scroll))));
 }
 public static float SeatYaw(float original,bool pilot){return pilot?Math.Max(155f,original):original;}
 public static bool FridgeBlocked(bool opening,bool cockpitOpen){
  return opening && cockpitOpen;
 }
 public static byte KeyCommand(int engine,bool stop){return (byte)(31+engine+(stop?2:0));}
 public static int KeyEngine(byte command){return (command-31)%2;}
 public static bool KeyStop(byte command){return command>=33;}
 public static bool HoseHeld(bool held,uint holder,uint user){
  return held && holder!=0 && holder==user;
 }
 public static byte TrimCode(float trim){return (byte)Math.Max(0,Math.Min(20,10+(int)Math.Round(trim*50)));}
 public static float TrimValue(byte code){return (Math.Min(20,(int)code)-10)*.02f;}
 public static float StairsY(float progress){return (Floor+Lift)*progress-Lift;}
 public const float LeafLength=4.8f, SlideDrop=.018f, TipDepth=.048f;
 public static readonly float SlideLength=(float)((Floor+Lift-(SlideDrop+TipDepth)*Math.Cos(20.6*Math.PI/180))/Math.Sin(20.6*Math.PI/180)-LeafLength);
 public static float SlideStep(float phase,bool open,bool settled,float dt){
  if(!settled)return 0;
  return Math.Min(1f,Math.Max(0f,phase+Math.Max(0f,dt)*(open?1f/.95f:-1f/.7f)));
 }
}
