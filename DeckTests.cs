using System;
using W = FlightWeather;
class DeckTests {
 static void Check(bool ok){if(!ok)throw new Exception("Deck rules");}
 static void Main(){
  int variants=0;
  for(int leg=1;leg<=60;leg++){
   int variant=W.Variant(42,leg,1,2);
   Check(variant>=0 && variant<3 && variant==W.Variant(42,leg,1,2));
   variants|=1<<variant;
   float speed=8,cloud=.6f;
   W.Profile(variant,ref speed,ref cloud);
   Check(variant==0 ? speed<8 && cloud<.6f : variant==1 ? speed==8 && cloud==.6f : speed>8 && cloud>.6f);
   speed=18; cloud=.88f;
   W.Profile(variant,ref speed,ref cloud);
   Check(speed<=14 && cloud<=1);
  }
  Check(variants==7);
  for(int kind=0;kind<6;kind++){
   int misses=0;
   for(int roll=0;roll<100;roll++){
    byte report=DeckRules.ForecastCode(kind,roll);
    Check(report>=1 && report<=6);
    if(report!=kind+1)misses++;
   }
   Check(misses==5);
  }
  foreach(ulong events in new ulong[]{0,0x1B1B1B1B,0xFFFFFFFF}){
   ulong packed=DeckRules.WithFlocks(events,3,7,24);
   Check((packed&0xFFFFFFFF)==events);
   DeckRules.ReadFlocks(packed,out int flocks,out int low,out int high);
   Check(flocks==3 && low==7 && high==24);
   DeckRules.ReadFlocks(events,out flocks,out low,out high);
   Check(flocks==0 && low==0 && high==0);
  }
  Console.WriteLine("Forecast accuracy, event flags and flock ranges OK");
  Check(W.VisibleEvents(0xAAAAAA,12)==0 && W.VisibleEvents(0xFC0000,12)==3);
  Check(W.VisibleEvents(0,12)==0 && W.VisibleEvents(0x555555,12)==0);
  Check(W.VisibleEvents(0xE4E4E4,12)==3 && W.VisibleEvents(0xFFFFFF,12)==12);
  Check(W.VisibleEvents(DeckRules.WithFlocks(0,3,7,24),12)==0);
  string[] frequency={"","редко","мало","часто","много","много"};
  for(int i=0;i<frequency.Length;i++)Check(W.FlockFrequency(i,true)==frequency[i]);
  Check(W.FlockFrequency(255,false)=="many");
  Console.WriteLine("Forecast event filter and flock frequency OK");
  const ulong allowed=0x180C02AAAAAAUL,weatherMask=(1UL<<(2*W.Count))-1;
  int seen=0;
  for(int seed=0;seed<4096;seed++){
   int active=seed%5-1;
   bool cells=seed%7==0,ice=seed%13==0;
   ulong plan=W.Plan(allowed,new Random(seed),.6f,active,cells,ice);
   Check((plan&~weatherMask)==(allowed&~weatherMask));
   Check(!cells || W.Yes(plan,W.Cells));
   Check(!ice || W.Yes(plan,W.Ice));
   Check(!W.Yes(plan,W.Bolt) || W.Yes(plan,W.Cells));
   Check(!W.Yes(plan,W.Tornado) || !W.Yes(plan,W.Cells));
   int fronts=0,expected=0,started=0;
   for(int i=0;i<W.Count;i++){
    Check(((plan>>(2*i))&1)==1);
    if(W.Yes(plan,i)){
     expected|=1<<i;
     if(i<=W.Front)fronts++;
    }
   }
   Check(fronts<=1 && (active<0 || active>W.Front || W.Yes(plan,active)));
   for(int sec=0;sec<100;sec++){
    int next=W.Due(plan,started,sec);
    if(next<0)continue;
    Check(sec>=6 && (started&(1<<next))==0);
    started|=1<<next;
   }
   Check(started==expected);
   seen|=started;
  }
  Check(seen==(1<<W.Count)-1);
  Check(W.Due(W.Plan(0,new Random(1),1,-1,false,false),0,100)==-1);
  Console.WriteLine("4096 paid schedules, nine conditions, disabled events and preserved hints OK");
  var zoom=new FocusZoom();
  Check(zoom.Update(true,false,false,0) && zoom.Scale(.89f,70)==.89f);
  Check(zoom.Update(true,false,true,1) && zoom.Magnification==2);
  Check(zoom.Update(false,false,true,1) && zoom.Magnification==4);
  Check(Math.Abs(Math.Tan(.89*35*Math.PI/180)/Math.Tan(zoom.Scale(.89f,70)*35*Math.PI/180)-4)<.001);
  Check(zoom.Update(false,false,true,1) && zoom.Magnification==4);
  Check(!zoom.Update(true,false,true,0) && !zoom.Update(false,false,false,1));
  Check(!zoom.Update(true,true,false,0) && !zoom.Update(true,false,false,0));
  Check(!zoom.Update(false,false,false,0) && zoom.Update(true,false,false,-1) && zoom.Magnification==2);
  foreach(int hz in new[]{30,60,120}){
   var steering=new PilotAxes();
   float a=0,b=0,c=0;
   for(int i=1;i<=hz;i++){
    c=1;
    steering.Filter(1f/hz,true,0,ref a,ref b,ref c);
    Check(Math.Abs(c-Math.Min(1,1.25f*i/hz))<.00001);
   }
   c=-1;
   steering.Filter(.1f,true,0,ref a,ref b,ref c);
   Check(c>.87f && c<.88f);
  }
  var axes=new PilotAxes();
  float p=1,r=-1,y=1;
  float power=axes.Filter(.02f,false,1,ref p,ref r,ref y);
  Check(p>0 && p<.2f && r==-p && y==p && power==p);
  float first=p;
  p=r=y=0;
  Check(axes.Filter(.02f,false,0,ref p,ref r,ref y)==0 && p>0 && p<first);
  float slow=0,fast=0;
  foreach(int hz in new[]{30,120}){
   axes=new PilotAxes();
   for(int i=0;i<hz/2;i++){p=r=y=1;axes.Filter(1f/hz,false,1,ref p,ref r,ref y);}
   if(hz==30)slow=p;else fast=p;
  }
  Check(slow>.98f && Math.Abs(slow-fast)<.0001);
  Console.WriteLine("Focus toggle, zoom levels and smooth axes OK");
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
  foreach(bool dark in new[]{false,true}){
   fines.Reset();
   int Lights(float dt,int lamps,bool move,bool engine) =>
    fines.Step(dt,1,lamps,false,false,false,!move,false,true,night:dark,moving:move,running:engine);
   Check(Lights(30,0,false,false)==0 && fines.Warnings==0);
   Check(Lights(19,0,false,true)==0 && FlightSafety.Tenths(fines.Warnings,7)==10);
   Check(Lights(1,0,false,false)==0 && fines.Warnings==0);
   Check(Lights(12,0,true,true)==0 && FlightSafety.Tenths(fines.Warnings,6)==80);
   Check(Lights(8,4,true,true)==FlightSafety.Beacon);
   Check(Lights(19,1,true,true)==0 && Lights(1,1,true,true)==FlightSafety.Nav);
   Check(Lights(30,0,true,true)==0);
  }
  fines.Reset();
  Console.WriteLine("Independent navigation and beacon timers OK");
  Check(fines.Step(30,1,7,true,false,false,false,false,true,night:false)==0);
  Check(fines.Step(30,1,7,false,true,true,false,false,true,night:false)==0);
  Check(fines.Step(30,1,8,false,false,false,true,false,true,night:false)==0);
  Check(fines.Step(19,1,4,false,false,false,false,false,true,taxi:true,night:true)==0 && fines.Warnings!=0);
  Check(fines.Step(30,1,4,false,false,false,false,false,true,taxi:true,night:false)==0 && fines.Warnings==0);
  Check(fines.Step(19,1,4,false,false,false,false,false,true,taxi:true,night:true)==0);
  Check(fines.Step(1,1,4,false,false,false,false,false,true,taxi:true,night:true)==FlightSafety.TaxiLights);
  Check(fines.Step(20,1,0,true,false,false,false,true,false,night:false)==(FlightSafety.Strobe|FlightSafety.Belts));
  Check(fines.Step(20,1,10,false,false,false,true,false,true,night:false)==FlightSafety.StandStrobe);
  fines.Reset();
  Console.WriteLine("Daytime light exemptions and night timer restart OK");
  foreach(int lamps in new[]{6,14,22,30}){
   fines.Reset();
   int Approach(float dt,int lights) => fines.Step(dt,1,lights,false,true,true,false,false,true);
   Check(Approach(19,lamps)==0);
   Check(Approach(1,30)==0 && fines.Warnings==0);
   Check(Approach(19,lamps)==0);
   Check(fines.Step(1,1,lamps,true,false,false,false,false,true)==(lamps==30 ? 0 : FlightSafety.RunwayLights));
   Check(Approach(20,lamps)==0);
  }
  fines.Reset();
  int StandLights(float dt,int leg,int lamps) => fines.Step(dt,leg,lamps,false,false,false,true,false,true);
  Check(StandLights(19,1,10)==0 && StandLights(1,1,0)==0 && fines.Warnings==0);
  Check(StandLights(19,1,10)==0);
  Check(StandLights(1,1,10)==(FlightSafety.Dazzle|FlightSafety.StandStrobe));
  Check(StandLights(20,2,10)==0);
  fines.Reset();
  Check(fines.Step(19,1,0,true,false,false,false,false,true,moving:true,running:true)==0);
  Check(fines.Step(1,1,0,true,false,false,false,false,true,moving:true,running:true)==
    (FlightSafety.Strobe|FlightSafety.RunwayLights|FlightSafety.Nav|FlightSafety.Beacon));
  fines.Reset();
  Check(fines.Step(10,1,14,false,false,false,true,false,true,taxi:true,moving:true)==0);
  Check(fines.Step(10,1,14,false,false,false,true,false,true)==(FlightSafety.Dazzle|FlightSafety.StandStrobe));
  Check(fines.Step(20,1,14,false,false,false,true,false,true)==0);
  fines.Step(1,1,14,false,false,false,false,false,true);
  Check(fines.Step(20,1,14,false,false,false,true,false,true)==(FlightSafety.Dazzle|FlightSafety.StandStrobe));
  fines.Reset();
  Console.WriteLine("Approach, runway and stand light penalties OK");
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
   Check(fines.Step(4,1,missing,true,false,false,false,false,true,moving:true,running:true)==0);
   Check(fines.Step(1,1,31,true,false,false,false,false,true)==0 && fines.Warnings==0);
   Check(fines.Step(20,1,missing,true,false,false,false,false,true,moving:true,running:true)==(i==0?FlightSafety.Beacon:i==1?FlightSafety.Strobe:i==2?FlightSafety.Nav:FlightSafety.RunwayLights));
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
  Check(fines.Step(20,1,0,true,false,false,false,true,false)==(FlightSafety.Strobe|FlightSafety.RunwayLights|FlightSafety.Belts));
  Check(fines.Step(20,1,4,false,true,true,false,false,false)==0);
  Check(fines.Step(20,1,10,false,false,false,true,false,false)==(FlightSafety.Dazzle|FlightSafety.StandStrobe));
  Check(fines.Step(20,2,10,false,false,false,true,false,false)==0);
  Check(fines.Step(20,2,7,false,true,false,false,false,false)==0);
  Check(fines.Step(20,2,7,false,true,true,false,false,true)==FlightSafety.RunwayLights);
  fines.Reset();
  Check(fines.Step(20,2,0,false,true,false,false,false,true)==(FlightSafety.Strobe|FlightSafety.Nav));
  fines.Reset();
  Check(fines.Step(.02f,3,4,false,false,false,false,false,true,true)==0);
  Check(FlightSafety.Tenths(fines.Warnings,5)==200);
  Check(fines.Step(19,3,20,false,false,false,false,false,true,true)==0 && fines.Warnings==0);
  Check(fines.Step(20,3,4,false,false,false,false,false,true,true)==FlightSafety.TaxiLights);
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
  for(int id=0;id<=255;id++){
   int lamp=DeckRules.LampIndex((byte)id);
   if(id==38)Check(lamp==5);
   else if(id>=20 && id<=24)Check(lamp==id-20);
   else Check(lamp==-1);
  }
  for(int stop=0;stop<3;stop++){
   Check(DeckRules.StepLever(stop,true)==(stop+1)%3);
   Check(DeckRules.StepLever(stop,false)==(stop+2)%3);
  }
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
  Console.WriteLine("Seated view, bank, wheel, stairs, music reach, lights, cockpit access and hose OK");
 }
}
