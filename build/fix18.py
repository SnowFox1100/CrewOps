exec(open('build/edits17.py').read().split('for f in')[0])
edit('Ops.cs',('0.17','0.18'))
edit('DeckRules.cs',(' public const byte DefaultLights',''' public const float StairScale=(Floor+Lift)/Floor;
 public const float MusicReach=2.65f;
 public const float NoseRadius=.38f;
 public static bool LevelView(bool seated,bool inside,float roll){return !seated && inside && Banked(roll);}
 public const byte DefaultLights'''))
edit('Revision17.cs',('''  return player && !player.IsDead && Banked() &&
    (player.CurrentSeat is PilotSeat || PlaneLayout.IsInside(player.EyePosition));''','''  return player && !player.IsDead && Banked() &&
    DeckRules.LevelView(player.IsSeated || player.CurrentSeat!=null,PlaneLayout.IsInside(player.EyePosition),PlaneTelemetry.Roll);'''),
('''  var left=director.kit.Find(e=>e!=null && e.itemId=="flight_manual" && e.socket && e.socket.name=="ManualSocket_L");
  if(left!=null)director.kit.RemoveAll(e=>e!=null && e.itemId=="flight_manual" && e.socket && e.socket.name=="ManualSocket_R");''','''  var keep=director.kit.Find(e=>e!=null && e.itemId=="flight_manual" && e.socket && e.socket.name=="ManualSocket_L");
  if(keep==null)keep=director.kit.Find(e=>e!=null && e.itemId=="flight_manual");
  if(keep!=null)director.kit.RemoveAll(e=>e!=null && e.itemId=="flight_manual" && e!=keep);'''),
('eye.y<ports.position.y','ports.InverseTransformPoint(eye).z<-.14f'),
('''  // Measured at the starboard wing root. The panel face is local -Z.
  ports.position=new Vector3(4.10f,1.35f,3.45f);
  ports.rotation=Quaternion.LookRotation(new Vector3(-.105f,1,.027f),Vector3.forward);''','''  // Lower starboard fuselage. Local -Z faces out and down, the long edge runs fore/aft.
  ports.position=new Vector3(1.02f,1.145f,2.95f);
  ports.rotation=Quaternion.LookRotation(new Vector3(-.56f,.8285f,0),new Vector3(.8285f,.56f,0));'''))
section('Revision17.cs','  var renderer=copy.GetComponent<Renderer>();',' static void Spoilers()', '''  flapPaint[i]=flap.GetComponent<Renderer>();
  brakePaint[i]=copy.GetComponent<Renderer>();
  brakeLeaves[i]=hinge;
  nextPaint=0;
 }
 static Renderer[] flapPaint=new Renderer[2],brakePaint=new Renderer[2];
 static MaterialPropertyBlock paintBlock;
 static float nextPaint;
 static void SyncPaint(int i){
  var src=flapPaint[i];var dst=brakePaint[i];
  if(!src||!dst||!src.sharedMaterial)return;
  var material=src.sharedMaterial;
  if(dst.sharedMaterial!=material)dst.sharedMaterial=material;
  var liveMesh=src.GetComponent<MeshFilter>().sharedMesh;
  var filter=dst.GetComponent<MeshFilter>();
  if(filter.sharedMesh!=liveMesh)filter.sharedMesh=liveMesh;
  if(paintBlock==null)paintBlock=new MaterialPropertyBlock();
  // Per-material overrides take precedence in Unity. Read afresh so shading never compounds.
  src.GetPropertyBlock(paintBlock,0);
  if(paintBlock.isEmpty)src.GetPropertyBlock(paintBlock);
  int key=Shader.PropertyToID("_BaseColor");
  if(material.HasProperty(key)){
   var c=paintBlock.HasColor(key)?paintBlock.GetColor(key):material.GetColor(key);
   paintBlock.SetColor(key,new Color(c.r*.95f,c.g*.95f,c.b*.95f,c.a));
  }
  dst.SetPropertyBlock(paintBlock,0);
 }
''')
edit('Revision17.cs',('   if(!brakeLeaves[i])FitBrake(i);','   if(!brakeLeaves[i])FitBrake(i);'),('  }\n }\n}\n','''  }
  if(Time.unscaledTime>=nextPaint){
   nextPaint=Time.unscaledTime+.15f;
   SyncPaint(0);SyncPaint(1);
  }
 }
}
'''))
edit('New11.cs',('new Vector3(-.125f,2.70f,15.77f),90,.245f,.206f','new Vector3(-.125f,2.5308f,15.765f),91.4f,.245f,.196f'))
edit('Cabin.cs',('if(!MenuUp&&Mathf.Abs(hit.x)<.05f','if(seated&&!MenuUp&&Vector3.Distance(view.position,musicKey.position)<=DeckRules.MusicReach&&Mathf.Abs(hit.x)<.05f'),('bool seated','bool accessible'),('if(seated&&!MenuUp','if(accessible&&!MenuUp'),('Music(view,seated)','Music(view,accessible)'))
edit('CrewNet.cs',('if(id==8 && AtControls(user))','if(id==8 && AtControls(user) && musicKey && Vector3.Distance(user.EyePosition,musicKey.position)<=DeckRules.MusicReach)'))
edit('Deck10.cs',(' static Transform focus,marked;', ' static CockpitControl apTarget;\n static Transform focus,marked;'),('if(ctrl.name=="ApButton"){','if(ctrl.name=="ApButton"){\n    apTarget=ctrl;'),('  if(auto16!=null)auto16.Show(aircraft.ApEngaged);','''  if(auto16!=null){
   auto16.Show(aircraft.ApEngaged);
   var interactor=PlayerNet.Local.Interactor;
   if(accessible && apTarget && interactor && object.ReferenceEquals(interactor.Target,apTarget))
    Hint(auto16.root,aircraft.ApEngaged?"Выключить автопилот":"Включить автопилот");
  }'''))
edit('Air12.cs',('   v[i]=p;', '''   // Gear_Nose has one combined mesh. Keep strut, fork and bearing geometry intact.
   // The tyre and rim start at vertex 348, after the fixed bracket.
   if(nose && v.Length==944 && i>=348){
    float ratio=DeckRules.NoseRadius/r;
    float hubY=axle-drop;
    p.x*=ratio;p.z*=ratio;
    p.y=hubY-(r-DeckRules.NoseRadius)+(p.y-hubY)*ratio;
   }
   v[i]=p;'''),('if(wheel){wheel.localPosition-=Vector3.up*drop;wheel.localScale*=scale;}', '''if(wheel){
   bool small=nose && v.Length==944;
   wheel.localPosition-=Vector3.up*(drop+(small?r-DeckRules.NoseRadius:0));
   wheel.localScale*=small?DeckRules.NoseRadius/old:scale;
  }'''))
