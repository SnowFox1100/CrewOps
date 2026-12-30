using System;
class ServiceTests {
 static void Expect(bool x){if(!x)throw new Exception();}
 sealed class LampRolls:Random {
  public int rolls;
  public override double NextDouble(){return ++rolls==2 || rolls==3 ? 0 : .9;}
 }
 static void Main(){
  FlightPace.Faults=.5f;
  FlightPace.Requests=2;
  FlightPace.Events=1.25f;
  foreach(float duration in new[]{.75f,1,1.25f,1.5f,1.75f,2}){
   FlightPace.Duration=duration;
   for(int tier=1;tier<=3;tier++){
    FlightPace.Book(tier,tier);
    float d=duration*(tier==1?1:tier==2?1.5f:2.5f);
    Expect(FlightPace.Distance==d && FlightPace.Segment(tier)==d);
    Expect(FlightPace.FaultInterval==2*d && FlightPace.RequestInterval==d/2);
    Expect(FlightPace.EventInterval==d/1.25f && FlightPace.EventRate==1.25f/d);
    Expect(FlightPace.Elapsed(100*d)==100);
   }
  }
  FlightPace.Duration=FlightPace.Faults=FlightPace.Requests=FlightPace.Events=1;
  FlightPace.Book(1,3);
  var cruise=new Turnaround();
  cruise.Step(100*FlightPace.Distance,false,true,false,false,false);
  Expect(Math.Abs(cruise.water-58.8f)<.001f && Math.Abs(cruise.waste-40.6f)<.001f);
  cruise.Step(10,false,false,true,false,false);
  Expect(Math.Abs(cruise.water-57.4f)<.001f);
  Console.WriteLine("Flight pace x"+FlightPace.Distance+" and unscaled service actions OK");
  FlightPace.Path="";
  FlightPace.Distance=1;
  var lamps=new Turnaround();
  var rolls=new LampRolls();
  lamps.RunLamps(1,false,rolls);
  lamps.RunLamps(1,true,rolls,0);
  Expect(rolls.rolls==0);
  var single=new Turnaround();
  var singleRolls=new LampRolls();
  single.RunLamps(1,true,singleRolls,2);
  single.RunLamps(1,true,singleRolls,2);
  Expect(single.brokenLamps==2 && singleRolls.rolls==2);
  for(int i=0;i<4;i++)lamps.RunLamps(.25f,true,rolls);
  Expect(rolls.rolls==2 && !lamps.LampBroken(0) && lamps.LampBroken(1));
  lamps.RunLamps(1,true,rolls);
  Expect(rolls.rolls==3 && lamps.brokenLamps==3);
  lamps.ReplaceLamp(1);
  Expect(lamps.brokenLamps==1);
  lamps.ReplaceLamp(0);
  Expect(lamps.brokenLamps==0);
  Console.WriteLine("Landing light wear, independent failures and replacement OK");
  Expect(Math.Abs(Turnaround.PackKg(2.2f,.5f,4,3)+.5f-2.2f)<.0001f);
  Expect(Math.Abs(Turnaround.PackKg(.8f,.25f,2,0)-.3f)<.0001f);
  var load=new Turnaround();
  load.water=load.waste=load.hyd=0;
  load.Weigh(0,0,0,0,0);
  Expect(load.massKg==10000 && load.Acceleration(3)>3 && load.StallSpeed(40,0)<40);
  load.Weigh(20,2,250,40,0);
  Expect(load.massKg==12000 && load.Acceleration(3)==3 && load.StallSpeed(40,0)==40);
  load.Weigh(32,2,250,40,100000);
  Expect(load.massKg==13010 && load.Acceleration(3)<3 && load.StallSpeed(40,0)>40);
  load.Weigh(32,2,150,40,50);
  Expect(load.massKg==12930);
  var marks=new Turnaround();
  Expect(marks.SpeedMarkScale(1,29,29)==1);
  float last=2;
  for(int step=0;step<=20;step++){
   float flap=step/10f, stall=32-3*flap;
   float scale=marks.SpeedMarkScale(flap,stall,29);
   Expect(scale<last && Math.Abs(scale-marks.StallSpeed(stall,flap)/marks.StallSpeed(29,1))<.0001f);
   last=scale;
  }
  marks.massKg=10000;
  Expect(marks.SpeedMarkScale(1,29,29)<1);
  marks.massKg=14000;
  float heavy=marks.SpeedMarkScale(1,29,29);
  Expect(heavy>1 && marks.SpeedMarkScale(0,32,29)*55<70);
  marks.brake=1;
  Expect(marks.SpeedMarkScale(1,29,29)==heavy);
  var s=new Turnaround();s.Flush();Expect(s.water==62&&s.waste==40);
  for(byte i=1;i<=3;i++){s.work=i;for(int j=0;j<800;j++)s.Step(.02f,true,false,false,false,false);Expect(s.work==0);}
  Expect(s.water==100&&s.waste==0&&s.hyd==100&&s.GearTime(6)==6);
  s.work=2;s.Step(.1f,false,true,true,true,true);Expect(s.work==0&&s.hyd==94&&s.water<100&&s.waste>0);
  for(int j=0;j<30;j++)s.Step(.1f,false,true,false,true,true);
  Expect(s.hyd==0&&s.GearTime(6)>6);
  Expect(s.Authority==.25f && s.ActuatorSpeed==.4f);
  s.spoiler=2;s.MoveSpoilers(1);
  Expect(Math.Abs(s.brake-.4f)<.001 && Math.Abs(Turnaround.WheelBrake(1)*s.Authority-1f/6)<.0001);
  s.hyd=25;Expect(s.Authority==.625f);
  s.hyd=50;Expect(s.Authority==1 && s.ActuatorSpeed==1);
  s.water=0;s.waste=98;Expect(!s.HasWater && s.CanFlush);
  s.Flush();Expect(!s.CanFlush);s.water=5;s.Flush();Expect(s.water==5);
  s.work=2;s.Step(1,true,false,false,false,false);Expect(s.CanFlush);
  s=new Turnaround();
  Expect(Math.Abs(Turnaround.WheelBrake(1)*s.Authority-2f/3)<.0001 && Turnaround.WheelBrake(0)==0);
  Expect(s.Drag(0,0)==1 && s.Lift(0)==1 && s.StallSpeed(40,0)==40);
  Expect(s.Drag(0,0)<s.Drag(0,.5f) && s.Drag(0,.5f)<s.Drag(0,1));
  Expect(s.Drag(1,0)>1 && s.Drag(2,0)>s.Drag(1,0) && s.StallSpeed(40,2)<40);
  float lastDrag=1,lastLift=1;
  foreach(byte b in new byte[]{1,2}){
   s.spoiler=b;
   for(int j=0;j<60;j++)s.Step(.02f,false,true,false,false,false);
   Expect(s.brake==b*.5f && s.Drag(0,0)>lastDrag && s.Lift(0)<lastLift);
   lastDrag=s.Drag(0,0);lastLift=s.Lift(0);
  }
  Expect(s.Lift(2)>0 && s.StallSpeed(40,2)>40);
  s.spoiler=0;s.MoveSpoilers(1);Expect(s.Drag(0,0)==1);
  Console.WriteLine("Service and drag OK");
 }
}
