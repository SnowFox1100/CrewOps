from pathlib import Path
def edit(f,a,b):
 p=Path(f);s=p.read_text(encoding="utf-8");assert a in s,a;p.write_text(s.replace(a,b),encoding="utf-8")
for f in ['Ops.cs','README.md']:edit(f,'0.21','0.22')
edit('README.md','Backup-0.20','Backup-0.21')
edit('README.md','для запуска или остановки отдельного двигателя.','для запуска. На земле остановка одним нажатием, в воздухе удержанием 1,5 с.')
edit('README.md','После полного закрытия двери кабины обе дверцы снова доступны.','С начала закрытия двери кабины обе дверцы снова доступны. Проверить красный индикатор над ручкой со стороны кухни при запирании и отпирании. Проверить доступ к журналу с обоих кресел при повороте до 155°.')
edit('DeckRules.cs','public static bool FridgeBlocked(bool opening,bool cockpitOpen,float angle){\n  return opening && (cockpitOpen || Math.Abs(angle)>.1f);','''public static float SeatYaw(float original,bool pilot){return pilot?Math.Max(155f,original):original;}
 public static bool FridgeBlocked(bool opening,bool cockpitOpen){
  return opening && cockpitOpen;''')
edit('DeckTests.cs','''  Check(DeckRules.FridgeBlocked(true,true,0));
  Check(DeckRules.FridgeBlocked(true,false,-32));
  Check(!DeckRules.FridgeBlocked(true,false,0));
  Check(!DeckRules.FridgeBlocked(false,true,90));''','''  Check(DeckRules.FridgeBlocked(true,true));
  Check(!DeckRules.FridgeBlocked(true,false));
  Check(!DeckRules.FridgeBlocked(false,true));
  Check(DeckRules.SeatYaw(90,true)==155 && DeckRules.SeatYaw(90,false)==90);
  Check(DeckRules.SeatYaw(165,true)==165);''')
edit('Install.cs',' var look17=',''' var seatYaw=method("PlayerSeating","get_YawLimit");
 var yawEnd=seatYaw.Body.Instructions.Last();
 seatYaw.InsertBefore(yawEnd,seatYaw.Create(OpCodes.Ldarg_0));
 add(seatYaw,yawEnd,"PilotViewLimit");
 var look17=''')
edit('Install.cs','t.Name=="PlayerLook"||','t.Name=="PlayerSeating"||t.Name=="PlayerLook"||')
edit('Install.cs','count!=42','count!=43')
edit('Cockpit20.cs',' public static void CheckGalley',''' public static float PilotViewLimit(float limit,Mayday.Players.PlayerSeating seat){
  return DeckRules.SeatYaw(limit,seat.IsPilotSeat);
 }
 public static void CheckGalley''')
edit('Cockpit20.cs','cabin.IsOpen(DoorId.Cockpit),cabin.CockpitDoorAngle','cabin.IsOpen(DoorId.Cockpit)')
edit('Cockpit20.cs','   if(GameInput.InteractDown){holdingKey=i;keyStop=stop;keyTime=0;}','''   float duration=IgnitionSystem.HoldFor(stop?IgnitionAction.Off:IgnitionAction.Start);
   if(duration<=0){
    holdingKey=-1;
    Hint(key,(stop?"Остановить":"Запустить")+" двигатель "+(i+1));
    if(GameInput.InteractDown)Request(DeckRules.KeyCommand(i,stop));
    continue;
   }
   if(GameInput.InteractDown){holdingKey=i;keyStop=stop;keyTime=0;}''')
