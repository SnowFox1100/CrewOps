using System;
class DeckTests {
 static void Check(bool ok){if(!ok)throw new Exception("Deck rules");}
 static void Main(){
  foreach(float sign in new[]{-1f,1f}){
   Check(!DeckRules.Banked(sign*15));Check(DeckRules.Banked(sign*15.01f));
   Check(DeckRules.Banked(sign*90));Check(DeckRules.Banked(sign*180));
  }
  Check(!DeckRules.Banked(0)&&!DeckRules.Banked(float.NaN));
  foreach(float roll in new[]{-180f,-30f,15.1f,45f,179f}){
   Check(!DeckRules.LevelView(true,true,roll));
   Check(!DeckRules.LevelView(false,false,roll));
   Check(DeckRules.LevelView(false,true,roll));
  }
  Check(!DeckRules.LevelView(false,true,15));
  Check(DeckRules.MusicInReach(2.6f)&&!DeckRules.MusicInReach(2.7f)&&!DeckRules.MusicInReach(20));
  float bottom=DeckRules.WheelY(-1.99f,-1.49f,.5f);
  Check(Math.Abs(bottom+1.99f)<.0001f);
  Check(Math.Abs(DeckRules.WheelY(-.99f,-1.49f,.5f)-bottom-.76f)<.0001f);
  float run=(3.29f-1.10f)*DeckRules.StairScale;
  Check(Math.Atan2(2.44f,run)*180/Math.PI<40);
  for(int j=0;j<=100;j++){
   float t=j/100f;
   Check(Math.Abs(DeckRules.StairsY(t)+DeckRules.Lift-DeckRules.StairScale*1.8f*t)<.0001f);
  }
  Check(DeckRules.Extension(0)==1);
  Check(Math.Abs(DeckRules.Extension(1)*1.77875f-2.44f)<.001f);
  Check(Math.Abs(DeckRules.StairsY(0)+.64f)<.001f);
  Check(Math.Abs(DeckRules.StairsY(1)-1.8f)<.001f);
  Check(DeckRules.DefaultLights==7);
  Check(DeckRules.CanReachDeck(true,false,0,0));
  Check(DeckRules.CanReachDeck(false,true,15.2f,3.55f));
  Check(!DeckRules.CanReachDeck(false,true,12,3.55f));
  Check(!DeckRules.CanReachDeck(false,false,15.2f,3.55f));
  Check(DeckRules.HoseHeld(true,42,42));
  Check(!DeckRules.HoseHeld(false,42,42));
  Check(!DeckRules.HoseHeld(true,42,43));
  Check(!DeckRules.HoseHeld(true,0,0));
  for(int i=-10;i<=10;i++){
   float trim=i*.02f;
   Check(Math.Abs(DeckRules.TrimValue(DeckRules.TrimCode(trim))-trim)<.00001f);
  }
  Console.WriteLine("Seated view, bank, wheel, stairs, music reach, lights, cockpit access, hose and trim OK");
 }
}
