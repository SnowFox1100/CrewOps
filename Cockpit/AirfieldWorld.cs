using System.Collections.Generic;
using Mayday;
using Mayday.World;
using UnityEngine;
using static Airfield;

public static partial class CrewOps
{
    static Vector3 TaxiPoint(float half,int side,int turn,int step)
    {
        float x,z;
        Airfield.Turn(half,side,turn,step,out x,out z);
        return new Vector3(x,0,z);
    }

    // Only the full-length departure uses the end link. Short departures
    // and arrivals retain the native centre connection and its guidance.
    public static int AirfieldDeparture(int sign,bool backtrack,float turnX,Vector3[] points,float[] distances)
    {
        if(!backtrack || points.Length<RouteCount || distances.Length<RouteCount)
            return StandPlan.TakeoffPath(sign,backtrack,turnX,points,distances);
        // LayRoute supplies a turnaround point 20 m inside the threshold.
        float half=Mathf.Abs(turnX)+20;
        int side=sign<0 ? 1 : -1;
        int n=0;
        points[n++]=StandPlan.ParkedNoseWheel;
        for(int turn=0;turn<3;turn++)
            for(int i=0;i<=Segments;i++)
                points[n++]=TaxiPoint(half,side,turn,i);
        points[n++]=new Vector3(side*(half-EndInset-Radius-10),0,Airfield.Runway);
        StandPlan.Measure(points,distances,n);
        return n;
    }

    // Both StandGuide and the steering assist cache the stock 11 point arrival.
    // Once the nose enters the parallel lane, move the straight and quarter turn
    // together, leaving the last point (the parking stop) fixed.
    public static bool ReturnViaTaxi(Vector3[] path,float[] distance,int count,Vector3 nose)
    {
        if(count!=11) return false;
        bool taxi=path[0].z==Taxi;
        if(taxi && nose.z>=Near) return StandPlan.ArrivalPath(nose.x<0 ? -1 : 1,path,distance)==count;
        if(taxi || nose.z<Airfield.Start || nose.z>Edge+3 || Mathf.Abs(nose.x)<Radius) return false;
        int side=nose.x<0 ? -1 : 1;
        path[0]=new Vector3(side*(Mathf.Abs(nose.x)+Radius),0,Taxi);
        for(int i=0;i<=Segments;i++) path[i+1]=TaxiPoint(0,side,0,Segments-i);
        StandPlan.Measure(path,distance,count);
        return true;
    }

    public static bool ArrivalGuide(bool arrival,int side,Vector3 nose)
    {
        bool changed=StandGuide.UsePath(arrival,side);
        if(!ReturnViaTaxi(StandGuide.PathLocal,StandGuide.PathS,StandGuide.PathCount,nose)) return changed;
        StandGuide.PathLength=StandGuide.PathS[StandGuide.PathCount-1];
        StandGuide.Version++;
        return true;
    }

    public static bool TaxiSurface(float x,float z,AirportDef def)
    {
        return Airfield.Paved(def.XB,x,z) || AirportPaving.IsApron(x,z);
    }

    public static bool RunwayFixture(float x,float z,AirportDef def)
    {
        return !Airfield.Paved(def.XB,x,z) && AirportPaving.EdgeLightStands(x,z);
    }

    // Clockwise from above on both ends. The same outline drives the
    // asphalt, perimeter markings and convex pavement collider.
    static Vector3[] TurnOutline(float half,int side)
    {
        float left=side>0 ? half-PadLength : -half, right=left+PadLength;
        return new[]{
            new Vector3(left,0,Far),new Vector3(left+Taper,0,Far+PadDepth),
            new Vector3(right-Taper,0,Far+PadDepth),new Vector3(right,0,Far)
        };
    }

