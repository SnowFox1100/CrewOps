using UnityEngine;
using Mayday.Systems;

public static partial class CrewOps {
 static DoorSystem slideOwner;
 static RampSlide slide;

 // DoorSystem.AnimateRamp runs on each peer. Only defer closing while the shoe is out.
 public static bool SlideRamp(DoorSystem doors,bool open,float dt){
  try{
   if(slideOwner!=doors){
    if(slide!=null)slide.Dispose();
    slideOwner=doors;
    slide=new RampSlide();
   }
   bool down=doors.RampFraction>=.9999f && !doors.RampTravelling && !doors.RampSettling
             && Mathf.Abs(doors.RampAngleNow-doors.RampSwing)<.05f;
   if(slide==null || (!down && slide.phase==0))return false;
   return slide.Step(doors,open,down,dt);
  }catch(System.Exception e){
   Debug.LogException(e);
   var failed=slide;slide=null;
   if(failed!=null)failed.Dispose();
   return false;
  }
 }

 sealed class RampSlide {
  const float L=DeckRules.LeafLength;
  static readonly Quaternion deck=Quaternion.Euler(12.2f,0,0);
  Transform leaf,belt;
  MeshFilter main;
  Mesh original,plain,shoe;
  MeshRenderer source,skin;
  GameObject part;
  BoxCollider walk;
  Vector3[] points,visible;
  Vector3 beltScale,beltOrigin;
  readonly MaterialPropertyBlock paint=new MaterialPropertyBlock();
  public float phase;

  void Build(DoorSystem doors){
   foreach(var t in doors.transform.root.GetComponentsInChildren<Transform>(true))
    if(t.name=="Door_Ramp"){leaf=t;break;}
   if(!leaf)throw new System.Exception("CrewOps: Door_Ramp missing");
   main=leaf.GetComponent<MeshFilter>();
   source=leaf.GetComponent<MeshRenderer>();
   original=main.sharedMesh;
   if(!original.isReadable || original.vertexCount!=1579)
    throw new System.Exception("CrewOps: unexpected Door_Ramp mesh");

   // In this game build the end marking has its own vertices. Preserve all UVs,
   // vertex colours and normals on the moving part. Leave the stock collider alone.
   plain=Object.Instantiate(original);
   var colors=plain.colors32;
   for(int i=400;i<=458;i++)colors[i]=colors[399];
   plain.colors32=colors;
   shoe=Object.Instantiate(original);
   shoe.MarkDynamic();
   points=original.vertices;
   visible=new Vector3[points.Length];
   var inv=Quaternion.Inverse(deck);
   for(int i=0;i<points.Length;i++){
    var p=inv*points[i];
    // Fit the tapered rails inside the 3.2 m opening without changing rib spacing.
    float back=Mathf.Clamp(L+p.z,0,2.2f);
    float half=1.7f+back*(.405f-.047f*back);
    p.x*=1.585f/half;
    if(p.y<0)p.y*=.5f;
    points[i]=p;
   }
   var ids=original.triangles;
   int count=0;
   for(int i=0;i<ids.Length;i+=3){
    if(Mathf.Min(points[ids[i]].z,Mathf.Min(points[ids[i+1]].z,points[ids[i+2]].z))>=DeckRules.SlideLength-L)continue;
    for(int j=0;j<3;j++)ids[count++]=ids[i+j];
   }
   System.Array.Resize(ref ids,count);
   shoe.triangles=ids;
   part=new GameObject("CrewOps_RampSlide");
   part.SetActive(false);
   part.layer=leaf.gameObject.layer;
   part.transform.SetParent(leaf,false);
   part.AddComponent<MeshFilter>().sharedMesh=shoe;
   skin=part.AddComponent<MeshRenderer>();
   skin.sharedMaterials=source.sharedMaterials;
   var floor=new GameObject("WalkSurface");
   floor.layer=part.layer;
   floor.transform.SetParent(part.transform,false);
   floor.transform.localRotation=deck;
   walk=floor.AddComponent<BoxCollider>();
   var stock=leaf.GetComponent<Collider>();
   if(stock)walk.sharedMaterial=stock.sharedMaterial;
  }

  void Move(float travel){
   bool outNow=travel>.0001f;
   main.sharedMesh=outNow?plain:original;
   part.SetActive(outNow);
   if(!outNow)return;
   part.transform.localPosition=deck*new Vector3(0,-DeckRules.SlideDrop,-travel);
   // Clip the hidden length at the slot so the rails cannot poke through the door.
   float slot=travel-L;
   for(int i=0;i<points.Length;i++){
    var p=points[i];
    if(p.z>slot){p.z=slot;p.y=0;}
    visible[i]=deck*p;
   }
   shoe.vertices=visible;
   shoe.RecalculateBounds();
   walk.center=new Vector3(0,-.026f,-L+travel*.5f);
   walk.size=new Vector3(3.04f,.052f,travel);
  }

  void Belt(float travel){
   if(!belt){
    belt=leaf.Find("RampConveyor");
    if(!belt)return;
    beltScale=belt.localScale;
    beltOrigin=belt.localPosition;
   }
   // The stock belt owns its visual, collider, chevrons and both pickup anchors.
   // Keep BeltHigh at 0.25 m and move BeltLow from 4.40 m by exactly travel.
   float k=1+travel/(4.4f-.25f);
   belt.localScale=new Vector3(beltScale.x,beltScale.y,beltScale.z*k);
   belt.localPosition=beltOrigin+belt.localRotation*Vector3.forward*(.25f*beltScale.z*(1-k));
  }

  public bool Step(DoorSystem doors,bool open,bool down,float dt){
   float next=DeckRules.SlideStep(phase,open,down,dt);
   if(next==0 && phase==0)return false;
   if(!part)Build(doors);
   float travel=DeckRules.SlideLength*Smooth(next);
   if(phase!=next)Move(travel);
   if(phase!=next || !belt)Belt(travel);
   if(phase==0 && next>0){
    source.GetPropertyBlock(paint);
    skin.SetPropertyBlock(paint);
   }
   phase=next;
   return !open && phase>0;
  }
  public void Dispose(){
   if(belt)Belt(0);
   if(main && original)main.sharedMesh=original;
   if(part)Object.Destroy(part);
   if(plain)Object.Destroy(plain);
   if(shoe)Object.Destroy(shoe);
  }
 }
}
