using System;
namespace MaydayCrew {
 public enum Mission { Passenger, Cargo, Combi }
 public sealed class Flight {
  public readonly Mission Route;
  public readonly int Crew, Seats, Pallets;
  public readonly double Load;
  public double Thrust {get; private set;}
  public double Damage {get; private set;}
  public double Discomfort {get; private set;}
  public int Loose {get; private set;}
  public Flight(Mission route,int crew,int passengers,int pallets) {
   if(crew<1 || crew>16 || !Enum.IsDefined(typeof(Mission),route)) throw new ArgumentOutOfRangeException();
   Route=route; Crew=crew;
   Seats=route==Mission.Passenger?180:route==Mission.Combi?90:0;
   int capacity=route==Mission.Cargo?12:route==Mission.Combi?6:0;
   if(passengers<0 || passengers>Seats || pallets<0 || pallets>capacity) throw new ArgumentOutOfRangeException();
   Pallets=Loose=pallets;
   Load=passengers/180.0+pallets/12.0;
   Occupied=passengers;
  }
  public readonly int Occupied;
  public void SecureOne(){ if(Loose>0) Loose--; }
  // Normalized game inputs. The host calls this once per simulation tick.
  public void Tick(double seconds,double lever,double bankDegrees,bool airborne) {
   if(!(seconds>0 && seconds<=1 && lever>=0 && lever<=1 && Math.Abs(bankDegrees)<=180))
    throw new ArgumentOutOfRangeException();
   Thrust+=(lever-Thrust)*(1-Math.Exp(-seconds/1.2));
   if(!airborne) return;
   double stress=Math.Min(1,Math.Max(0,(Math.Abs(bankDegrees)-25)/20))*seconds;
   if(Occupied>0) Discomfort=Math.Min(100,Discomfort+stress*3);
   if(Loose>0) Damage=Math.Min(100,Damage+stress*5*Loose/Pallets);
  }
  public double RollResponse {get {return 1/(1+0.35*Load);}}
  public double BonusFraction {get {return Math.Max(0,1-(Damage+Discomfort)/100);}}
 }
}