    public static void TaxiColliders(GameObject pavement,AirportDef def,List<Mesh> meshes)
    {
        for(int i=0;i<4;i++)
        {
            var r=Piece(def.XB,i);
            var box=pavement.AddComponent<BoxCollider>();
            box.center=new Vector3((r.left+r.right)/2,-.5f,(r.low+r.high)/2);
            box.size=new Vector3(r.right-r.left,1,r.high-r.low);
        }
        for(int side=-1;side<=1;side+=2)
        {
            var p=TurnOutline(def.XB,side);
            var vertices=new Vector3[8];
            for(int i=0;i<4;i++){ vertices[i]=p[i]; vertices[i+4]=p[i]+Vector3.down; }
            var mesh=new Mesh {name="Runway turn pad"};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(new[]{0,1,2,0,2,3,4,6,5,4,7,6,0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0},0);
            mesh.RecalculateBounds();
            if(meshes!=null) meshes.Add(mesh);
            var collider=pavement.AddComponent<MeshCollider>();
            collider.convex=true;
            collider.sharedMesh=mesh;
        }
    }

    public static void TaxiPavement(AirportDef def,MeshBuilder mesh)
    {
        float half=def.XB, end=half-EndInset;
        float seed=GroundSurface.Seed01(def.seed);
        int start=mesh.VertexCount;
        for(int i=0;i<4;i++)
        {
            var r=Piece(half,i);
            mesh.FlatRect(r.left,r.low,r.right,r.high,0,WorldPalette.Asphalt);
        }
        for(int side=-1;side<=1;side+=2)
        {
            var p=TurnOutline(half,side);
            mesh.Quad(p[0],p[1],p[2],p[3],WorldPalette.Asphalt);
        }
        GroundSurface.Tag(mesh,start,GroundSurface.Code(2,seed));
        start=mesh.VertexCount;
        var yellow=WorldPalette.PaintYellow;
        mesh.FlatRect(-end+Radius,Taxi-.13f,end-Radius,Taxi+.13f,.021f,yellow);
        for(int side=-1;side<=1;side+=2)
        {
            var pad=TurnOutline(half,side);
            for(int j=0;j<3;j++) mesh.Strip(pad[j],pad[j+1],.32f,.016f,yellow);
            for(int turn=0;turn<3;turn++)
            {
                var last=TaxiPoint(half,side,turn,0);
                for(int i=1;i<=Segments;i++)
                {
                    var next=TaxiPoint(half,side,turn,i);
                    mesh.Strip(last,next,.26f,.021f,yellow);
                    last=next;
                }
            }
            float x=side*end;
            mesh.FlatRect(x-.13f,Taxi+Radius,x+.13f,Airfield.Runway-Radius,.021f,yellow);
            // Solid pair facing departing aircraft, dashed pair facing the runway.
            for(int row=0;row<4;row++)
            {
                float z=Near-6+row*.48f;
                if(row<2) mesh.FlatRect(x-11.5f,z,x+11.5f,z+.2f,.025f,yellow);
                else for(int j=-11;j<=10;j+=2)
                    mesh.FlatRect(x+j,z,x+j+1.25f,z+.2f,.025f,yellow);
            }
            float x0=side*22, x1=side*(end-LinkHalf-3);
            foreach(float z in new[]{Airfield.Start+.7f,Edge-.7f})
                mesh.FlatRect(Mathf.Min(x0,x1),z,Mathf.Max(x0,x1),z+.16f,.016f,yellow);
        }
        GroundSurface.Tag(mesh,start,GroundSurface.Code(5,seed));
    }

    public static void TaxiLamps(AirportDef def,List<Vector3> blue)
    {
        float end=def.XB-EndInset;
        // The old fan lights now border a continuous taxiway.
        blue.RemoveAll(p=>Airfield.Paved(def.XB,p.x,p.z));
        for(int side=-1;side<=1;side+=2)
        {
            for(float x=54;x<end-LinkHalf-5;x+=30)
            {
                blue.Add(new Vector3(side*x,0,Airfield.Start-1));
                blue.Add(new Vector3(side*x,0,Edge+1));
            }
            foreach(float x in new[]{-end,0f,end})
                blue.Add(new Vector3(x+side*(LinkHalf+1),0,93));
            blue.Add(new Vector3(side*(end+LinkHalf+1),0,Taxi));
        }
    }
}
