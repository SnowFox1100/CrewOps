using System;
using MaydayCrew;
class Tests {
 static void Check(bool ok){if(!ok) throw new Exception();}
 static void Reject(Action a){try{a();}catch(ArgumentOutOfRangeException){return;} throw new Exception();}
 static void Main(){
  var p=new Flight(Mission.Passenger,16,180,0);
  var c=new Flight(Mission.Cargo,1,0,12);
  var m=new Flight(Mission.Combi,6,90,6);
  Reject(()=>new Flight(Mission.Cargo,17,0,1));
  Reject(()=>new Flight(Mission.Passenger,1,181,0));
  Reject(()=>new Flight(Mission.Cargo,1,1,1));
  Reject(()=>new Flight(Mission.Combi,4,91,6));
  p.Tick(1,1,45,false);
  Check(p.Discomfort==0 && p.Thrust>0 && p.Thrust<1);
  for(int i=0;i<60;i++) c.Tick(1.0/60,1,-45,true);
  Check(Math.Abs(p.Thrust-c.Thrust)<1e-8 && Math.Abs(c.Damage-5)<1e-8);
  for(int i=0;i<7;i++) m.SecureOne();
  m.Tick(1,1,45,true);
  Check(m.Loose==0 && m.Damage==0 && m.Discomfort==3 && m.RollResponse<1);
  Console.WriteLine("OK");
 }
}
