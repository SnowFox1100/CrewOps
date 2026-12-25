using System;
using static Airfield;

class AirfieldTests
{
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Main()
    {
        Check(Near>Edge && Far+14<150 && Start>55,"graded strip");
        Check(RouteCount<=96,"route capacity");
        for(int length=1200;length<=1500;length++)
        {
            float half=length*.5f;
            Check(TurnPad(half,half-45,148) && TurnPad(half,-half+12,148),"turn pads");
            Check(!TurnPad(half,half-3,148) && !TurnPad(half,half-91,131),"taper");
            Check(!Paved(half,half,Taxi) && !Paved(half,0,Runway),"ends");
            for(int side=-1;side<=1;side+=2)
            {
                float end=side*(half-EndInset);
                for(float x=0;x<=Math.Abs(end);x+=1)
                    Check(Paved(half,side*x,Taxi),"taxi continuity");
                for(float z=Start;z<=Near;z+=.5f)
                {
                    Check(Paved(half,0,z) && Paved(half,end,z),"links");
                    if(z>Edge)Check(!Paved(half,end/2,z),"grass");
                }
                float px=0,pz=Taxi-Radius;
                for(int turn=0;turn<3;turn++)
                    for(int step=0;step<=Segments;step++)
                    {
                        float x,z;
                        Turn(half,side,turn,step,out x,out z);
                        for(int t=0;t<=100;t++)
                        {
                            float u=px+(x-px)*t/100, v=pz+(z-pz)*t/100;
                            Check((v<Start && Math.Abs(u)<=30) || Paved(half,u,v) ||
                                (v>=Near && v<=Far && Math.Abs(u)<half),"turn outside pavement");
                        }
                        Check(z>=pz,"reversed Z");
                        px=x;pz=z;
                    }
                Check(pz==Runway && Math.Abs(px-10*side-end)<80-EndInset,"line up");
            }
        }
        Console.WriteLine("Airport surfaces and both departure directions OK (1200-1500 m)");
    }
}
