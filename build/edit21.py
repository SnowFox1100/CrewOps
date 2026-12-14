from pathlib import Path
def edit(f,a,b):
 p=Path(f);s=p.read_text(encoding="utf-8");assert a in s,a;p.write_text(s.replace(a,b),encoding="utf-8")
def span(f,a,b,r):
 p=Path(f);s=p.read_text(encoding="utf-8");x=s.index(a);y=s.index(b,x);p.write_text(s[:x]+r+s[y:],encoding="utf-8")
for f in ['Build.ps1','Build.Local.ps1']:
 edit(f,'Splash.cs','Freecam21.cs')
 edit(f,r'Assets\*',r'Assets\CrewMusic.pcm')
for f in ['Ops.cs','README.md']:edit(f,'0.20','0.21')
edit('README.md','Backup-0.19','Backup-0.20')
edit('README.md','Splash.cs за логотип.','Freecam21.cs за свободную камеру. Заставка CrewLogo отключена.')
edit('README.md','## Проверка в игре','''## Проверка в игре

- F9 или кнопка свободной камеры в меню Crew Ops. После закрытия меню управлять мышью и WASD, E вверх, Q вниз. Колесо меняет скорость от 0,25 до 60 м/с. F9 возвращает вид игрока. Проверить выход из режима в кресле и пешком.
- На левом потолочном пульте проверить надписи «ЗАПУСК», «ДВИГ 1», «ДВИГ 2» и удержание взаимодействия. Проверить запуск игры без дополнительной заставки.''')
edit('README.md','В Crew Ops 0.21 удерживать','Удерживать')
span('Install.cs',' var splash=','var bump=',''' // Preserve the game's own splash. PhotoMode already saves and restores the camera.
 var photo=method("PhotoMode","Apply");
 var photoEnd=photo.Body.Instructions.Last();
 if(((MethodReference)photoEnd.Previous.Operand).Name!="set_nearClipPlane")throw new Exception("PhotoMode.Apply");
 photo.InsertBefore(photoEnd,photo.Create(OpCodes.Ldloc_0));
 add(photo,photoEnd,"ApplyFreecam");
 var blocked=method("GameInput","get_Blocked");
 add(blocked,blocked.Body.Instructions.Last(),"CameraBlocksInput");
 ''')
span('Install.cs',' var intro=',' var hud=','')
edit('Install.cs','t.Name=="LyngoSplash"','t.Name=="PhotoMode"||t.Name=="GameInput"')
edit('Ops.cs','   if(visible!=MenuUp){','   UpdateFreecam();\n   if(visible!=MenuUp){')
edit('Ops.cs','  PilotHelp();','  if(!freecam)PilotHelp();')
edit('Ops.cs','  if(!map){GUI.depth','  if(PlayerNet.Local && GUI.Button(new Rect(Screen.width-399,8,226,34),freecam||cameraQueued?"F9   Вернуться к игроку":"F9   Свободная камера"))ToggleFreecam();\n  if(!map){GUI.depth')
span('Deck10.cs','  foreach(var key in UnityEngine.Object.FindObjectsByType<IgnitionKey>','  var front=','  MountKeys();\n')
span('Cockpit20.cs',' static void MountKeys(',' static void UpdateKeys(',''' static Transform keySection;
 static void MountKeys(){
  if(keySection && keySection.parent==upper && engineKeys[0] && engineKeys[1])return;
  if(keySection)Object.Destroy(keySection.gameObject);
  keySection=Node(upper,"CrewOps_EngineKeys",Vector3.zero);
  Transform src=null;
  var switches=Object.FindObjectsByType<IgnitionKey>(FindObjectsInactive.Include,FindObjectsSortMode.None);
  foreach(var stock in switches){
   var candidate=stock.key?stock.key:stock.transform.Find("Key");
   if(!candidate)continue;
   foreach(var f in candidate.GetComponentsInChildren<MeshFilter>(true)){
    if(f.sharedMesh && f.GetComponent<MeshRenderer>() && (f.transform==candidate||f.name=="Key")){
     src=f.transform;break;
    }
   }
   if(src)break;
  }
  LabelAt(keySection,"ЗАПУСК",.1095f,-.177f,.112f,.014f);
  for(int i=0;i<2;i++){
   float x=KeyX(i);
   var key=Node(keySection,"ДВИГ "+(i+1),new Vector3(x,-.215f,-.035f));
   // The collar attaches the movable key to the face of the overhead panel.
   var collar=Box(keySection,new Vector3(x,-.215f,-.013f),new Vector3(.033f,.009f,.033f),new Color(.14f,.16f,.19f),PrimitiveType.Cylinder);
   collar.localRotation=Quaternion.Euler(90,0,0);
   if(src){
    var blade=StockMesh(src,key);
    blade.localPosition=Vector3.zero;
    blade.localRotation=Quaternion.identity;
    blade.localScale=Vector3.one*.46f;
    blade.gameObject.layer=key.gameObject.layer;
   }else{
    Box(key,new Vector3(0,0,-.009f),new Vector3(.008f,.011f,.023f),Color.gray);
    Box(key,Vector3.zero,new Vector3(.014f,.037f,.012f),new Color(.82f,.79f,.69f));
   }
   key.localRotation=Quaternion.Euler(0,180,0);
   engineKeys[i]=key;
   LabelAt(keySection,"ДВИГ "+(i+1),x,-.249f,.058f,.012f);
  }
  foreach(var stock in switches){
   stock.transform.position=upper.TransformPoint(new Vector3(.1095f,-.215f,-.015f));
   foreach(var r in stock.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   foreach(var c in stock.GetComponentsInChildren<Collider>(true))c.enabled=false;
  }
  holdingKey=-1;
  Debug.Log("[CrewOps] two engine keys mounted, source="+(src?src.name:"fallback"));
 }
''')
edit('Cockpit20.cs','  var hit=Aim(upper,view,-.032f);','  if(!keySection || !engineKeys[0] || !engineKeys[1])MountKeys();\n  var hit=Aim(upper,view,-.035f);')
edit('DeckRules.cs',' public static bool FridgeBlocked',''' public static float CameraSpeed(float speed,float scroll){
  return (float)Math.Max(.25,Math.Min(60,speed*Math.Pow(1.25,Math.Sign(scroll))));
 }
 public static bool FridgeBlocked''')
edit('DeckTests.cs','  Check(DeckRules.DefaultLights==7);','''  Check(DeckRules.CameraSpeed(4,120)==5 && DeckRules.CameraSpeed(5,-1)==4);
  Check(DeckRules.CameraSpeed(4,0)==4 && DeckRules.CameraSpeed(.25f,-120)==.25f && DeckRules.CameraSpeed(60,1)==60);
  Console.WriteLine("Free camera speed and limits OK");
  Check(DeckRules.DefaultLights==7);''')
