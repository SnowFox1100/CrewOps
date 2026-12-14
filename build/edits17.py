from pathlib import Path
def edit(f,*pairs):
 p=Path(f);s=p.read_text(encoding="utf-8-sig")
 for a,b in pairs:
  assert a in s,a
  s=s.replace(a,b)
 p.write_text(s,encoding="utf-8")
def section(f,a,b,new):
 p=Path(f);s=p.read_text();i=s.index(a);j=s.index(b,i);p.write_text(s[:i]+new+s[j:])
for f in ['Build.ps1','Build.Local.ps1']:edit(f,('Ops.cs DeckRules.cs','Ops.cs Revision17.cs DeckRules.cs'))
edit('Panel16.cs',('float side=holder.name=="ManualPocket_L"?-1:1;', '''if(holder.name=="ManualPocket_R"){
    if(Mirror.NetworkServer.active && socket.Current is FlightManualItem)socket.ServerConsume();
    holder.gameObject.SetActive(false);
    continue;
   }'''),('side*.151f,2.325f','0,2.325f'),('Both sockets stay registered, including their return anchors and inventory handlers.','Keep the left socket and its original inventory and return handlers.'))
edit('New11.cs',('bool nose=n=="Gear_Nose";','''bool nose=n=="Gear_Nose";
   if(!nose){
    var pivot=t.localPosition;
    pivot.z=PlaneLayout.MainGear[n=="Gear_Main_L"?0:1].z;
    t.localPosition=pivot;
   }'''))
section('Systems.cs',' static Transform[] plates','  Box(ports,new Vector3(0,0,.098f)', ''' static void BuildPorts(){
  GroundPanel();
''')
section('Systems.cs','  if(armed && hadAir','  if(!levers','')
section('Systems.cs','  if(deck){Handles','  if(!ports)return;', '''  bool accessible=AtControls(local)&&!GameInput.Blocked;
  if(deck){Handles(cam.transform,accessible);Panels(cam.transform,accessible);CabinView(cam.transform,accessible);FlightDeck(cam.transform,accessible);}
''')
edit('Systems.cs',('  AdjustBoarding();','  AdjustBoarding();\n  if(!ports)BuildPorts();'),('   var k=HotWaterMachine.Current;', '''   ServiceWatch();
   if(!Avionics)armed=false;
   if(armed && hadAir && p.OnGroundNow){
    if(!PlaneTelemetry.Crashed && PlaneTelemetry.GroundSpeed>8)svc.spoiler=2;
    armed=false;
   }
   hadAir=!p.OnGroundNow;
   var k=HotWaterMachine.Current;'''),('if(!seated||!Avionics)armed=false;',''),('armed=!armed;', 'Request(25);'),('&&!MenuUp&&!local.IsSeated;', '&&!MenuUp&&!GameInput.Blocked&&NearPorts(local);'),('тормоз":svc.work', 'тормоз":!HasHose(local)?"Возьмите шланг топливозаправщика":svc.work'),('if(over&&Parked()&&GameInput.InteractDown)','if(over&&Parked()&&HasHose(local)&&GameInput.InteractDown)'))
edit('CrewNet.cs',('byte latch,lamps;', 'byte latch,lamps,settings,pitchTrim;'),('w.WriteByte(v.day);','w.WriteByte(v.day);w.WriteByte(v.settings);w.WriteByte(v.pitchTrim);'),('day=r.ReadByte()','day=r.ReadByte(),settings=r.ReadByte(),pitchTrim=r.ReadByte()'),('lastState=Time.unscaledTime;', '''armed=(v.settings&1)!=0;fine=(v.settings&2)!=0;realism=(v.settings>>2)&1;
   trim=(v.pitchTrim-10)*.02f;
   lastState=Time.unscaledTime;'''),('State10{day=daySerial,','State10{day=daySerial,settings=(byte)((armed?1:0)|(fine?2:0)|(realism<<2)),pitchTrim=(byte)(10+Mathf.RoundToInt(trim*50)),'),
('if(!ports||!Parked()||user.IsSeated||Vector3.Distance(user.EyePosition,ports.position)>3.4f)return;', 'if(!Parked()||!NearPorts(user)||!HasHose(user))return;\n   technician=user;'),
('}else if(user==PlaneFlight.FindPilot()||user==PlaneFlight.FindCopilot()){','''}else if(AtControls(user)){
   if(id==25&&Avionics)armed=!armed;
   if(id>=26&&id<=28)trim=id==27?0:Mathf.Clamp(trim+(id-27)*.02f,-.2f,.2f);
   if(id==29)fine=!fine;
   if(id==30)realism=1-realism;'''),('   if(id==7 && aircraft.OnGroundNow && PlaneTelemetry.GroundSpeed>8)svc.spoiler=2;',''))
edit('Deck10.cs',('trim=Mathf.Max(-.2f,trim-.02f);','Request(26);'),('trim=Mathf.Min(.2f,trim+.02f);','Request(28);'),('wasPressedThisFrame)trim=0;', 'wasPressedThisFrame)Request(27);'),('armed=!armed;','Request(25);'))
edit('Ops.cs',('0.16','0.17'),('bool hover=local.CurrentSeat is PilotSeat && !MenuUp', 'bool hover=AtControls(local) && !GameInput.Blocked && !MenuUp'))
section('Ops.cs','    if(i<3)trim=', '   }\n   caps[i]', '    Request((byte)(26+i));\n')
edit('Revision16.cs',('  trim=0;fine=false;', '  technician=null;trim=0;fine=false;'))
