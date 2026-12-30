using System;
public sealed class FlightSafety {
 public const int Strobe=1, RunwayLights=2, Dazzle=4, StandStrobe=8, Belts=16, TaxiLights=32, Nav=64, Beacon=128, OffTakeoff=256, OffLanding=512;
 public const int Count=8;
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

 public int Step(float dt,int currentLeg,int lamps,bool runway,bool airborne,bool landing,bool stand,bool beltPhase,bool belts,bool taxi=false,bool liftoff=false,bool touchdown=false,bool onStrip=true,bool night=true,bool moving=false,bool running=false){
  if(currentLeg!=leg){
   // Arrival can advance the leg while the aircraft is still on the same stand.
   charged=stand ? charged & (Dazzle|StandStrobe) : 0;
   leg=currentLeg;
  }
  // A new apron visit can occur within the same leg.
  if(!stand)charged&=~(Dazzle|StandStrobe);
  int violations=0;
  if((runway||airborne) && (lamps&2)==0)violations|=Strobe;
  if((airborne||moving||taxi) && (lamps&4)==0)violations|=Nav;
  if(running && (lamps&1)==0)violations|=Beacon;
  if(night){
   if((runway||landing) && (lamps&24)!=24)violations|=RunwayLights;
   if(taxi && !runway && !airborne && (lamps&16)==0)violations|=TaxiLights;
   if(stand && (lamps&8)!=0)violations|=Dazzle;
  }
  if(stand && (lamps&2)!=0)violations|=StandStrobe;
  if((beltPhase||landing) && !belts)violations|=Belts;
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

public struct PilotAxes {
 float pitch,roll,yaw,throttle;
 public float Filter(float dt,bool ground,float power,ref float p,ref float r,ref float y){
  float blend=1-(float)Math.Exp(-Math.Max(0,dt)/.12f);
  pitch=ground?p:pitch+(p-pitch)*blend;
  roll=ground?r:roll+(r-roll)*blend;
  if(ground){
   float travel=Math.Max(0,dt)*(y==0 ? 2f : 1.25f);
   yaw+=Math.Max(-travel,Math.Min(travel,y-yaw));
  }else yaw+=(y-yaw)*blend;
  // Throttle is a rate. Stop integrating as soon as the key is released.
  if(ground || power==0)throttle=power;
  else {
   if(power*throttle<0)throttle=0;
   throttle+=(power-throttle)*blend;
  }
  p=pitch;r=roll;y=yaw;
  return throttle;
 }
}

public struct FocusZoom {
 bool held;
 int level;
 public int Magnification {get{return 1<<level;}}
 public bool Update(bool pressed,bool blocked,bool active,float scroll){
  bool toggle=pressed && !held;
  held=pressed;
  if(blocked)return false;
  if(toggle)active=!active;
  if(active)level=Math.Max(0,Math.Min(2,level+Math.Sign(scroll)));
  return active;
 }
 public float Scale(float scale,float fov){
  if(level==0)return scale;
  double half=Math.Max(20,Math.Min(130,fov))*Math.PI/360;
  return (float)(Math.Atan(Math.Tan(half*scale)/Magnification)/half);
 }
}

// The first nine pairs in the report are the paid weather schedule, in display order.
public static class FlightWeather {
 // Draw once per route, independently of the game's event RNG.
 public static int Variant(int seed,int leg,int from,int to) =>
  new Random(unchecked(seed ^ leg*73856093 ^ from*19349663 ^ to*83492791)).Next(3);

 public static void Profile(int variant,ref float speed,ref float cloud){
  if(variant==0){speed*=.55f;cloud*=.65f;}
  if(variant==2){speed=speed*1.1f+5;cloud+=.18f;}
  cloud=Math.Min(1f,cloud);
  speed=Math.Min(14f,speed);
 }
 public const int Wind=0, Bank=1, Front=2, Cells=3, Fog=4, Bolt=5, Turb=6, Ice=7, Tornado=8, Count=9;
 public static int Status(ulong report,int i) => (int)(report >> (2*i)) & 3;
 public static bool Yes(ulong report,int i) => Status(report,i)==3;
 public static int VisibleEvents(ulong report,int count){
  int visible=0;
  for(int i=0;i<count;i++)if(Yes(report,i))visible++;
  return visible;
 }
 public static string FlockFrequency(int count,bool ru){
  if(count<=0)return "";
  if(count==1)return ru?"редко":"rare";
  if(count==2)return ru?"мало":"few";
  if(count==3)return ru?"часто":"frequent";
  return ru?"много":"many";
 }
 public static ulong Plan(ulong report,Random rng,float severity,int activeFront,bool cells,bool icing){
  bool Allowed(int i) => Status(report,i)==2;
  bool Pick(int i,double chance) => Allowed(i) && rng.NextDouble()<chance;
  void Set(int i,bool yes){
   int shift=2*i;
   report=(report & ~(3UL<<shift)) | ((yes?3UL:1UL)<<shift);
  }
  // The game can hold only one front. Keep an existing one, including rain.
  int front=activeFront;
  if(front<0 && rng.NextDouble()<.25+.35*severity) front=rng.Next(3);
  for(int i=Wind;i<=Front;i++)Set(i,i==front && (activeFront>=0 || Allowed(i)));
  cells=cells || Yes(report,Front) || Pick(Cells,.08+.25*severity);
  Set(Cells,cells);
  Set(Fog,Pick(Fog,.10+.10*severity));
  Set(Bolt,cells && Pick(Bolt,.30+.35*severity));
  Set(Turb,Pick(Turb,(cells ? .55 : .18)+.30*severity));
  Set(Ice,icing || Pick(Ice,.08+.16*severity));
  Set(Tornado,!cells && Pick(Tornado,.04+.08*severity));
  return report;
 }
 static readonly int[] startAt={6,6,6,14,48,36,21,29,10};
 public static int Due(ulong report,int started,float seconds){
  // Separate the front, cell and strike so the crew gets a warning first.
  for(int i=0;i<Count;i++){
   if(!Yes(report,i) || (started & (1<<i))!=0)continue;
   if(seconds>=startAt[i])return i;
  }
  return -1;
 }
}

public static class DeckRules {
 // Low 32 bits hold sixteen two-bit event statuses. Each bird estimate occupies one byte.
 public static ulong WithFlocks(ulong events,byte count,byte min,byte max){
  return events | ((ulong)count<<32) | ((ulong)min<<40) | ((ulong)max<<48);
 }
 public static void ReadFlocks(ulong report,out int count,out int min,out int max){
  count=(int)((report>>32)&255);
  min=(int)((report>>40)&255);
  max=(int)((report>>48)&255);
 }
 // On a miss, report cloud cover instead of the actual conditions, or clear skies if cloudy.
 public static byte ForecastCode(int kind,int roll){
  return (byte)(1+(roll<5?(kind==1?0:1):kind));
 }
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
 public static byte StepLever(int stop,bool forward){
  return (byte)((stop+(forward?1:2))%3);
 }
 public static byte FlapCommand(int mode,int actual,int command){
  int stop=FlapStop(mode,actual);
  if(command==35)return (byte)(mode==0?stop+1:0);
  return (byte)(1+StepLever(stop,command==4));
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
 public static int LampIndex(byte command){
  if(command==38)return 5;
  return command>=20 && command<=24 ? command-20 : -1;
 }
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
 public static float StairsY(float progress){return (Floor+Lift)*progress-Lift;}
 public const float LeafLength=4.8f, SlideDrop=.018f, TipDepth=.048f;
 public static readonly float SlideLength=(float)((Floor+Lift-(SlideDrop+TipDepth)*Math.Cos(20.6*Math.PI/180))/Math.Sin(20.6*Math.PI/180)-LeafLength);
 public static float SlideStep(float phase,bool open,bool settled,float dt){
  if(!settled)return 0;
  return Math.Min(1f,Math.Max(0f,phase+Math.Max(0f,dt)*(open?1f/.95f:-1f/.7f)));
 }
}
