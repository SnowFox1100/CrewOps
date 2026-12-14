from pathlib import Path
def edit(f,*pairs):
 p=Path(f);s=p.read_text(encoding="utf-8-sig")
 for a,b in pairs:
  assert a in s,a
  s=s.replace(a,b)
 p.write_text(s,encoding="utf-8")
for f in ['Build.ps1','Build.Local.ps1']:edit(f,('Ops.cs Revision16.cs','Ops.cs DeckRules.cs Revision16.cs'),("'AcroTests Acro'","'AcroTests Acro','DeckTests DeckRules'"))
edit('Panel16.cs',('2.426f,15.637f','2.325f,15.198f'),('var source=panel.transform.root.GetComponentInChildren<CockpitSwitches>(true);','CockpitSwitches source=null;'))
edit('Deck10.cs',('byte lights=7','byte lights=DeckRules.DefaultLights'))
edit('Revision16.cs',('trim=0;fine=false;', 'trim=0;fine=false;realism=1;'),('lights=7;', 'lights=DeckRules.DefaultLights;'),('if(p.ApEngaged)p.ServerDisengageAp(null,p.transform.position);','p.NetworkapModes=0;'),('Mathf.Abs(PlaneTelemetry.Roll)>15f','DeckRules.Banked(PlaneTelemetry.Roll)'),('const float Lift=.64f;', '''public static float StairHeight(float progress){return DeckRules.StairsY(progress);}
 public static Vector3 LooseGravity(Vector3 normal,Vector3 position){
  return Banked() && PlaneLayout.IsInside(position+Vector3.up*.15f)?CabinGravity(normal):normal;
 }
 public static void BodyGravity(Rigidbody body){
  if(Banked() && body && !body.isKinematic && body.useGravity && PlaneLayout.IsInside(body.worldCenterOfMass))
   body.AddForce(CabinGravity(Vector3.zero),ForceMode.Acceleration);
 }'''),('PlaneLayout.FloorY+Lift','PlaneLayout.FloorY+DeckRules.Lift'),('1+amount*Lift/(PlaneLayout.RampLength*Mathf.Sin(-PlaneLayout.RampOpenDeg*0.017453293f))','DeckRules.Extension(amount)'))
edit('Install.cs',(''' var telemetry=method("PlaneFlight","WriteTelemetry");
 var accel=telemetry.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stsfld && ((FieldReference)i.Operand).Name=="CabinAccel");
 add(telemetry,accel,"CabinGravity");''',''' // Change only cabin physics consumers, preserving telemetry for cameras and exterior objects.
 foreach(var consumer in new[]{"Passenger SlapFixedUpdate","DrinkTrolley ServerSim","Item FixedUpdate"}){
  var names=consumer.Split(' ');
  var body=method(names[0],names[1]);
  var after=body.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldsfld && ((FieldReference)i.Operand).Name=="CabinAccel").Next;
  if(names[0]=="Item"){
   body.InsertBefore(after,body.Create(OpCodes.Ldloc_0));
   add(body,after,"LooseGravity");
  }else add(body,after,"CabinGravity");
 }
 var tumble=method("PlayerTumble","FixedUpdate");
 var keep=tumble.Body.Instructions.Single(i=>i.Offset==0x1c);
 var rb=tumble.Body.Instructions.Single(i=>i.Offset==0x4c);
 if(((MethodReference)keep.Operand).Name!="KeepStep" || ((FieldReference)rb.Operand).Name!="rb")throw new Exception("tumble");
 var resume=keep.Next;
 tumble.InsertBefore(resume,tumble.Create(OpCodes.Ldloc_2));
 tumble.InsertBefore(resume,tumble.Create(OpCodes.Ldfld,(FieldReference)rb.Operand));
 add(tumble,resume,"BodyGravity");'''),(' height.Operand=2.44f;', ''' var mulHeight=steps.Body.Instructions.Single(i=>i.Offset==0x5c);
 if(mulHeight.OpCode!=OpCodes.Mul)throw new Exception("stairs");
 height.OpCode=OpCodes.Nop;height.Operand=null;
 add(steps,mulHeight,"StairHeight");
 mulHeight.OpCode=OpCodes.Nop;'''),('t=>t.Name=="DayInfo"||','t=>t.Name=="Item"||t.Name=="DrinkTrolley"||t.Name=="PlayerTumble"||t.Name=="PaxGeo"||t.Name=="DayInfo"||'),('count!=31','count!=35'))
