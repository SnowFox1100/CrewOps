exec(open('build/edit20.py',encoding='utf-8').read().split('for f in')[0])
edit('Cockpit20.cs','return opening && cabin && (cabin.IsOpen(DoorId.Cockpit)||Mathf.Abs(cabin.CockpitDoorAngle)>.1f);','return cabin && DeckRules.FridgeBlocked(opening,cabin.IsOpen(DoorId.Cockpit),cabin.CockpitDoorAngle);')
edit('Cockpit20.cs','renderer.sharedMaterial=surface;','''var fx=Object.FindFirstObjectByType<RampFx>(FindObjectsInactive.Include);
  renderer.sharedMaterial=fx && fx.beaconMaterial ? fx.beaconMaterial : surface;''')
edit('Cockpit20.cs','x,-.215f,-.032f','x,-.215f,-.025f')
edit('Cockpit20.cs','Request((byte)(31+i+(stop?2:0)));','Request(DeckRules.KeyCommand(i,stop));')
edit('Cockpit20.cs','int i=(id-31)%2;','int i=DeckRules.KeyEngine(id);')
edit('Cockpit20.cs','if(id>=33){','if(DeckRules.KeyStop(id)){')
edit('DeckRules.cs',' public static bool HoseHeld',''' public static bool FridgeBlocked(bool opening,bool cockpitOpen,float angle){
  return opening && (cockpitOpen || Math.Abs(angle)>.1f);
 }
 public static byte KeyCommand(int engine,bool stop){return (byte)(31+engine+(stop?2:0));}
 public static int KeyEngine(byte command){return (command-31)%2;}
 public static bool KeyStop(byte command){return command>=33;}
 public static bool HoseHeld''')
edit('DeckTests.cs','  Check(DeckRules.DefaultLights==7);','''  Check(DeckRules.FridgeBlocked(true,true,0));
  Check(DeckRules.FridgeBlocked(true,false,-32));
  Check(!DeckRules.FridgeBlocked(true,false,0));
  Check(!DeckRules.FridgeBlocked(false,true,90));
  for(int engine=0;engine<2;engine++)foreach(bool stop in new[]{true,false}){
   byte id=DeckRules.KeyCommand(engine,stop);
   Check(id>=31 && id<=34 && DeckRules.KeyEngine(id)==engine && DeckRules.KeyStop(id)==stop);
  }
  Console.WriteLine("Fridge interlock and individual engine commands OK");
  Check(DeckRules.DefaultLights==7);''')
