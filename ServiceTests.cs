using System;
class ServiceTests {
 static void Expect(bool x){if(!x)throw new Exception();}
 static void Main(){
  var s=new Turnaround();s.Flush();Expect(s.water==62&&s.waste==40);
  for(byte i=1;i<=3;i++){s.work=i;for(int j=0;j<800;j++)s.Step(.02f,true,false,false,false,false);Expect(s.work==0);}
  Expect(s.water==100&&s.waste==0&&s.hyd==100&&s.GearTime(6)==6);
  s.work=2;s.Step(.1f,false,true,true,true,true);Expect(s.work==0&&s.hyd==94&&s.water<100&&s.waste>0);
  for(int j=0;j<30;j++)s.Step(.1f,false,true,false,true,true);
  Expect(s.hyd==0&&s.GearTime(6)>6);
  Expect(s.Authority==.25f && s.ActuatorSpeed==.4f);
  s.UpdateFlaps(3,1);s.spoiler=2;s.MoveSpoilers(1);
  Expect(Math.Abs(s.flap-.4f)<.001 && Math.Abs(s.brake-.4f)<.001);
  s.hyd=25;Expect(s.Authority==.625f);
  s.hyd=50;Expect(s.Authority==1 && s.ActuatorSpeed==1);
  s.water=0;s.waste=98;Expect(!s.HasWater && s.CanFlush);
  s.Flush();Expect(!s.CanFlush);s.water=5;s.Flush();Expect(s.water==5);
  s.work=2;s.Step(1,true,false,false,false,false);Expect(s.CanFlush);
  s=new Turnaround();
  foreach(byte b in new byte[]{1,2,0}){s.spoiler=b;for(int j=0;j<60;j++)s.Step(.02f,false,true,false,false,false);Expect(s.brake==b*.5f&&Math.Abs(s.Drag(1)-(1+b*1.7f))<.001);}
  s.UpdateFlaps(3,1);Expect(Math.Abs(s.Drag(1)-1.23f)<.001);
  s.UpdateFlaps(3,2);Expect(Math.Abs(s.Drag(1)-1.94f)<.001);
  s.UpdateFlaps(6,0);Expect(s.Drag(1)==1);
  Console.WriteLine("Service and drag OK");
 }
}
