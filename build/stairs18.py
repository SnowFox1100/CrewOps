exec(open('build/edits17.py').read().split('for f in')[0])
edit('Revision17.cs',('  ports.localScale=Vector3.one*.76f;', '''  ports.localScale=Vector3.one*.76f;
  Box(ports,new Vector3(0,-.045f,.21f),new Vector3(1.11f,.39f,.39f),metal);'''))
edit('Panel16.cs',(' static void MoveManuals(){',''' static void RemoveRightHolder(Transform holder){
  foreach(var socket in holder.GetComponentsInChildren<ItemSocket>(true)){
   if(Mirror.NetworkServer.active && socket.Current is FlightManualItem)socket.ServerConsume();
   socket.allowPlace=false;socket.allowTake=false;socket.enabled=false;
  }
  foreach(var col in holder.GetComponentsInChildren<Collider>(true))col.enabled=false;
  foreach(var r in holder.GetComponentsInChildren<Renderer>(true)){
   r.enabled=false;r.forceRenderingOff=true;
  }
  var mesh=holder.GetComponent<MeshFilter>();
  if(mesh)mesh.sharedMesh=null;
  holder.gameObject.SetActive(false);
 }
 static void MoveManuals(){'''),('''    if(Mirror.NetworkServer.active && socket.Current is FlightManualItem)socket.ServerConsume();
    holder.gameObject.SetActive(false);''','''    RemoveRightHolder(holder);'''))
edit('New11.cs',('   var n=t.name;', '''   var n=t.name;
   if(n=="ManualPocket_R"){RemoveRightHolder(t);continue;}'''))
edit('Deck10.cs',(' static void Conceal(){',''' static void Conceal(){
  // Check respawned books independently of the holder, including checkpoint restores.
  foreach(var book in Object.FindObjectsByType<FlightManualItem>(FindObjectsSortMode.None)){
   if(book.IsHeld)continue;
   if(book.InSocket && book.Socket && book.Socket.name=="ManualSocket_R"){
    if(Mirror.NetworkServer.active)book.Socket.ServerConsume();
    else foreach(var r in book.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
   }
  }'''))
section('Revision16.cs','    // Content is at axle','    fittedStairs=stairs;', '''    // Scale run and rise together so the rotated stair collider is not sheared.
    float k=DeckRules.StairScale;
    content.localScale=new Vector3(k,k,1);
    var grip=stairs.handleLocal;
    stairs.handleLocal=new Vector3(grip.x*k,grip.y*k,grip.z);
    var incline=content.Find("Colliders/Ramp");
    var ramp=incline?incline.GetComponent<BoxCollider>():null;
    if(ramp){
     // The top face meets both the apron and the platform exactly.
     var foot=new Vector3(-3.29f,0,0);
     var top=new Vector3(-1.1f,DeckRules.Floor,0);
     var along=top-foot;
     var normal=new Vector3(-along.y,along.x,0).normalized;
     incline.localRotation=Quaternion.FromToRotation(Vector3.right,along.normalized);
     incline.localPosition=(foot+top)*.5f-normal*.12f;
     ramp.center=Vector3.zero;
     ramp.size=new Vector3(along.magnitude,.24f,1f);
    }
    // Keep the bridge span independent of the longer staircase.
    var plate=stairs.bridgePlate;
    var size=plate.localScale;size.x=1.16f/k;plate.localScale=size;
    var bridge=stairs.bridge as BoxCollider;
    if(bridge&&!bridge.transform.IsChildOf(plate)){
     var ext=bridge.size;ext.x=1.19f/k;bridge.size=ext;
     var center=bridge.center;center.x=ext.x*.5f-bridge.transform.localPosition.x;bridge.center=center;
    }
''')
edit('Install.cs',(' static void Main(string[] args){',''' static void StairConstant(ILProcessor body,int offset,float expected,float value){
  var op=body.Body.Instructions.Single(i=>i.Offset==offset);
  if(op.OpCode!=OpCodes.Ldc_R4 || Math.Abs((float)op.Operand-expected)>.00001f)
   throw new Exception(body.Body.Method.Name+" stair constant "+offset);
  op.Operand=value;
 }
 static void Main(string[] args){'''),(' var height=steps.Body.Instructions.Single', ''' // Scene coordinates are relative to the raised aircraft. Align the NPC path,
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
 foreach(int at in new[]{0x61,0xce})StairConstant(want,at,-4.05f,-4.05f*k18);
 var tread=method("PaxGeo","StairsTopAt");
 foreach(var i in tread.Body.Instructions.Where(it=>it.OpCode==OpCodes.Ldc_R4)){
  var v=(float)i.Operand;
  if(v<0 || v==.27f || v==.25f || Math.Abs(v-.2142857f)<.00001f)i.Operand=v*k18;
  else if(v==0 || v==.46f || v==.3f || v==1.72f)i.Operand=v*k18-.64f;
 }
 var height=steps.Body.Instructions.Single'''))
