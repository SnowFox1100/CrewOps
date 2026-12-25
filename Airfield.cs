using System;

// Airport local metres. The stock graded strip spans Z=0..150.
public static class Airfield
{
    public const float Taxi=75, Runway=115, Near=Runway-15, Far=Runway+15;
    public const float Radius=17, HalfWidth=12, EndInset=36, LinkHalf=16;
    public const float Start=Taxi-HalfWidth, Edge=Taxi+HalfWidth;
    public const int Segments=8, RouteCount=1+3*(Segments+1)+1;

    public const float PadLength=90, PadDepth=18, Taper=12;
    public static bool TurnPad(float half,float x,float z)
    {
        float inset=half-Math.Abs(x), depth=z-Far;
        return depth>=0 && depth<=PadDepth &&
            Math.Min(inset,PadLength-inset)*PadDepth>=depth*Taper;
    }

    public struct Slab
    {
        public readonly float left,right,low,high;
        public Slab(float a,float b,float c,float d){left=a;low=b;right=c;high=d;}
        public bool Contains(float x,float z) => x>=left && x<=right && z>=low && z<=high;
    }

    public static Slab Piece(float half,int i)
    {
        float end=half-EndInset;
        if(i==0) return new Slab(-end-LinkHalf,Start,end+LinkHalf,Edge);
        float x=(i-2)*end;
        return new Slab(x-LinkHalf,Edge,x+LinkHalf,Near);
    }

    public static bool Paved(float half,float x,float z)
    {
        if(z>=Far) return TurnPad(half,x,z);
        if(z<Start || z>Near) return false;
        for(int i=0;i<4;i++) if(Piece(half,i).Contains(x,z))return true;
        return false;
    }

    // Three quarter turns: apron to taxiway, taxiway to link, link to runway.
    // Positive side means the exit on the positive X end of the field.
    public static void Turn(float half,int side,int turn,int step,out float x,out float z)
    {
        double angle=step*Math.PI/(2*Segments);
        float a=Radius*(float)Math.Sin(angle), b=Radius*(1-(float)Math.Cos(angle));
        float end=half-EndInset;
        x=side*(turn==0 ? b : turn==1 ? end-Radius+a : end-b);
        z=turn==0 ? Taxi-Radius+a : turn==1 ? Taxi+b : Runway-Radius+a;
    }
}
