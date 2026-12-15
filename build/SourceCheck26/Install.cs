using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class Install {
 static void StairConstant(ILProcessor body,int offset,float expected,float value){
  var op=body.Body.Instructions.Single(i=>i.Offset==offset);
  if(op.OpCode!=OpCodes.Ldc_R4 || Math.Abs((float)op.Operand-expected)>.00001f)
   throw new Exception(body.Body.Method.Name+" stair constant "+offset);
  op.Operand=value;
 }
 static void Main(string[] args){
 var r=new DefaultAssemblyResolver();r.AddSearchDirectory(args[0]);
 var opts=new ReaderParameters{AssemblyResolver=r};
 var mod=ModuleDefinition.ReadModule("CrewOps.dll",opts);
 foreach(var m in mod.GetMemberReferences())if(m.Resolve()==null)throw new Exception(m.FullName);
 var a=ModuleDefinition.ReadModule("patched.dll",opts);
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
 var step=method("PlaneFlight","ServerStep");
 var manualEnd=step.Body.Instructions.Single(i=>i.Offset==0x67c);
 foreach(int acroOffset in new[]{0x622,0x623,0x628,0x629,0x64b,0x64d,0x652,0x654}){
  var src=step.Body.Instructions.Single(i=>i.Offset==acroOffset);
  var clone=step.Create(OpCodes.Nop);clone.OpCode=src.OpCode;clone.Operand=src.Operand;
  step.InsertBefore(manualEnd,clone);
 }
 add(step,manualEnd,"FreeFlight");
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
 // Preserve the game's own splash. PhotoMode already saves and restores the camera.
 var photo=method("PhotoMode","Apply");
 var photoEnd=photo.Body.Instructions.Last();
 if(((MethodReference)photoEnd.Previous.Operand).Name!="set_nearClipPlane")throw new Exception("PhotoMode.Apply");
 photo.InsertBefore(photoEnd,photo.Create(OpCodes.Ldloc_0));
 add(photo,photoEnd,"ApplyFreecam");
 var blocked=method("GameInput","get_Blocked");
 add(blocked,blocked.Body.Instructions.Last(),"CameraBlocksInput");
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
 a.Write("ops-build.dll");
 var check=ModuleDefinition.ReadModule("ops-build.dll",opts);
 int count=0;
 foreach(var t in check.Types.Where(t=>t.Name=="PlayerSeating"||t.Name=="PlayerLook"||t.Name=="PlayerAvatar"||t.Name=="ServiceDirector"||t.Name=="Item"||t.Name=="DrinkTrolley"||t.Name=="PlayerTumble"||t.Name=="PaxGeo"||t.Name=="DayInfo"||t.Name=="Passenger"||t.Name=="PlayerEnvironment"||t.Name=="MainMenuScreen"||t.Name=="BirdFlocks"||t.Name=="WorldNet"||t.Name=="PlaneExteriorLights"||t.Name=="FlightStripWidget"||t.Name=="FridgeStation"||t.Name=="DoorSystem"||t.Name=="JuiceBumps"||t.Name=="PhotoMode"||t.Name=="GameInput"||t.Name=="CockpitInstruments"||t.Name=="ExteriorAnimator"||t.Name=="LavSystem"||t.Name=="FlightSim"||t.Name=="FlightManualContent"||t.Name=="WorldManager"||t.Name=="PlaneFlight"))
 foreach(var m in t.Methods.Where(m=>m.HasBody))foreach(var i in m.Body.Instructions){
 if(i.Operand is MethodReference f && f.DeclaringType.Name=="CrewOps" && f.Resolve()!=null)count++;
 if((i.OpCode.OperandType==OperandType.InlineBrTarget || i.OpCode.OperandType==OperandType.ShortInlineBrTarget) && i.Operand==null)throw new Exception(m.Name);}
 if(count!=43)throw new Exception("calls "+count);Console.WriteLine("OK");
 }}














