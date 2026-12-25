using System;
class DeckTests {
 static void Check(bool ok){if(!ok)throw new Exception("Deck rules");}
 static void Main(){
  Check(FlightSafety.BeltRequired(true,true,true,0,0,0,true,0));
  Check(FlightSafety.BeltRequired(true,false,false,8,0,0,true,0));
  Check(FlightSafety.BeltRequired(false,false,false,55,250,50,false,3));
  Check(FlightSafety.BeltRequired(false,false,false,50,400,55,false,-1));
  Check(FlightSafety.BeltRequired(false,false,false,45,140,45,true,-1));
  Check(!FlightSafety.BeltRequired(false,false,false,70,600,70,false,0));
  Check(!FlightSafety.BeltRequired(true,false,true,0,0,0,true,0));
  Check(FlightSafety.AtStand(false,false,false,true,true,0));
  Check(FlightSafety.AtStand(false,true,false,false,false,0));
  Check(!FlightSafety.AtStand(true,true,true,true,true,0));
  Check(!FlightSafety.AtStand(false,false,false,false,true,0));
  var fines=new FlightSafety();
  // Short ground roll, then lift-off before the warning has expired.
  for(int n=0;n<21;n++){
   bool air=n>=2;
   bool required=fines.BeltPhase(1,!air,air,false,35,true);
   Check(required);
   Check(fines.Step(1,1,31,!air,air,false,false,required,false)==(n==19?FlightSafety.Belts:0));
  }
  fines.Reset();
  Check(!fines.BeltPhase(1,false,false,false,6,true));
  Check(fines.BeltPhase(1,true,false,false,22,true));
  Check(!fines.BeltPhase(1,true,false,false,18,false));
  Check(fines.BeltPhase(1,false,true,false,40,true));
  Check(fines.BeltPhase(24,false,true,false,40,true));
  Check(!fines.BeltPhase(1,false,true,false,60,true));
  Check(fines.BeltPhase(1,false,true,true,40,false));
  Check(fines.BeltPhase(1,true,false,false,22,false));
  Check(!fines.BeltPhase(1,false,false,false,7,false));
  for(int i=0;i<5;i++){
   fines.Reset();
   int missing=31^(1<<i);
   Check(fines.Step(4,1,missing,true,false,false,false,false,true)==0);
   Check(fines.Step(1,1,31,true,false,false,false,false,true)==0 && fines.Warnings==0);
   Check(fines.Step(20,1,missing,true,false,false,false,false,true)==(i<3?FlightSafety.Signals:FlightSafety.RunwayLights));
  }
  fines.Reset();
  Check(fines.Step(19,0,2,false,false,false,true,false,false)==0);
  Check(FlightSafety.Tenths(fines.Warnings,3)==10);
  Check(fines.Step(.5f,0,0,false,false,false,true,false,false)==0 && fines.Warnings==0);
  Check(fines.Step(19,0,2,false,false,false,true,false,false)==0);
  Check(fines.Step(1,0,10,false,false,false,true,false,false)==FlightSafety.StandStrobe);
  Check(FlightSafety.Tenths(fines.Warnings,2)==190 && FlightSafety.Tenths(fines.Warnings,3)==0);
  fines.Reset();
  Check(fines.Step(2,1,0,true,false,false,false,true,false)==0);
  Check(fines.Step(1,1,31,true,false,false,false,true,true)==0);
  Check(fines.Step(20,1,0,true,false,false,false,true,false)==(FlightSafety.Signals|FlightSafety.RunwayLights|FlightSafety.Belts));
  Check(fines.Step(20,1,0,false,true,true,false,false,false)==0);
  Check(fines.Step(20,1,10,false,false,false,true,false,false)==(FlightSafety.Dazzle|FlightSafety.StandStrobe));
  Check(fines.Step(20,2,10,false,false,false,true,false,false)==0);
  Check(fines.Step(20,2,7,false,true,false,false,false,false)==0);
  Check(fines.Step(20,2,7,false,true,true,false,false,true)==FlightSafety.RunwayLights);
  fines.Reset();
  Check(fines.Step(20,2,0,false,true,false,false,false,true)==FlightSafety.Signals);
  fines.Reset();
  Check(fines.Step(.02f,3,0,false,false,false,false,false,true,true)==0);
  Check(FlightSafety.Tenths(fines.Warnings,5)==200);
  Check(fines.Step(19,3,16,false,false,false,false,false,true,true)==0 && fines.Warnings==0);
  Check(fines.Step(20,3,0,false,false,false,false,false,true,true)==FlightSafety.TaxiLights);
  Check(fines.Step(.02f,3,0,true,false,false,false,false,true)==0);
  Check(FlightSafety.Tenths(fines.Warnings,0)==200 && FlightSafety.Tenths(fines.Warnings,1)==200);
  Check(fines.Step(.02f,3,31,false,true,false,false,false,true,false,true,false,false)==FlightSafety.OffTakeoff);
  Check(fines.Step(.02f,3,31,false,true,false,false,false,true,false,true,false,false)==0);
  Check(fines.Step(.02f,3,31,false,false,false,false,false,true,false,false,true,false)==FlightSafety.OffLanding);
  Check(fines.Step(.02f,4,31,false,true,false,false,false,true,false,true,false,true)==0);
  Check(fines.Step(.02f,4,31,true,false,false,false,false,true,false,false,true,true)==0);
  float v;
  Check(DeckRules.SpeedCue(true,false,0,0,0,0,38,70,45,out v)=="TO" && v==38);
  Check(DeckRules.SpeedCue(true,true,28,0,0,0,38,70,45,out v)=="TAXI" && v==5);
  Check(DeckRules.SpeedCue(true,true,28,1,0,0,38,70,45,out v)=="TO" && v==38);
  foreach(int target in new[]{45,50,55,70}){
   string cue=DeckRules.SpeedCue(false,false,0,0,target,0,38,70,45,out v);
   Check(v==target && cue==(target==45?"FIN":target==50?"CLB":target==55?"APP":"CRZ"));
  }
  Check(DeckRules.SpeedCue(false,false,0,0,70,-4,38,70,45,out v)=="DES" && v==55);
  Check(DeckRules.SpeedCue(false,false,0,0,70,4,38,70,45,out v)=="CLB" && v==50);
  var rng=new Random(24);
  string code=DeckRules.NewCode(rng),input="";
  Check(code.Length==16&&code!=DeckRules.NewCode(rng));
  foreach(char c in code)input=DeckRules.KeyInput(input,c=='0'?10:c-'1');
  Check(DeckRules.CodeMatches(code,input));
  Check(!DeckRules.CodeMatches(null,null)&&!DeckRules.CodeMatches(code,input.Substring(1)));
  Check(DeckRules.KeyInput(input,0)==input&&DeckRules.KeyInput(input,9)=="");
  Check(DeckRules.KeyInput("",10)=="0"&&DeckRules.DigitIndex("")==0);
  string wrong="";
  for(int i=0;i<16;i++){
   Check(DeckRules.DigitIndex(wrong)==i);
   char digit=i==7?(code[i]=='0'?'1':'0'):code[i];
   wrong=DeckRules.KeyInput(wrong,digit=='0'?10:digit-'1');
  }
  Check(DeckRules.DigitIndex(wrong)==16&&!DeckRules.CodeMatches(code,wrong));
  Check(DeckRules.DigitIndex(DeckRules.KeyInput(wrong,9))==0);
  Console.WriteLine("Keypad progression, wrong digit, confirmation and reset OK");
  for(int actual=0;actual<3;actual++){
   Check(DeckRules.FlapCommand(0,actual,35)==actual+1);
   Check(DeckRules.FlapCommand(actual+1,actual,35)==0);
   Check(DeckRules.FlapStop(0,actual)==actual);
   Check(DeckRules.FlapCommand(actual+1,0,4)==1+(actual+1)%3);
   Check(DeckRules.FlapCommand(actual+1,0,11)==1+(actual+2)%3);
  }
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
  Check(DeckRules.SlideStep(0,true,false,2)==0);
  float phase=DeckRules.SlideStep(0,true,true,.475f);
  Check(Math.Abs(phase-.5f)<.001f);
  Check(DeckRules.SlideStep(phase,false,true,.2f)<phase);
  Check(DeckRules.SlideStep(phase,true,true,1)==1);
  Check(DeckRules.SlideStep(1,false,true,.71f)==0);
  Check(DeckRules.SlideStep(1,true,false,.01f)==0);
  double slope=20.6*Math.PI/180;
  Check(DeckRules.SlideLength>1.8 && DeckRules.SlideLength<2);
  Check(Math.Abs((4.8+DeckRules.SlideLength)*Math.Sin(slope)+.066*Math.Cos(slope)-2.44)<.001);
  Console.WriteLine("Ramp sequencing, reversal and ground contact OK");
  Check(Math.Abs(DeckRules.StairsY(0)+.64f)<.001f);
  Check(Math.Abs(DeckRules.StairsY(1)-1.8f)<.001f);
  Check(DeckRules.FridgeBlocked(true,true));
  Check(!DeckRules.FridgeBlocked(true,false));
  Check(!DeckRules.FridgeBlocked(false,true));
  Check(DeckRules.SeatYaw(90,true)==155 && DeckRules.SeatYaw(90,false)==90);
  Check(DeckRules.SeatYaw(165,true)==165);
  for(int engine=0;engine<2;engine++)foreach(bool stop in new[]{true,false}){
   byte id=DeckRules.KeyCommand(engine,stop);
   Check(id>=31 && id<=34 && DeckRules.KeyEngine(id)==engine && DeckRules.KeyStop(id)==stop);
  }
  Console.WriteLine("Fridge interlock and individual engine commands OK");
  Check(DeckRules.CameraSpeed(4,120)==5 && DeckRules.CameraSpeed(5,-1)==4);
  Check(DeckRules.CameraSpeed(4,0)==4 && DeckRules.CameraSpeed(.25f,-120)==.25f && DeckRules.CameraSpeed(60,1)==60);
  Console.WriteLine("Free camera speed and limits OK");
  Check(DeckRules.DefaultLights==0);
  Check(Math.Abs(DeckRules.ToggleEase(0))<.0001f && DeckRules.ToggleEase(1)==1);
  Check(DeckRules.ToggleEase(.75f)>1 && DeckRules.ToggleEase(2)==1);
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
