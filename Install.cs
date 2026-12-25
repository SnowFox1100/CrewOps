using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Install {
 static void LongBranches(ILProcessor body){
  foreach(var i in body.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
   i.OpCode=(OpCode)typeof(OpCodes).GetFields().Select(f=>(OpCode)f.GetValue(null)).Single(o=>o.Name==i.OpCode.Name.Substring(0,i.OpCode.Name.Length-2));
 }
 // Keep the first instruction as a branch target when replacing a condition.
 static void LampGate(ILProcessor il,int start,int end,ModuleDefinition game,ModuleDefinition mod,string name){
  var range=il.Body.Instructions.Where(i=>i.Offset>=start && i.Offset<end).ToArray();
  if(range.First().Offset!=start || range.Last().Next.Offset!=end)throw new Exception(name);
  foreach(var i in range){i.OpCode=OpCodes.Nop;i.Operand=null;}
  range[0].OpCode=OpCodes.Call;
  range[0].Operand=game.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name==name));
 }
 static void StairConstant(ILProcessor body,int offset,float expected,float value){
  var op=body.Body.Instructions.Single(i=>i.Offset==offset);
  if(op.OpCode!=OpCodes.Ldc_R4 || Math.Abs((float)op.Operand-expected)>.00001f)
   throw new Exception(body.Body.Method.Name+" stair constant "+offset);
  op.Operand=value;
 }
 // Unity inlines const floats, including the runway centre and both edges.
 // Patch only reviewed positions in the clean DLL. Distances along X, yaw,
 // weather, speed limits and the original flat island footprint stay intact.
 static void Airports(ModuleDefinition game,ModuleDefinition mod){
  var layout=mod.GetType("Airfield");
  Func<string,float> metres=n=>(float)layout.Fields.Single(f=>f.Name==n).Constant;
  var types=game.GetTypes().ToArray();
  Func<string,string,MethodDefinition> find=(t,n)=>types.Single(x=>x.Name==t).Methods.Single(m=>m.Name==n && (n!="TakeoffPath" || m.Parameters.Count==5));
  Func<string,MethodReference> hook=name=>game.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name==name));
  float delta=metres("Runway")-75f;
  var axis=types.Single(t=>t.Name=="AirportLayout").Fields.Single(f=>f.Name=="RunwayZ");
  if((float)axis.Constant!=75f)throw new Exception("AirportLayout.RunwayZ");
  axis.Constant=metres("Runway");
  Action<string,string,int[]> move=(type,name,offsets)=>{
   var body=find(type,name).Body;
   foreach(int offset in offsets){
    var op=body.Instructions.Single(i=>i.Offset==offset);
    if(op.OpCode!=OpCodes.Ldc_R4 || (float)op.Operand<55 || (float)op.Operand>104)
     throw new Exception("Unexpected runway coordinate "+type+"."+name+" "+offset);
    op.Operand=(float)op.Operand+delta;
   }
  };
  move("AirportBuilder","CreateShell",new[]{0x243,0x299,0x2bf,0x2eb});
  move("AirportBuilder","UpdateRunwayInfo",new[]{0x32,0x54});
  move("AirportBuilder","PlacePapi",new[]{0x21});
  // Keep the fence outside the wing sweep on the new parallel lane.
  StairConstant(find("AirportBuilder","Fences").Body.GetILProcessor(),0x10f,58f,49f);
  move("<PlaceLights>d__128","MoveNext",new[]{0x45});
  move("AirportLayout",".cctor",new[]{0x20d});
  StairConstant(find("AirportLayout",".cctor").Body.GetILProcessor(),0xb9,60.5f,metres("Start"));
  const string paving="AirportPaving";
  move(paving,"BuildPavement",new[]{0x494,0x49b,0x4eb,0x4f1,0x507,0x513,0x544,0x54a,0x560,0x566,0x588,0x595,0x656});
  move(paving,"Skirts",new[]{0xd3,0xde,0xfb,0x106,0x11d,0x12e});
  move(paving,"RunwayEnd",new[]{0x1c,0x22,0x61,0x74,0x92,0xa5,0x130,0x167,0x16e,0x181,0x188});
  move(paving,"TdzBars",new[]{0x1f,0x2d,0x4b,0x59});
  move(paving,"Chevrons",new[]{0x22,0x3c,0x56});
  move(paving,"TyreMarks",new[]{0x46});
  move(paving,"LeadOn",new[]{0xc,0x4b,0x92});
  move(paving,"HoldShort",new[]{0xc,0x16,0x2c,0x36,0x50,0x66,0x78,0x8e});
  move(paving,"BuildFixtures",new[]{0xac,0xc0,0xd5,0xe9});
  move(paving,"GroundLights",new[]{0x1a,0x7f});
  move(paving,"AddTaxiLight",new[]{0x35,0x46,0x53,0x5a});
  move(paving,"AddColliders",new[]{0x68,0x79});
  move(paving,"IsRunway",new[]{1,9});

  move("StandPlan","ArrivalPath",new[]{0x25});
  move("StandPlan","DeparturePath",new[]{0x53});
  move("StandPlan","TakeoffPath",new[]{0x56,0xc2,0x105});
  move("StandPlan","ArcPoint",new[]{0x2e});
  move("StandRoute","Step",new[]{0x2ce,0x34e});
  move("StandRoute","WatchRoute",new[]{0x1c8});
  move("StandRoute","TemplateRunway",new[]{0x4e,0x66});
  move("StandAssist",".cctor",new[]{0});
  move("PlaneFlight","SaPre",new[]{0x22f});
  move("StandGuide","DevFake",new[]{0x47d});
  move("StandGuide","DevPlan",new[]{0x3dc});

  move("IslandDef","CorridorCap",new[]{1});
  move("RouteGenerator","InCorridor",new[]{0x2c});
  move("SeaLife","InFunnel",new[]{0x7d});
  move("IslandDecor","Excluded",new[]{0xb1});
  move("BiomeNature","AirportExcluded",new[]{0xb1});
  move("BiomeNature","AirportGap",new[]{1});
  move("BiomeNature","LookArrival",new[]{0x71,0x98});
  move("BiomeNature","DevHit",new[]{0xcb});
  foreach(string type in new[]{"BiomeNature","BiomeSetPieces"}){
   move(type,"CentreLineDistance",new[]{0x42});
   move(type,"InFunnel",new[]{1});
  }
  move("HorizonBackdrop","IsPaved",new[]{0x2f});
  move("HorizonBackdrop","RealColor",new[]{0x61});

  // Emit the taxiway before biome processing and attach its colliders to the
  // stock pavement object. Its lifetime follows the airport streaming cycle.
  Action<string,int,OpCode,OpCode,string> extend=(name,offset,arg1,arg2,callback)=>{
   var il=find(paving,name).Body.GetILProcessor();
   var at=il.Body.Instructions.Single(i=>i.Offset==offset);
   if(il.Body.Instructions.Any(i=>i.Operand==at))throw new Exception("Airport hook skipped "+name);
   il.InsertBefore(at,il.Create(arg1));
   il.InsertBefore(at,il.Create(arg2));
   if(name=="AddColliders") il.InsertBefore(at,il.Create(OpCodes.Ldarg_2));
   il.InsertBefore(at,il.Create(OpCodes.Call,hook(callback)));
   LongBranches(il);
  };
  extend("BuildPavement",0x769,OpCodes.Ldarg_0,OpCodes.Ldarg_1,"TaxiPavement");
  extend("GroundLights",0x1f4,OpCodes.Ldarg_0,OpCodes.Ldarg_3,"TaxiLamps");
  extend("AddColliders",0xed,OpCodes.Ldarg_0,OpCodes.Ldarg_1,"TaxiColliders");
  var ground=find("WorldManager","GroundHeight").Body.GetILProcessor();
  var apron=ground.Body.Instructions.Single(i=>i.Offset==0xeb);
  var def=(FieldReference)ground.Body.Instructions.Single(i=>i.Offset==0x82).Operand;
  if(((MethodReference)apron.Operand).Name!="IsApron" || def.Name!="def")throw new Exception("airport surface");
  ground.InsertBefore(apron,ground.Create(OpCodes.Ldloc_2));
  ground.InsertBefore(apron,ground.Create(OpCodes.Ldfld,def));
  apron.Operand=hook("TaxiSurface");
  LongBranches(ground);

  foreach(string name in new[]{"BuildFixtures","AddTaxiLight","MoveNext"}){
   bool iterator=name=="MoveNext";
   var il=find(iterator?"<PlaceLights>d__128":paving,name).Body.GetILProcessor();
   var calls=il.Body.Instructions.Where(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="EdgeLightStands").ToArray();
   if(calls.Length!=(iterator?4:name=="BuildFixtures"?2:1))throw new Exception("runway fixtures "+name);
   foreach(var call in calls){
    il.InsertBefore(call,il.Create(OpCodes.Ldarg_0));
    if(iterator)il.InsertBefore(call,il.Create(OpCodes.Ldfld,il.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="<def>5__2")));
    call.Operand=hook("RunwayFixture");
   }
   LongBranches(il);
  }
  var arrival=find("StandRoute","Step").Body.GetILProcessor();
  var usePath=arrival.Body.Instructions.Single(i=>i.Offset==0x3a0);
  if(((MethodReference)usePath.Operand).Name!="UsePath" || arrival.Body.Variables[9].VariableType.Name!="Vector3")
   throw new Exception("arrival guide");
  arrival.InsertBefore(usePath,arrival.Create(OpCodes.Ldloc,arrival.Body.Variables[9]));
  usePath.Operand=hook("ArrivalGuide");
  LongBranches(arrival);
  var assist=find("PlaneFlight","SaPre").Body.GetILProcessor();
  var project=assist.Body.Instructions.Single(i=>i.Offset==0x2ae);
  if(((FieldReference)project.Operand).Name!="saPathS" || assist.Body.Variables[7].VariableType.Name!="Vector3")
   throw new Exception("arrival assist");
  // The preceding ldarg.0 is a branch target. Preserve its receiver on the stack.
  foreach(string field in new[]{"saPath","saPathS","saPathN"}){
   assist.InsertBefore(project,assist.Create(OpCodes.Ldarg_0));
   assist.InsertBefore(project,assist.Create(OpCodes.Ldfld,assist.Body.Method.DeclaringType.Fields.Single(f=>f.Name==field)));
  }
  assist.InsertBefore(project,assist.Create(OpCodes.Ldloc,assist.Body.Variables[7]));
  assist.InsertBefore(project,assist.Create(OpCodes.Call,hook("ReturnViaTaxi")));
  assist.InsertBefore(project,assist.Create(OpCodes.Pop));
  LongBranches(assist);

  var plan=find("TakeoffPlanner","SetBase").Body;
  var path=plan.Instructions.Single(i=>i.Offset==0x80);
  var pivot=plan.Instructions.Single(i=>i.Offset==0x9e);
  if(((MethodReference)path.Operand).Name!="TakeoffPath" || pivot.OpCode!=OpCodes.Ldarg_2)throw new Exception("departure path");
  path.Operand=hook("AirfieldDeparture");
  // The new route has three forward turns instead of the old on-runway U-turn.
  pivot.OpCode=OpCodes.Ldc_I4_0;
 }
 static void Main(string[] args){
 var r=new DefaultAssemblyResolver();r.AddSearchDirectory(args[0]);
 var opts=new ReaderParameters{AssemblyResolver=r};
 var mod=ModuleDefinition.ReadModule("CrewOps.dll",opts);
 foreach(var m in mod.GetMemberReferences())if(m.Resolve()==null)throw new Exception(m.FullName);
 var a=ModuleDefinition.ReadModule("patched.dll",opts);
 Airports(a,mod);
 var w=a.Types.Single(t=>t.Name=="WorldManager");
 var tick=w.Methods.Single(m=>m.Name=="Update").Body.GetILProcessor();
 Action<ILProcessor,Instruction,string> add=(il,b,name)=>{
 var f=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name==name));
 il.InsertBefore(b,il.Create(OpCodes.Call,f));};
 var first=tick.Body.Instructions.First();
 add(tick,first,"Tick");
 var gui=new MethodDefinition("OnGUI",MethodAttributes.Private|MethodAttributes.HideBySig,a.TypeSystem.Void);
 w.Methods.Add(gui);
 var g=gui.Body.GetILProcessor();var ret=g.Create(OpCodes.Ret);g.Append(ret);add(g,ret,"Draw");
 var input=a.Types.Single(t=>t.Name=="PlaneFlight").Methods.Single(m=>m.Name=="ClientPilotInput").Body.GetILProcessor();
 var point=input.Body.Instructions.Single(i=>i.Offset==0x177);
 if(((MethodReference)point.Previous.Operand).Name!="Steer")throw new Exception();
 foreach(var i in input.Body.Instructions)if(i.OpCode.OperandType==OperandType.ShortInlineBrTarget)
 i.OpCode=(OpCode)typeof(OpCodes).GetFields().Select(f=>(OpCode)f.GetValue(null)).Single(o=>o.Name==i.OpCode.Name.Substring(0,i.OpCode.Name.Length-2));
 foreach(int n in new[]{4,5,6})input.InsertBefore(point,input.Create(OpCodes.Ldloca_S,input.Body.Variables[n]));
 add(input,point,"Controls");

 var book=a.Types.Single(t=>t.Name=="FlightManualContent");
 var build=book.Methods.Single(m=>m.Name=="Build").Body.GetILProcessor();
 var end=build.Body.Instructions.Last();
 build.InsertBefore(end,build.Create(OpCodes.Ldsfld,book.Fields.Single(f=>f.Name=="bodies")));
 add(build,end,"Book");
 Func<string,string,ILProcessor> method=(type,name)=>a.Types.Single(t=>t.Name==type).Methods.Single(m=>m.Name==name).Body.GetILProcessor();
 var flap=method("PlaneFlight","AutoFlapStep");
 var start=flap.Body.Instructions.First();
 flap.InsertBefore(start,flap.Create(OpCodes.Ldarg_0));
 add(flap,start,"Manual");
 flap.InsertBefore(start,flap.Create(OpCodes.Brfalse,start));
 flap.InsertBefore(start,flap.Create(OpCodes.Ret));
 var gear=method("FlightSim","Step");
 var div=gear.Body.Instructions.Single(i=>i.Offset==0x5d);
 if(div.OpCode!=OpCodes.Div || (float)div.Previous.Operand!=6f)throw new Exception("gear");
 add(gear,div,"GearTime");
 // Scale the simulation inputs once, including server-side and predicted steps.
 foreach(var field in new[]{"pitchRateCmd","rollRateCmd","rudder","brakes"}){
  var reads=gear.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldfld && ((FieldReference)i.Operand).Name==field).ToArray();
  if(reads.Length!=(field=="rudder"||field=="brakes"?2:1))throw new Exception(field);
  foreach(var read in reads)add(gear,read.Next,"HydraulicControl");
 }
 var flapDelta=gear.Body.Instructions.Single(i=>i.Offset==0x83);
 if(flapDelta.OpCode!=OpCodes.Div || (float)flapDelta.Previous.Operand!=3f)throw new Exception("flap travel");
 add(gear,flapDelta.Next,"FlapTravel");
 LongBranches(gear);
 var step=method("PlaneFlight","ServerStep");
 // At this join the physics result is populated, before landing/crash handlers.
 var afterSim=step.Body.Instructions.Single(i=>i.Offset==0xa0c);
 var simulation=step.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="sim");
 if(afterSim.OpCode!=OpCodes.Ldarg_0 || step.Body.Variables[19].VariableType.Name!="StepResult")throw new Exception("safety step");
 var safetyResume=afterSim.Next;
 step.InsertBefore(safetyResume,step.Create(OpCodes.Ldarg_0));
 step.InsertBefore(safetyResume,step.Create(OpCodes.Ldfld,simulation));
 step.InsertBefore(safetyResume,step.Create(OpCodes.Ldarg_1));
 step.InsertBefore(safetyResume,step.Create(OpCodes.Ldloca,step.Body.Variables[19]));
 add(step,safetyResume,"CheckFlightSafety");
 // Manual nosewheel and steering assist take yaw only. Keep the airborne roll and rudder paths intact.
 foreach(int steeringOffset in new[]{0x7cf,0x87f}){
  var rollInput=step.Body.Instructions.Single(i=>i.Offset==steeringOffset);
  var yawInput=rollInput.Next;
  if(((VariableDefinition)rollInput.Operand).Index!=4 || ((VariableDefinition)yawInput.Operand).Index!=5 ||
     yawInput.Next.OpCode!=OpCodes.Add)throw new Exception("nosewheel input");
  rollInput.OpCode=OpCodes.Nop;rollInput.Operand=null;
  yawInput.Next.OpCode=OpCodes.Ldc_R4;yawInput.Next.Operand=.60f;
  step.InsertAfter(yawInput.Next,step.Create(OpCodes.Mul));
 }
 LongBranches(step);
 var taxiYaw=gear.Body.Instructions.Single(i=>i.Offset==0xbdf);
 if((float)taxiYaw.Operand!=6f)throw new Exception("ground rudder");
 taxiYaw.Operand=3.6f;
 var manualEnd=step.Body.Instructions.Single(i=>i.Offset==0x67c);
 foreach(int acroOffset in new[]{0x622,0x623,0x628,0x629,0x64b,0x64d,0x652,0x654}){
  var src=step.Body.Instructions.Single(i=>i.Offset==acroOffset);
  var clone=step.Create(OpCodes.Nop);clone.OpCode=src.OpCode;clone.Operand=src.Operand;
  step.InsertBefore(manualEnd,clone);
 }
 add(step,manualEnd,"FreeFlight");
 // The stack holds the target sim, pitch and filtered pitchRate * dt.
 var pitchAdd=gear.Body.Instructions.Single(i=>i.Offset==0x348);
 if(pitchAdd.OpCode!=OpCodes.Add || pitchAdd.Previous.OpCode!=OpCodes.Mul ||
    ((FieldReference)pitchAdd.Next.Operand).Name!="Pitch")throw new Exception("pitch integration");
 gear.InsertBefore(pitchAdd,gear.Create(OpCodes.Ldarg_0));
 gear.InsertBefore(pitchAdd,gear.Create(OpCodes.Ldarg_1));
 add(gear,pitchAdd,"IntegratePitch");
 gear.Remove(pitchAdd);
 var capture=method("PlaneFlight","Capture");
 foreach(int captureOffset in new[]{0x116,0x128,0x13a}){
  var read=capture.Body.Instructions.Single(i=>i.Offset==captureOffset);
  string rate=captureOffset==0x116?"YawRate":captureOffset==0x128?"PitchRate":"RollRate";
  if(read.OpCode!=OpCodes.Ldfld || ((FieldReference)read.Operand).Name!=rate)
   throw new Exception("snapshot "+rate);
  read.OpCode=OpCodes.Call;
  read.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="Snapshot"+rate));
 }
 foreach(int acroOffset in new[]{0x37c,0x3ae,0xa9e,0x9e9}){
  var clamp=gear.Body.Instructions.Single(i=>i.Offset==acroOffset);
  if(((MethodReference)clamp.Operand).Name!="Clamp")throw new Exception("attitude clamp");
  if(acroOffset==0x9e9){
   clamp.Previous.Previous.OpCode=OpCodes.Ldarg_0;clamp.Previous.Previous.Operand=null;
   clamp.Previous.OpCode=OpCodes.Ldarg_1;clamp.Previous.Operand=null;
  }
  var hook=acroOffset==0x9e9?"FreePath":acroOffset==0x37c?"FreePitch":"FreeRoll";
  clamp.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name==hook));
 }
 var blend=method("FlightSnapshot","BlendRest").Body.Instructions;
 var pitchBlend=blend.Single(i=>i.Offset==0x2b);
 var rollBlend=blend.Single(i=>i.Offset==0x43);
 if(((MethodReference)pitchBlend.Operand).Name!="LerpUnclamped"||((MethodReference)rollBlend.Operand).Name!="LerpAngleSigned")throw new Exception("network blend");
 pitchBlend.Operand=rollBlend.Operand;
 var predict=method("FlightSnapshot","Extrapolate").Body.Instructions;
 var pitchPredict=predict.Single(i=>i.Offset==0x6b);
 var rollPredict=predict.Single(i=>i.Offset==0x86);
 if(((MethodReference)pitchPredict.Operand).Name!="Clamp"||((MethodReference)rollPredict.Operand).Name!="WrapSigned")throw new Exception("network prediction");
 foreach(var limit in new[]{pitchPredict.Previous,pitchPredict.Previous.Previous}){
  limit.OpCode=OpCodes.Nop;limit.Operand=null;
 }
 pitchPredict.Operand=rollPredict.Operand;
 var mul=step.Body.Instructions.Single(i=>i.Offset==0x862);
 if(((FieldReference)mul.Operand).Name!="dragMul")throw new Exception("drag");
 add(step,mul,"Drag");
 // Reuse the game's rejection and automatic shutoff paths when the tank runs dry.
 foreach(var name in new[]{"ServerButton","ServerTick"}){
  var machine=method("HotWaterMachine",name);
  var power=machine.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="get_Powered");
  add(machine,power.Next,"KettleReady");
  LongBranches(machine);
 }
 foreach(var name in new[]{"get_IsUsable","ServerTryOccupy","ServerFlush","ServerPlayFlush","Prompt","ButtonPrompt"}){
  bool kettle=name=="ButtonPrompt";
  var gate=method(kettle?"HotWaterMachine":name=="Prompt"?"ToiletStation":"LavSystem",name);
  var entry=gate.Body.Instructions.First();
  add(gate,entry,kettle?"WaterAvailable":"WasteAvailable");
  gate.InsertBefore(entry,gate.Create(OpCodes.Brtrue,entry));
  if(kettle||name=="Prompt")add(gate,entry,kettle?"WaterPrompt":"WastePrompt");
  else if(gate.Body.Method.ReturnType.MetadataType==MetadataType.Boolean)gate.InsertBefore(entry,gate.Create(OpCodes.Ldc_I4_0));
  gate.InsertBefore(entry,gate.Create(OpCodes.Ret));
 }
 var lav=method("LavSystem","ServerPlayFlush");
 add(lav,lav.Body.Instructions.Last(),"Flush");
 var cockpit=method("CockpitInstruments","LateUpdate");
 var init=cockpit.Body.Instructions.First();
 cockpit.InsertBefore(init,cockpit.Create(OpCodes.Ldarg_0));
 add(cockpit,init,"Mount");
 var anim=method("ExteriorAnimator","Surfaces");
 var pose=anim.Body.Instructions.Single(i=>i.Offset==0x59);
 if(((MethodReference)pose.Previous.Operand).Name!="Apply")throw new Exception("pose");
 anim.InsertBefore(pose,anim.Create(OpCodes.Ldarg_0));
 anim.InsertBefore(pose,anim.Create(OpCodes.Ldloc_0));
 add(anim,pose,"Extend");
 var yaw=anim.Body.Instructions.Single(i=>i.Offset==0x168);
 if(((MethodReference)yaw.Operand).Name!="get_Rudder")throw new Exception("rudder");
 add(anim,yaw.Next,"RudderTarget");
 // Keep the model's pivot, axis and direction. Increase visible travel to 32 degrees.
 var travel=anim.Body.Instructions.Single(i=>i.Offset==0x221);
 if(((FieldReference)travel.Operand).Name!="rudderAngle")throw new Exception("rudder angle");
 travel.Previous.OpCode=OpCodes.Nop;
 travel.OpCode=OpCodes.Ldc_R4;travel.Operand=32f;
 // Preserve the game's own splash. PhotoMode already saves and restores the camera.
 var photo=method("PhotoMode","Apply");
 var photoEnd=photo.Body.Instructions.Last();
 if(((MethodReference)photoEnd.Previous.Operand).Name!="set_nearClipPlane")throw new Exception("PhotoMode.Apply");
 photo.InsertBefore(photoEnd,photo.Create(OpCodes.Ldloc_0));
 add(photo,photoEnd,"ApplyFreecam");
 var blocked=method("GameInput","get_Blocked");
 add(blocked,blocked.Body.Instructions.Last(),"CameraBlocksInput");
 // Keep saved bindings unchanged. Match both sides of the stock checks
 // for overlapping seat/drop and rudder/interaction keys.
 foreach(string consumer in new[]{"KeyDown","KeyHeld","KeyUp","ExitSeatKeyDown","get_ExitSharesDrop","Label","WithoutInteractRudder"}){
  var keys=method(consumer=="WithoutInteractRudder"?"PlaneFlight":"GameInput",consumer);
  var calls=keys.Body.Instructions.Where(i=>i.OpCode==OpCodes.Call &&
   ((MethodReference)i.Operand).FullName=="UnityEngine.InputSystem.Key Mayday.GameInput::KeyFor(System.String)").ToArray();
  if(calls.Length!=(consumer=="WithoutInteractRudder"?3:consumer=="get_ExitSharesDrop"?2:1))
   throw new Exception("bindings "+consumer);
  foreach(var call in calls)
   call.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="PilotKeyFor"));
  if(consumer=="Label"){
   var labelEnd=keys.Body.Instructions.Last();
   keys.InsertBefore(labelEnd,keys.Create(OpCodes.Ldarg_0));
   add(keys,labelEnd,"PilotLabel");
  }
 }
 // Keep the stock gameplay and hand-block checks before reading the mouse.
 int phase=0;
 foreach(string suffix in new[]{"Down","Held","Up"}){
  var interact=method("GameInput","get_Interact"+suffix);
  var keyRead=interact.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldstr && (string)i.Operand=="Interact");
  add(interact,keyRead,"InPilotSeat");
  interact.InsertBefore(keyRead,interact.Create(OpCodes.Brfalse_S,keyRead));
  interact.InsertBefore(keyRead,interact.Create(OpCodes.Ldc_I4,phase++));
  add(interact,keyRead,"PilotMouse");
  interact.InsertBefore(keyRead,interact.Create(OpCodes.Ret));
 }
 var bump=method("JuiceBumps","WatchEvents");
 var at=bump.Body.Instructions.Single(i=>i.Offset==0x11d);
 if(((MethodReference)at.Next.Operand).Name!="PlaneEvent")throw new Exception("touchdown");
 add(bump,at,"Touch");
 var doors=method("DoorSystem","Awake");
 var last=doors.Body.Instructions.Last();
 doors.InsertBefore(last,doors.Create(OpCodes.Ldarg_0));
 add(doors,last,"FitDoor");
 // One server-side interlock covers player actions and forced openings.
 var syncDoor=method("DoorSystem","set_Networkopen");
 var doorEnd=syncDoor.Body.Instructions.Last();
 syncDoor.InsertBefore(doorEnd,syncDoor.Create(OpCodes.Ldarg_0));
 add(syncDoor,doorEnd,"CheckGalley");
 var fridgeDoor=method("FridgeStation","ServerSetOpen");
 var fridgeStart=fridgeDoor.Body.Instructions.First();
 fridgeDoor.InsertBefore(fridgeStart,fridgeDoor.Create(OpCodes.Ldarg_2));
 add(fridgeDoor,fridgeStart,"BlockFridge");
 fridgeDoor.InsertBefore(fridgeStart,fridgeDoor.Create(OpCodes.Brfalse,fridgeStart));
 fridgeDoor.InsertBefore(fridgeStart,fridgeDoor.Create(OpCodes.Ret));
 var sidePick=method("DoorSystem","ServerCockpitPickSide");
 var inward=sidePick.Body.Instructions.Single(i=>i.Offset==0x80);
 if(inward.OpCode!=OpCodes.Clt)throw new Exception("cockpit swing");
 // Discard the result of the position test before storing the direction.
 sidePick.InsertAfter(inward,sidePick.Create(OpCodes.Ldc_I4_0));
 sidePick.InsertAfter(inward,sidePick.Create(OpCodes.Pop));
 var ramp=method("DoorSystem","AnimateRamp");
 var startRamp=ramp.Body.Instructions.First();
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_0));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_2));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_3));
 add(ramp,startRamp,"SlideRamp");
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Brfalse,startRamp));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ret));
 var toggle=method("DoorSystem","ServerToggle");
 var enter=toggle.Body.Instructions.First();
 toggle.InsertBefore(enter,toggle.Create(OpCodes.Ldarg_1));
 toggle.InsertBefore(enter,toggle.Create(OpCodes.Ldarg_2));
 add(toggle,enter,"Deny");
 toggle.InsertBefore(enter,toggle.Create(OpCodes.Brfalse,enter));
 toggle.InsertBefore(enter,toggle.Create(OpCodes.Ret));
 var hud=method("FlightStripWidget","Tick");
 var cond=hud.Body.Instructions.Single(i=>i.Offset==0xe);
 if(((MethodReference)cond.Operand).Name!="Flying")throw new Exception("HUD");
 hud.InsertAfter(cond,hud.Create(OpCodes.Pop));
 hud.InsertBefore(hud.Body.Instructions.Single(i=>i.Offset==0x13),hud.Create(OpCodes.Ldc_I4_0));
 var boost=method("PlaneExteriorLights","SetBoost");
 var b0=boost.Body.Instructions.First();
 boost.InsertBefore(b0,boost.Create(OpCodes.Ldarg_3));
 boost.InsertBefore(b0,boost.Create(OpCodes.Ldarg_1));
 add(boost,b0,"Boost");
 boost.InsertBefore(b0,boost.Create(OpCodes.Starg_S,boost.Body.Method.Parameters[2]));
 var light=method("PlaneExteriorLights","SetLight");
 var l0=light.Body.Instructions.First();
 light.InsertBefore(l0,light.Create(OpCodes.Ldarg_1));
 light.InsertBefore(l0,light.Create(OpCodes.Ldarg_0));
 add(light,l0,"SwitchLight");
 light.InsertBefore(l0,light.Create(OpCodes.Starg_S,light.Body.Method.Parameters[1]));
 var ext=method("PlaneExteriorLights","LateUpdate");
 var setLand=ext.Body.Instructions.Single(i=>i.Offset==0x2ac);
 if(((VariableDefinition)setLand.Previous.Operand).Index!=19)throw new Exception("landing lights");
 add(ext,setLand,"LandingPower");
 ext.InsertBefore(setLand,ext.Create(OpCodes.Stloc_S,ext.Body.Variables[19]));
 // The two exterior renderers have independent power and flight-state gates.
 // Retain original blink phases, lens damage and the separate landing circuit.
 LampGate(ext,0xc1,0xca,a,mod,"BeaconOn");
 LampGate(ext,0x160,0x163,a,mod,"StrobeOn");
 foreach(int off in new[]{0x227,0x243,0x257}){
  var nav=ext.Body.Instructions.Single(i=>i.Offset==off);
  if(nav.OpCode!=OpCodes.Ldloc_0)throw new Exception("navigation lights");
  nav.OpCode=OpCodes.Call;nav.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="NavOn"));
 }
 var lamps=method("ExteriorAnimator","Lights");
 // Only boost the physical lights. Leave the flare sprites at stock intensity.
 {
  var flash=lamps.Body.Instructions.Single(i=>i.Offset==0x261);
  if(((FieldReference)flash.Operand).Name!="strobeGlowIntensity")
   throw new Exception("strobe glow");
  lamps.InsertAfter(flash,lamps.Create(OpCodes.Mul));
  lamps.InsertAfter(flash,lamps.Create(OpCodes.Ldc_R4,5f));
 }
 var redGlow=lamps.Body.Instructions.Single(i=>i.Offset==0x12e);
 if(((VariableDefinition)redGlow.Operand).Index!=10)throw new Exception("red navigation light");
 lamps.InsertAfter(redGlow,lamps.Create(OpCodes.Mul));
 lamps.InsertAfter(redGlow,lamps.Create(OpCodes.Ldc_R4,2.5f));
 // The power flag on the stack at C8 is also used earlier by the landing lights.
 lamps.Body.Instructions.Single(i=>i.Offset==0xc8).OpCode=OpCodes.Pop;
 lamps.Body.Instructions.Single(i=>i.Offset==0xc8).Operand=null;
 LampGate(lamps,0xca,0xd1,a,mod,"NavOn");
 LampGate(lamps,0x177,0x179,a,mod,"BeaconOn");
 foreach(var i in lamps.Body.Instructions.Where(i=>i.Offset>=0x17b && i.Offset<0x182)){i.OpCode=OpCodes.Nop;i.Operand=null;}
 LampGate(lamps,0x214,0x227,a,mod,"StrobeOn");
 // Keep nav point lights on during daylight too. Only the two nav branches
 // should ignore NightFactor, not the landing lights or other scene lighting.
 foreach(var circuit in new[]{ext,lamps}){
  var threshold=circuit.Body.Instructions.Single(i=>i.Offset==(circuit==ext?0x25c:0x10c));
  var gain=circuit.Body.Instructions.Single(i=>i.Offset==(circuit==ext?0x270:0x120));
  if(threshold.OpCode!=OpCodes.Ldc_R4 || (float)threshold.Operand!=.25f || gain.Next.OpCode!=OpCodes.Mul)
   throw new Exception("navigation gain");
  threshold.Operand=-1f;
  gain.OpCode=OpCodes.Ldc_R4;gain.Operand=1f;
 }
 // Give both utility switches the stock master-switch red/green lamp animation.
 var utility=method("CockpitSwitches","LampTick");
 var ready=utility.Body.Instructions.Single(i=>i.Offset==0x17);
 if(((MethodReference)ready.Operand).Name!="get_IsReady")throw new Exception("switch lamp");
 var firstLamp=utility.Body.Instructions.First();
 utility.InsertBefore(firstLamp,utility.Create(OpCodes.Ldarg_0));
 utility.InsertBefore(firstLamp,utility.Create(OpCodes.Call,(MethodReference)ready.Operand));
 utility.InsertBefore(firstLamp,utility.Create(OpCodes.Brtrue,firstLamp));
 utility.InsertBefore(firstLamp,utility.Create(OpCodes.Ldc_I4_1));
 utility.InsertBefore(firstLamp,utility.Create(OpCodes.Starg_S,utility.Body.Method.Parameters[1]));
 ready.Previous.OpCode=OpCodes.Nop;
 ready.OpCode=OpCodes.Ldc_I4_1;ready.Operand=null;
 LongBranches(ext);LongBranches(lamps);
 // Suppress only the automatic invitation, retaining the manual Discord link.
 var invite=method("DiscordInviteScreen","MenuOpened");
 invite.Body.Instructions.Clear();invite.Append(invite.Create(OpCodes.Ret));
 var offset=method("FlightSim","get_ContactOffset");
 var locked=offset.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_R4&&(float)i.Operand==0);
 locked.Operand=-.64f;
 offset.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_R4&&(float)i.Operand==1.15f).Operand=.94f;
 var hit12=method("BirdFlocks","HitPart");
 var hub12=hit12.Body.Instructions.Single(i=>i.Operand is FieldReference field12&&field12.Name=="PropHub");
 if(hub12.Next.Next.OpCode!=OpCodes.Ldelem_Any)throw new Exception("PropHub load");
 add(hit12,hub12.Next.Next.Next,"BirdHub");
 var frame12=method("BirdFlocks","Frame");
 var airborne12=frame12.Body.Instructions.Single(i=>i.Operand is MethodReference mr && mr.Name=="get_Airborne");
 add(frame12,airborne12.Next,"StrikeWindow");
 var park12=method("FlightSim","Park");
 var parkEnd=park12.Body.Instructions.Last();
 var pos12=a.Types.Single(x=>x.Name=="FlightSim").Fields.Single(x=>x.Name=="Pos");
 var axis12=(FieldReference)park12.Body.Instructions.First(i=>i.OpCode==OpCodes.Stfld&&((FieldReference)i.Operand).Name=="y").Operand;
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Ldarg_0));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Ldflda,pos12));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Dup));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Ldfld,axis12));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Ldc_R4,.64f));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Add));
 park12.InsertBefore(parkEnd,park12.Create(OpCodes.Stfld,axis12));
 var broadcast=method("WorldNet","BroadcastFlock");
 var head=broadcast.Body.Instructions.First();
 broadcast.InsertBefore(head,broadcast.Create(OpCodes.Ldarg_0));
 add(broadcast,head,"PlaceFlock");
 broadcast.InsertBefore(head,broadcast.Create(OpCodes.Starg_S,broadcast.Body.Method.Parameters[0]));
 // Main menu exists before the world manager.
 var menu=a.Types.Single(t=>t.Name=="MainMenuScreen");
 var menuGui=new MethodDefinition("OnGUI",MethodAttributes.Private|MethodAttributes.HideBySig,a.TypeSystem.Void);
 menu.Methods.Add(menuGui);
 var mg=menuGui.Body.GetILProcessor();
 var endMenu=mg.Create(OpCodes.Ret);
 mg.Emit(OpCodes.Ldarg_0);
 mg.Emit(OpCodes.Call,a.Types.Single(t=>t.Name=="UIScreen").Methods.Single(m=>m.Name=="get_IsOpen"));
 mg.Emit(OpCodes.Brfalse,endMenu);
 mg.Append(endMenu);add(mg,endMenu,"DrawMenuVersion");
 // Keep status models and game events running. Suppress only these screen overlays.
 var wanted13=method("HudWidget","SetWanted");
 foreach(var widget13 in new[]{"BossChipsWidget","ObjectiveWidget","DisasterChipWidget","DisasterMomentWidget","PilotCueWidget","BossBarWidget"}){
  var first13=wanted13.Body.Instructions.First();
  var type13=a.Types.Single(t=>t.Name==widget13);
  wanted13.InsertBefore(first13,wanted13.Create(OpCodes.Ldarg_0));
  wanted13.InsertBefore(first13,wanted13.Create(OpCodes.Isinst,type13));
  wanted13.InsertBefore(first13,wanted13.Create(OpCodes.Brfalse_S,first13));
  wanted13.InsertBefore(first13,wanted13.Create(OpCodes.Ldc_I4_0));
  wanted13.InsertBefore(first13,wanted13.Create(OpCodes.Starg_S,wanted13.Body.Method.Parameters[0]));
 }
 // Both a fresh day and a restored retry raise the same server event.
 var day=method("DayInfo","RaiseServerDayStarted");
 add(day,day.Body.Instructions.First(),"StartDay");
 // Change only cabin physics consumers, preserving telemetry for cameras and exterior objects.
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
 add(tumble,resume,"BodyGravity");
 var env=method("PlayerEnvironment","ExternalForces");
 var storeCabin=env.Body.Instructions.Last(i=>i.OpCode==OpCodes.Stobj);
 if(storeCabin.Offset!=0x293 || storeCabin.Previous.OpCode!=OpCodes.Newobj)throw new Exception("cabin forces");
 env.InsertBefore(storeCabin,env.Create(OpCodes.Ldarg_1));
 env.InsertBefore(storeCabin,env.Create(OpCodes.Ldarg_2));
 add(env,storeCabin,"CrewGravity");
 var walk=method("Passenger","MoveAlongPath");
 var go=walk.Body.Instructions.Single(i=>i.Offset==0x417);
 if(go.OpCode!=OpCodes.Br_S || ((Instruction)go.Operand).Offset!=0x42d)throw new Exception("passenger walk");
 walk.InsertBefore(go,walk.Create(OpCodes.Ldarg_1));
 add(walk,go,"BankWalk");
 var steps=method("PaxGeo","StairsSurface");
 // Scene coordinates are relative to the raised aircraft. Align the NPC path,
 // continuous walking surface, and discrete foot placement with the same stair mesh.
 const float k18=2.44f/1.8f;
 foreach(var getter in new[]{"get_StairsBottom","get_StairsRampFoot","get_StairsRampTop"}){
  var path=method("PaxGeo",getter);
  float x=getter=="get_StairsBottom"?-3.6f:getter=="get_StairsRampFoot"?-3.29f:-1.1f;
  StairConstant(path,5,x,x*k18);
  if(getter!="get_StairsRampTop")StairConstant(path,10,0,-.64f);
 }
 var board=method("Passenger","PlanBoarding");
 StairConstant(board,0xa7,-3.29f,-3.29f*k18);
 StairConstant(board,0xc6,-1.1f,-1.1f*k18);
 StairConstant(steps,0x2b,-3.31f,-3.31f*k18);
 StairConstant(steps,0x47,-3.29f,-3.29f*k18);
 StairConstant(steps,0x4c,-1.1f,-1.1f*k18);
 var feet=method("Passenger","SfBuildTable");
 StairConstant(feet,0x53,-3.265f,-3.265f*k18);
 StairConstant(feet,0x80,0,-.64f);
 StairConstant(feet,0xa1,-2.99f,-2.99f*k18);
 StairConstant(feet,0xa9,.27f,.27f*k18);
 StairConstant(feet,0xba,.3f,.3f*k18-.64f);
 StairConstant(feet,0xc2,.2142857f,.2142857f*k18);
 StairConstant(feet,0xe5,-1.1f,-1.1f*k18);
 var want=method("Passenger","SfWant");
 foreach(int edge18 in new[]{0x61,0xce})StairConstant(want,edge18,-4.05f,-4.05f*k18);
 var tread=method("PaxGeo","StairsTopAt");
 foreach(var i in tread.Body.Instructions.Where(it=>it.OpCode==OpCodes.Ldc_R4)){
  var v=(float)i.Operand;
  if(v<0 || v==.27f || v==.25f || Math.Abs(v-.2142857f)<.00001f)i.Operand=v*k18;
  else if(v==0 || v==.46f || v==.3f || v==1.72f)i.Operand=v*k18-.64f;
 }
 var height=steps.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_R4 && (float)i.Operand==1.8f);
 var mulHeight=steps.Body.Instructions.Single(i=>i.Offset==0x5c);
 if(mulHeight.OpCode!=OpCodes.Mul)throw new Exception("stairs");
 height.OpCode=OpCodes.Nop;height.Operand=null;
 add(steps,mulHeight,"StairHeight");
 mulHeight.OpCode=OpCodes.Nop;
 // Keep the contact points, service targets and visual main legs together.
 var layout17=method("PlaneLayout",".cctor");
 foreach(int at17 in new[]{0x5eb,0x606}){
  var z17=layout17.Body.Instructions.Single(i=>i.Offset==at17);
  if(z17.OpCode!=OpCodes.Ldc_R4 || (float)z17.Operand!=2.6f)throw new Exception("Main gear");
  z17.Operand=1.5f;
 }
 var kit17=method("ServiceDirector","OnStartServer");
 var begin17=kit17.Body.Instructions.First();
 kit17.InsertBefore(begin17,kit17.Create(OpCodes.Ldarg_0));
 add(kit17,begin17,"SingleBook");
 var seatYaw=method("PlayerSeating","get_YawLimit");
 var yawEnd=seatYaw.Body.Instructions.Last();
 seatYaw.InsertBefore(yawEnd,seatYaw.Create(OpCodes.Ldarg_0));
 add(seatYaw,yawEnd,"PilotViewLimit");
 var look17=method("PlayerLook","Update");
 var set17=look17.Body.Instructions.Single(i=>i.Offset==0xbe7);
 if(((MethodReference)set17.Operand).Name!="set_localRotation"||look17.Body.Variables[46].VariableType.Name!="Transform")throw new Exception("camera rig");
 var after17=set17.Next;
 look17.InsertBefore(after17,look17.Create(OpCodes.Ldloc,look17.Body.Variables[46]));
 add(look17,after17,"LevelCamera");
 var avatar17=method("PlayerAvatar","LateUpdate");
 var root17=avatar17.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="rigRoot");
 var before17=avatar17.Body.Instructions.First();
 avatar17.InsertBefore(before17,avatar17.Create(OpCodes.Ldarg_0));
 avatar17.InsertBefore(before17,avatar17.Create(OpCodes.Ldfld,root17));
 add(avatar17,before17,"RestoreAvatar");
 var record17=avatar17.Body.Instructions.Single(i=>i.Offset==0x2aa);
 if(((MethodReference)record17.Operand).Name!="RecordDrawnRoot" || avatar17.Body.Variables[0].VariableType.Name!="PlayerNet")throw new Exception("avatar root");
 avatar17.InsertBefore(record17,avatar17.Create(OpCodes.Ldarg_0));
 avatar17.InsertBefore(record17,avatar17.Create(OpCodes.Ldfld,root17));
 avatar17.InsertBefore(record17,avatar17.Create(OpCodes.Ldloc_0));
 add(avatar17,record17,"LevelAvatar");
 // Supply prompt content before the game's own sizing, positioning and animation.
 var zoomFocus=method("PlayerLook","UpdateFocus");
 var zoomReads=zoomFocus.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldsfld && ((FieldReference)i.Operand).Name=="FocusZoom").ToArray();
 if(zoomReads.Length!=3)throw new Exception("focus zoom");
 var baseFov=zoomFocus.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="fovUnzoomed");
 foreach(var read in zoomReads){
  var after=read.Next;
  zoomFocus.InsertBefore(after,zoomFocus.Create(OpCodes.Ldarg_0));
  zoomFocus.InsertBefore(after,zoomFocus.Create(OpCodes.Ldfld,baseFov));
  add(zoomFocus,after,"FocusScale");
 }
 LongBranches(zoomFocus);
 var setPrompt=method("PromptWidget","SetPrompt");
 foreach(int capOffset in new[]{0x71,0x84}){
  var capRead=setPrompt.Body.Instructions.Single(i=>i.Offset==capOffset);
  if(((MethodReference)capRead.Operand).Name!="get_Cap")throw new Exception("prompt key");
  var after=capRead.Next;
  setPrompt.InsertBefore(after,setPrompt.Create(OpCodes.Ldarg_1));
  add(setPrompt,after,"PromptKey");
 }
 LongBranches(setPrompt);
 var prompt=method("PromptWidget","Tick");
 var promptAt=prompt.Body.Instructions.Single(i=>i.Offset==0x76);
 var promptType=prompt.Body.Method.DeclaringType;
 var capField=promptType.NestedTypes.Single(t=>t.Name=="Line").Fields.Single(f=>f.Name=="cap");
 if(promptAt.Previous.OpCode!=OpCodes.Stloc_S || prompt.Body.Variables[5].VariableType.Name!="String")
  throw new Exception("prompt layout");
 foreach(string line in new[]{"primary","alt"}){
  prompt.InsertBefore(promptAt,prompt.Create(OpCodes.Ldarg_0));
  prompt.InsertBefore(promptAt,prompt.Create(OpCodes.Ldfld,promptType.Fields.Single(f=>f.Name==line)));
  prompt.InsertBefore(promptAt,prompt.Create(OpCodes.Ldfld,capField));
 }
 foreach(int local in new[]{5,4,6})
  prompt.InsertBefore(promptAt,prompt.Create(OpCodes.Ldloca_S,prompt.Body.Variables[local]));
 add(prompt,promptAt,"PilotPrompt");

 // Append to the selected provider after the stock eight-chip limit.
 var ask=method("ControlDeck","Ask");
 // Supply the camera's native chips after the HUD visibility checks, even
 // when no pilot provider is active (e.g. walking outside the aircraft).
 var providers=ask.Body.Instructions.Single(i=>i.Offset==0x61);
 var visibleBranch=ask.Body.Instructions.Single(i=>i.Offset==0x52);
 if(visibleBranch.Operand!=providers || ((MethodReference)providers.Operand).Name!="get_Entries")
  throw new Exception("camera controls");
 var cameraStart=ask.Create(OpCodes.Ldarg_0);
 visibleBranch.Operand=cameraStart;
 ask.InsertBefore(providers,cameraStart);
 ask.InsertBefore(providers,ask.Create(OpCodes.Ldfld,ask.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="chips")));
 add(ask,providers,"CameraChips");
 ask.InsertBefore(providers,ask.Create(OpCodes.Brfalse,providers));
 ask.InsertBefore(providers,ask.Create(OpCodes.Ldc_I4_1));
 ask.InsertBefore(providers,ask.Create(OpCodes.Ret));
 var chipCount=ask.Body.Instructions.Single(i=>i.Offset==0x175);
 if(((MethodReference)chipCount.Operand).Name!="get_Count" || ((FieldReference)chipCount.Previous.Operand).Name!="chips")
  throw new Exception("control deck");
 ask.InsertBefore(chipCount,ask.Create(OpCodes.Dup));
 add(ask,chipCount,"PilotChips");
 var widget=ask.Body.Method.DeclaringType.NestedTypes.Single(t=>t.Name=="DeckWidget");
 // Refresh once on F10 transitions, bypass the label cooldown for new
 // rows, and hold the word animation between its fade-in and fade-out.
 Func<string,ILProcessor> deckMethod=n=>widget.Methods.Single(m=>m.Name==n).Body.GetILProcessor();
 var deckTick=deckMethod("Tick");
 var lift=deckTick.Body.Instructions.Single(i=>i.Offset==0x30);
 if(((MethodReference)lift.Operand).Name!="set_Lift")throw new Exception("deck margin");
 add(deckTick,lift,"DeckBottom");
 var refreshWords=deckTick.Body.Instructions.Single(i=>i.Offset==0xa2);
 if(((VariableDefinition)refreshWords.Operand).Index!=4)throw new Exception("deck language");
 add(deckTick,refreshWords,"RefreshPilotWords");
 var showWord=deckMethod("ShowWord");
 var forceWord=showWord.Body.Instructions.Single(i=>i.Offset==0x16);
 if(forceWord.OpCode!=OpCodes.Ldarg_3)throw new Exception("deck cooldown");
 add(showWord,forceWord.Next,"ShowPilotWords");
 var fade=deckMethod("StepWord");
 var age=fade.Body.Instructions.Single(i=>i.Offset==0x16);
 if(age.OpCode!=OpCodes.Stloc_0 || age.Previous.OpCode!=OpCodes.Sub)throw new Exception("deck timing");
 add(fade,age,"PilotWordAge");
 LongBranches(deckTick);LongBranches(fade);LongBranches(showWord);
 var assign=widget.Methods.Single(m=>m.Name=="Assign").Body.GetILProcessor();
 var sprite=assign.Body.Instructions.Single(i=>i.Offset==0x93);
 if(((MethodReference)sprite.Operand).Name!="set_sprite")throw new Exception("deck icon");
 assign.InsertBefore(sprite,assign.Create(OpCodes.Ldarg_2));
 assign.InsertBefore(sprite,assign.Create(OpCodes.Ldfld,(FieldReference)assign.Body.Instructions.Single(i=>i.Offset==2).Operand));
 add(assign,sprite,"PilotIcon");
 var place=widget.Methods.Single(m=>m.Name=="Place").Body.GetILProcessor();
 var least=place.Body.Instructions.Single(i=>i.Offset==0x11b);
 if(((MethodReference)least.Previous.Operand).Name!="Least")throw new Exception("deck scale");
 place.InsertBefore(least,place.Create(OpCodes.Ldarg_S,place.Body.Method.Parameters[3]));
 add(place,least,"DeckMinimum");
 var word=widget.Methods.Single(m=>m.Name=="ShowWord").Body.Instructions.Single(i=>i.Offset==0x57);
 if(((MethodReference)word.Operand).FullName!="System.String Mayday.Loc::T(System.String)")throw new Exception("deck label");
 word.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="DeckWord"));
 foreach(var il in new[]{ask,prompt,place})LongBranches(il);
 // Run the entire tower construction block twice, including night windows,
 // collision, radar and beacon. Leave the primary tower in the original slot.
 var buildings=a.GetTypes().Single(t=>t.Name=="<PlaceBuildings>d__117").Methods.Single(m=>m.Name=="MoveNext").Body.GetILProcessor();
 Func<int,Instruction> atTower=n=>buildings.Body.Instructions.Single(i=>i.Offset==n);
 if(((MethodReference)atTower(0x683).Operand).Name!="Spawn" || ((MethodReference)atTower(0x74a).Operand).Name!="AddSpinner")
  throw new Exception("tower construction");
 var mainTower=new VariableDefinition(a.TypeSystem.Boolean);
 buildings.Body.Variables.Add(mainTower);
 var spawnTower=atTower(0x663);
 buildings.InsertBefore(spawnTower,buildings.Create(OpCodes.Ldc_I4_0));
 buildings.InsertBefore(spawnTower,buildings.Create(OpCodes.Stloc,mainTower));
 foreach(int site in new[]{0x676,0x6b5}){
  var next=atTower(site).Next;
  buildings.InsertBefore(next,buildings.Create(OpCodes.Ldloc,mainTower));
  add(buildings,next,"TowerSite");
 }
 add(buildings,atTower(0x688),"ScaleTower");
 add(buildings,atTower(0x6b5),"TowerBounds");
 var towerEnd=atTower(0x751);
 buildings.InsertBefore(towerEnd,buildings.Create(OpCodes.Ldloc,mainTower));
 buildings.InsertBefore(towerEnd,buildings.Create(OpCodes.Brtrue,towerEnd));
 buildings.InsertBefore(towerEnd,buildings.Create(OpCodes.Ldc_I4_1));
 buildings.InsertBefore(towerEnd,buildings.Create(OpCodes.Stloc,mainTower));
 buildings.InsertBefore(towerEnd,buildings.Create(OpCodes.Br,spawnTower));
 LongBranches(buildings);
 var night=a.GetTypes().Single(t=>t.Name=="<PlaceLights>d__128").Methods.Single(m=>m.Name=="MoveNext").Body.GetILProcessor();
 var centre=night.Body.Instructions.Single(i=>i.Offset==0x20c);
 centre.OpCode=OpCodes.Call;centre.Operand=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="TowerBounds"));
 night.InsertAfter(centre,night.Create(OpCodes.Stloc_S,night.Body.Variables[4]));
 LongBranches(night);
 // Reset the complaint clock before publishing seatbeltLong and before testing thresholds.
 var beltEnv=method("PassengerDirector","BeltBuildEnv");
 var clockField=beltEnv.Body.Method.DeclaringType.Fields.Single(f=>f.Name=="beltClock");
 var beltFirst=beltEnv.Body.Instructions.First();
 beltEnv.InsertBefore(beltFirst,beltEnv.Create(OpCodes.Ldarg_0));
 beltEnv.InsertBefore(beltFirst,beltEnv.Create(OpCodes.Dup));
 beltEnv.InsertBefore(beltFirst,beltEnv.Create(OpCodes.Ldfld,clockField));
 add(beltEnv,beltFirst,"BeltComplaintClock");
 beltEnv.InsertBefore(beltFirst,beltEnv.Create(OpCodes.Stfld,clockField));
 var beltUpdate=method("PassengerDirector","BeltServerUpdate");
 var clockWrite=beltUpdate.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && i.Operand==clockField);
 add(beltUpdate,clockWrite,"BeltComplaintClock");
 LongBranches(beltUpdate);
 // The passenger mood timer and requests to switch off the sign are separate.
 // Leave BeltHolds, BeltServerSitDown and the physical buckle logic untouched.
 var mood=method("Passenger","BeltCabinTick");
 var moodStart=mood.Body.Instructions.First();
 add(mood,moodStart,"ProtectBelts");
 mood.InsertBefore(moodStart,mood.Create(OpCodes.Brfalse,moodStart));
 mood.InsertBefore(moodStart,mood.Create(OpCodes.Ret));
 var wants=method("Passenger","CbPickWant");
 var beltWant=wants.Body.Instructions.Single(i=>i.Offset==0x277);
 if(((FieldReference)beltWant.Operand).Name!="seatbelt")throw new Exception("belt requests");
 add(wants,beltWant.Next,"BeltComplaintAllowed");
 LongBranches(wants);
 // Leave the passenger cabin, galley and emergency lights on their original circuits.
 var cabinLight=method("CabinLights","Update");
 var cockpitLevel=cabinLight.Body.Instructions.Single(i=>i.Offset==0x365);
 if(((VariableDefinition)cockpitLevel.Operand).Index!=21)throw new Exception("cockpit light");
 var deckLevel=a.ImportReference(mod.GetType("CrewOps").Methods.Single(m=>m.Name=="DeckLightLevel"));
 cockpitLevel.OpCode=OpCodes.Call;cockpitLevel.Operand=deckLevel;
 foreach(int lightOffset in new[]{0x597,0x5b8}){
  var field=cabinLight.Body.Instructions.Single(i=>i.Offset==lightOffset);
  if(((FieldReference)field.Operand).Name!="level" || field.Previous.OpCode!=OpCodes.Ldarg_0)throw new Exception("cockpit emission");
  field.Previous.OpCode=OpCodes.Nop;field.OpCode=OpCodes.Call;field.Operand=deckLevel;
 }
 var bulb=cabinLight.Body.Instructions.Single(i=>i.Offset==0x295);
 if(cabinLight.Body.Variables[18].VariableType.Name!="Light")throw new Exception("cabin bulb");
 cabinLight.InsertBefore(bulb,cabinLight.Create(OpCodes.Ldloc_S,cabinLight.Body.Variables[18]));
 add(cabinLight,bulb,"LimitSalonLight");
 LongBranches(cabinLight);
 var interior=method("CabinLighting","LateUpdate");
 var factor=interior.Body.Instructions.Single(i=>i.Offset==0x22f);
 if(factor.OpCode!=OpCodes.Mul || interior.Body.Variables[20].VariableType.Name!="Light")throw new Exception("interior light");
 interior.InsertBefore(factor,interior.Create(OpCodes.Ldloc_S,interior.Body.Variables[20]));
 add(interior,factor,"InteriorLevel");
 LongBranches(interior);
 // The ledger sends a stable key. Resolve the reason in each player's own language.
 foreach(string lookup in new[]{"Has","T"}){
  var loc=a.Types.Single(t=>t.FullName=="Mayday.Loc").Methods.Single(m=>m.Name==lookup && m.Parameters.Count==1).Body.GetILProcessor();
  var begin=loc.Body.Instructions.First();
  var missing=loc.Create(OpCodes.Pop);
  loc.InsertBefore(begin,loc.Create(OpCodes.Ldarg_0));
  add(loc,begin,"SafetyReason");
  loc.InsertBefore(begin,loc.Create(OpCodes.Dup));
  loc.InsertBefore(begin,loc.Create(OpCodes.Brfalse,missing));
  if(lookup=="Has"){
   loc.InsertBefore(begin,loc.Create(OpCodes.Pop));
   loc.InsertBefore(begin,loc.Create(OpCodes.Ldc_I4_1));
  }
  loc.InsertBefore(begin,loc.Create(OpCodes.Ret));
  loc.InsertBefore(begin,missing);
 }
 // Follow the stock ledger feed even when another transaction occupies its first row.
 var feed=method("MoneyWidget","PlaceWhy");
 var moneyFields=feed.Body.Method.DeclaringType.Fields;
 var afterBottom=feed.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && ((FieldReference)i.Operand).Name=="whyBottom").Next;
 if(feed.Body.Variables[3].VariableType.Name!="Single")throw new Exception("money feed");
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldarg_0));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldfld,moneyFields.Single(f=>f.Name=="whyRoot")));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldloc_3));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldloc_2));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldarg_0));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldfld,moneyFields.Single(f=>f.Name=="whyBottom")));
 feed.InsertBefore(afterBottom,feed.Create(OpCodes.Ldsfld,moneyFields.Single(f=>f.Name=="PlateCol")));
 add(feed,afterBottom,"DrawSafetyWarnings");
 LongBranches(feed);
 a.Write("ops-build.dll");
 var check=ModuleDefinition.ReadModule("ops-build.dll",opts);
 int count=0;
 foreach(var t in check.Types.Where(t=>t.Name=="StandRoute"||t.Name=="AirportPaving"||t.Name=="TakeoffPlanner"||t.Name=="MoneyWidget"||t.Name=="PassengerDirector"||t.Name=="Loc"||t.Name=="CabinLights"||t.Name=="CabinLighting"||t.Name=="HotWaterMachine"||t.Name=="ToiletStation"||t.Name=="PlayerSeating"||t.Name=="PlayerLook"||t.Name=="PlayerAvatar"||t.Name=="ServiceDirector"||t.Name=="Item"||t.Name=="DrinkTrolley"||t.Name=="PlayerTumble"||t.Name=="PaxGeo"||t.Name=="DayInfo"||t.Name=="Passenger"||t.Name=="PlayerEnvironment"||t.Name=="MainMenuScreen"||t.Name=="BirdFlocks"||t.Name=="WorldNet"||t.Name=="PlaneExteriorLights"||t.Name=="FlightStripWidget"||t.Name=="FridgeStation"||t.Name=="DoorSystem"||t.Name=="JuiceBumps"||t.Name=="PhotoMode"||t.Name=="GameInput"||t.Name=="CockpitInstruments"||t.Name=="ExteriorAnimator"||t.Name=="LavSystem"||t.Name=="FlightSim"||t.Name=="FlightManualContent"||t.Name=="WorldManager"||t.Name=="PlaneFlight"))
 foreach(var m in t.Methods.Where(m=>m.HasBody))foreach(var i in m.Body.Instructions){
 if(i.Operand is MethodReference f && f.DeclaringType.Name=="CrewOps" && f.Resolve()!=null)count++;
 if((i.OpCode.OperandType==OperandType.InlineBrTarget || i.OpCode.OperandType==OperandType.ShortInlineBrTarget) && i.Operand==null)throw new Exception(m.Name);}
 foreach(var t in check.GetTypes().Where(t=>t.Name=="ControlDeck"||t.Name=="DeckWidget"||t.Name=="PromptWidget"||t.Name=="<PlaceBuildings>d__117"||t.Name=="<PlaceLights>d__128"))
 foreach(var m in t.Methods.Where(m=>m.HasBody))foreach(var i in m.Body.Instructions){
  if(i.Operand is MethodReference f && f.DeclaringType.Name=="CrewOps" && f.Resolve()!=null)count++;
  if((i.OpCode.OperandType==OperandType.InlineBrTarget || i.OpCode.OperandType==OperandType.ShortInlineBrTarget) && i.Operand==null)throw new Exception(m.Name);}
 if(count!=137)throw new Exception("calls "+count);Console.WriteLine("OK");
 }}














