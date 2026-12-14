using System;
public static class DeckRules {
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
 public const byte DefaultLights=7;
 public static bool Banked(float roll){return Math.Abs(roll)>15f;}
 public static bool CanReachDeck(bool pilot,bool inside,float z,float y){
  return pilot || (inside && z>14.03f && y>2.2f && y<5.12f);
 }
 public static bool HoseHeld(bool held,uint holder,uint user){
  return held && holder!=0 && holder==user;
 }
 public static byte TrimCode(float trim){return (byte)Math.Max(0,Math.Min(20,10+(int)Math.Round(trim*50)));}
 public static float TrimValue(byte code){return (Math.Min(20,(int)code)-10)*.02f;}
 public static float StairsY(float progress){return (Floor+Lift)*progress-Lift;}
 // Lowest point of Door_Ramp measured relative to its hinge at full swing.
 public static float Extension(float amount){return 1+amount*((Floor+Lift)/1.77875f-1);}
}
