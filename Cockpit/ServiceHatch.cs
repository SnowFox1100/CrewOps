using UnityEngine;
using Mayday;

public static partial class CrewOps
{
    static Transform serviceHinge;
    static Renderer hatchWing;
    static readonly System.Collections.Generic.List<Renderer> hatchSkin = new System.Collections.Generic.List<Renderer>();

    static void SyncHatchPaint()
    {
        if (!hatchWing || !hatchWing.sharedMaterial) return;
        if (paintBlock == null) paintBlock = new MaterialPropertyBlock();
        hatchWing.GetPropertyBlock(paintBlock, 0);
        if (paintBlock.isEmpty) hatchWing.GetPropertyBlock(paintBlock);
        foreach (var part in hatchSkin)
        {
            if (!part) continue;
            if (part.sharedMaterial != hatchWing.sharedMaterial) part.sharedMaterial = hatchWing.sharedMaterial;
            part.SetPropertyBlock(paintBlock);
            part.SetPropertyBlock(paintBlock, 0);
        }
    }

    static bool serviceOpen;
    static float serviceAngle;
    const float HatchHalfHeight=.275f, HatchHalfWidth=.709f, HatchDepth=-.016f;
    // Sampled outer arc of Cowl_R at 37% scale, from hinge to latch.
    static readonly Vector2[] hatchArc={
        new Vector2(.275f,0),new Vector2(.192f,-.059f),new Vector2(.098f,-.098f),
        new Vector2(-.002f,-.111f),new Vector2(-.103f,-.098f),new Vector2(-.196f,-.059f),
        new Vector2(-.273f,0)
    };

    static void BuildServiceHatch()
    {
        serviceAngle = 0;
        serviceHinge = Node(ports, "Крышка обслуживания", new Vector3(0,-HatchHalfHeight,HatchDepth));
        var cover = Node(serviceHinge, "Створка", Vector3.zero);
        cover.localRotation = Quaternion.Euler(0,0,180);
        hatchSkin.Clear();
        hatchWing = null;
        Color shell = new Color(.67f,.71f,.73f);
        bool fitted=false;
        // The cowl runs along Z. Rotate its curved skin over the panel,
        // keeping only the mesh and paint, without engine interaction scripts.
        foreach (var rig in Object.FindObjectsByType<Mayday.Flight.ExteriorAnimator>(FindObjectsSortMode.None))
        {
            if (rig.flapR == null || !rig.flapR.t) continue;
            var wing = rig.flapR.t.parent.Find("Wing_R");
            if (wing) hatchWing = wing.GetComponent<Renderer>();
            var source = rig.flapR.t.parent.Find("Cowl_R");
            if (!source || !source.GetComponent<MeshFilter>() || !source.GetComponent<MeshRenderer>()) continue;
            var skin = StockMesh(source,cover);
            hatchSkin.Add(skin.GetComponent<Renderer>());
            skin.localPosition = Vector3.zero;
            skin.localRotation = Quaternion.LookRotation(Vector3.left,new Vector3(0,1,-1));
            skin.localScale = Vector3.one*.37f;
            fitted=true;
            break;
        }
        if(!fitted)
            for(int i=1;i<hatchArc.Length;i++){
                Vector2 a=hatchArc[i-1],b=hatchArc[i],mid=(a+b)*.5f;
                var strip=Box(cover,new Vector3(0,mid.x-HatchHalfHeight,mid.y),
                    new Vector3(2*HatchHalfWidth,(a-b).magnitude+.002f,.01f),shell);
                hatchSkin.Add(strip.GetComponent<Renderer>());
                strip.localRotation=Quaternion.Euler(Mathf.Atan2(a.y-b.y,a.x-b.x)*57.29578f,0,0);
            }
        for(int side=-1;side<=1;side+=2)
        {
            var pin=Box(ports,new Vector3(side*.45f,-HatchHalfHeight,HatchDepth),new Vector3(.036f,.104f,.036f),metal,PrimitiveType.Cylinder);
            pin.localRotation=Quaternion.Euler(0,0,90);
            ServiceCone(side,shell);
        }
        SyncHatchPaint();
    }

    // Both tapered ends run fore/aft into the wing root. Overlap the
    // fuselage at the tips so the fairing has no visible end caps.
    static void ServiceCone(int side,Color shell)
    {
        int steps=hatchArc.Length+2;
        var points=new Vector3[steps+2];
        var indices=new int[steps*6];
        for(int n=0;n<hatchArc.Length;n++)
            points[n]=new Vector3(side*HatchHalfWidth,hatchArc[n].x,HatchDepth+hatchArc[n].y);
        points[steps-2]=new Vector3(side*HatchHalfWidth,-HatchHalfHeight,.03f);
        points[steps-1]=new Vector3(side*HatchHalfWidth,HatchHalfHeight,.03f);
        points[steps]=new Vector3(side*1.72f,0,.044f);
        points[steps+1]=new Vector3(side*HatchHalfWidth,0,-.04f);
        for(int n=0;n<steps;n++)
        {
            int next=(n+1)%steps;
            indices[6*n]=indices[6*n+4]=side>0?next:n;
            indices[6*n+1]=indices[6*n+3]=side>0?n:next;
            indices[6*n+2]=steps;
            indices[6*n+5]=steps+1;
        }
        var mesh=new Mesh {name="Обтекатель люка",vertices=points,triangles=indices};
        // Wing_R uses UV2.x = 5 for the painted skin.
        var tint = new Vector2[points.Length];
        var colors = new Color32[points.Length];
        for (int i=0; i<points.Length; i++)
        {
            tint[i] = new Vector2(5,0);
            colors[i] = new Color32(255,255,255,210);
        }
        mesh.uv2 = tint;
        mesh.colors32 = colors;
        mesh.RecalculateNormals();
        var body=Box(ports,Vector3.zero,Vector3.one,shell);
        body.GetComponent<MeshFilter>().sharedMesh=mesh;
        hatchSkin.Add(body.GetComponent<Renderer>());
    }

    static bool UpdateServiceHatch(PlayerNet user,Transform view)
    {
        serviceAngle=Mathf.MoveTowards(serviceAngle,serviceOpen?112:0,Time.deltaTime*185);
        serviceHinge.localRotation=Quaternion.Euler(-serviceAngle,0,0);
        if (MenuUp || GameInput.Blocked || !NearPorts(user)) return false;
        var hit=Aim(ports,view,HatchDepth);
        bool onCover=Mathf.Abs(hit.x)<HatchHalfWidth && Mathf.Abs(hit.y)<HatchHalfHeight;
        bool onHinge=Mathf.Abs(hit.x)<HatchHalfWidth && Mathf.Abs(hit.y+HatchHalfHeight)<.045f;
        // The open cover can be seen from either face.
        var ray=new Ray(serviceHinge.InverseTransformPoint(view.position),serviceHinge.InverseTransformDirection(view.forward));
        float distance;
        bool onDoor=new Bounds(new Vector3(0,HatchHalfHeight,-.054f),new Vector3(2*HatchHalfWidth,2*HatchHalfHeight,.13f)).IntersectRay(ray,out distance);
        if ((!serviceOpen && onCover) || onHinge || onDoor)
        {
            Hint(serviceHinge,serviceOpen?Tr("Закрыть сервисный люк"):Tr("Открыть сервисный люк"));
            if(GameInput.InteractDown)Request(37);
            return false;
        }
        return serviceOpen && serviceAngle>=100;
    }
}
