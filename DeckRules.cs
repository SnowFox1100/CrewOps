using System;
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
