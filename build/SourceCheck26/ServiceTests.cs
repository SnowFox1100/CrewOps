using System;
class ServiceTests {
 static void Expect(bool x){if(!x)throw new Exception();}
 static void Main(){
  var s=new Turnaround();s.Flush();Expect(s.water==60&&s.waste==40);
  for(byte i=1;i<=3;i++){s.work=i;for(int j=0;j<800;j++)s.Step(.02f,true,false,false,false,false);Expect(s.work==0);}
  Expect(s.water==100&&s.waste==0&&s.hyd==100&&s.GearTime(6)==6);
  s.work=2;s.Step(.1f,false,true,true,true,true);Expect(s.work==0&&s.hyd==94&&s.water<100&&s.waste>0);
  for(int j=0;j<30;j++)s.Step(.1f,false,true,false,true,true);
  Expect(s.hyd==0&&s.GearTime(6)>6);
  foreach(byte b in new byte[]{1,2,0}){s.spoiler=b;for(int j=0;j<60;j++)s.Step(.02f,false,true,false,false,false);Expect(s.brake==b*.5f&&Math.Abs(s.Drag(1)-(1+b*1.7f))<.001);}
  s.UpdateFlaps(3,1);Expect(Math.Abs(s.Drag(1)-1.23f)<.001);
  s.UpdateFlaps(3,2);Expect(Math.Abs(s.Drag(1)-1.94f)<.001);
  s.UpdateFlaps(6,0);Expect(s.Drag(1)==1);
  Console.WriteLine("Service and drag OK");
 }
}