edit('Cockpit20.cs','   float duration=stop?(PlaneTelemetry.OnGround?.35f:IgnitionSystem.OffHoldAir):IgnitionSystem.StartHold;\n','')
edit('Cabin.cs','  if(MenuUp||PlayerNet.Local.IsSeated)return;','  ShowDoorLight(cabin.cockpitLeaf,locked && !open);\n  if(MenuUp||PlayerNet.Local.IsSeated)return;')
edit('New11.cs','selector,brake,red,gearPlate','selector,brake,gearPlate')
p=Path('Cockpit20.cs')
s=p.read_text(encoding='utf-8').split(' static Mesh brakeLens;')[0]
s+=''' // Only the perimeter moves. Keep both handles and the hinge in their stock positions.
 static Mesh fittedLeaf;
 static void FitLeaf(Transform leaf){
  var filter=leaf.GetComponent<MeshFilter>();
  if(!filter || !filter.sharedMesh || filter.sharedMesh==fittedLeaf || !filter.sharedMesh.isReadable)return;
  var mesh=Object.Instantiate(filter.sharedMesh);
  var v=mesh.vertices;
  for(int i=0;i<v.Length;i++){
   if(v[i].x< -1.08f)v[i].x-=.007f;
   else if(v[i].x>-.02f)v[i].x+=.007f;
   if(v[i].y<.03f)v[i].y-=.01f;
   else if(v[i].y>2.48f)v[i].y+=.006f;
  }
  mesh.vertices=v;mesh.RecalculateBounds();
  filter.sharedMesh=fittedLeaf=mesh;
 }
 sealed class RampIndicator {
  public Transform root;
  Mesh lens;
  Color[] lit,dark;
  Light glow;
  public RampIndicator(Transform parent,string name,Vector3 position,float scale,float range,float intensity){
   var factory=typeof(RampFx).GetMethod("LampMesh",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
   lens=Object.Instantiate((Mesh)factory.Invoke(null,null));
   lit=lens.colors;dark=lens.colors;
   for(int i=0;i<lit.Length;i++){
    if(lit[i].a>.3f)continue;
    lit[i]=new Color(1,.025f,.012f,.12f);
    dark[i]=new Color(.23f,.016f,.01f,.9f);
   }
   lens.colors=dark;
   root=Node(parent,name,position);
   root.localRotation=Quaternion.Euler(-90,0,0);
   root.localScale=Vector3.one*scale;
   root.gameObject.AddComponent<MeshFilter>().sharedMesh=lens;
   var renderer=root.gameObject.AddComponent<MeshRenderer>();
   var fx=Object.FindFirstObjectByType<RampFx>(FindObjectsInactive.Include);
   renderer.sharedMaterial=fx && fx.beaconMaterial ? fx.beaconMaterial : surface;
   glow=Node(root,"Свечение",Vector3.up*.21f).gameObject.AddComponent<Light>();
   glow.type=LightType.Point;glow.range=range;glow.intensity=intensity;
   glow.color=Color.red;glow.enabled=false;
  }
  public void Show(bool on){
   if(!glow || glow.enabled==on)return;
   lens.colors=on?lit:dark;
   glow.enabled=on;
  }
  public void Dispose(){
   if(root)Object.Destroy(root.gameObject);
   if(lens)Object.Destroy(lens);
  }
 }
 static RampIndicator brakeLamp,doorLamp;
 static void MountBrakeLight(){
  if(brakeLamp!=null)brakeLamp.Dispose();
  brakeLamp=new RampIndicator(parkPlate,"Фонарь тормоза",new Vector3(.072f,0,-.001f),.235f,.18f,.25f);
 }
 static void ShowBrakeLight(bool on){if(brakeLamp!=null)brakeLamp.Show(on);}
 static void ShowDoorLight(Transform leaf,bool on){
  if(doorLamp==null || !doorLamp.root || doorLamp.root.parent!=leaf){
   if(doorLamp!=null)doorLamp.Dispose();
   FitLeaf(leaf);
   doorLamp=new RampIndicator(leaf,"Индикатор замка",new Vector3(-1.025f,1.093f,.004f),.13f,.095f,.075f);
  }
  doorLamp.Show(on);
 }
}
'''
p.write_text(s,encoding='utf-8')
