exec(open('build/edits17.py').read().split('for f in')[0])
edit('DeckRules.cs',(' public static float StairsY', ''' public static bool CanReachDeck(bool pilot,bool inside,float z,float y){
  return pilot || (inside && z>14.03f && y>2.2f && y<5.12f);
 }
 public static bool HoseHeld(bool held,uint holder,uint user){
  return held && holder!=0 && holder==user;
 }
 public static byte TrimCode(float trim){return (byte)Math.Max(0,Math.Min(20,10+(int)Math.Round(trim*50)));}
 public static float TrimValue(byte code){return (Math.Min(20,(int)code)-10)*.02f;}
 public static float StairsY'''))
edit('Revision17.cs',('''  if(player.CurrentSeat is PilotSeat)return true;
  var eye=player.EyePosition;
  return Inside(player)&&eye.z<18.9f&&eye.y>2.2f&&eye.y<5.12f&&PlaneLayout.IsInside(eye);''','''  var eye=player.EyePosition;
  return DeckRules.CanReachDeck(player.CurrentSeat is PilotSeat,PlaneLayout.IsInside(eye),eye.z,eye.y);'''),
('truck.Hose==HoseState.Held && truck.Holder!=0 && truck.Holder==user.netId','DeckRules.HoseHeld(truck.Hose==HoseState.Held,truck.Holder,user.netId)'),
('ports.rotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);','ports.rotation=Quaternion.LookRotation(new Vector3(-.105f,1,.027f),Vector3.forward);'))
edit('CrewNet.cs',('trim=(v.pitchTrim-10)*.02f;', 'trim=DeckRules.TrimValue(v.pitchTrim);'),('pitchTrim=(byte)(10+Mathf.RoundToInt(trim*50))','pitchTrim=DeckRules.TrimCode(trim)'),('if(id==8 && !user.IsDead && (Inside(user)||user.CurrentSeat is PilotSeat))','if(id==8 && AtControls(user))'))
edit('Deck10.cs',('if(!inSeat||MenuUp','if(!AtControls(PlayerNet.Local)||MenuUp'))
edit('DeckTests.cs',('  Console.WriteLine("Bank threshold, lamp defaults and ramp geometry OK");','''  Check(DeckRules.CanReachDeck(true,false,0,0));
  Check(DeckRules.CanReachDeck(false,true,15.2f,3.55f));
  Check(!DeckRules.CanReachDeck(false,true,12,3.55f));
  Check(!DeckRules.CanReachDeck(false,false,15.2f,3.55f));
  Check(DeckRules.HoseHeld(true,42,42));
  Check(!DeckRules.HoseHeld(false,42,42));
  Check(!DeckRules.HoseHeld(true,42,43));
  Check(!DeckRules.HoseHeld(true,0,0));
  for(int i=-10;i<=10;i++){
   float trim=i*.02f;
   Check(Math.Abs(DeckRules.TrimValue(DeckRules.TrimCode(trim))-trim)<.00001f);
  }
  Console.WriteLine("Bank, ramps, lights, cockpit access, hose ownership and trim sync OK");'''))
for f in ['Deck10.cs','New11.cs','Instruments.cs','Systems.cs']:
 p=Path(f);s=p.read_text();p.write_text(s.replace('seated','accessible'))
