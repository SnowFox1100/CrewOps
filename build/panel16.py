from pathlib import Path
p=Path('Deck10.cs');s=p.read_text()
def sub(a,b,c=''):
 global s
 i=s.index(a);j=s.index(b,i);s=s[:i]+c+s[j:]
sub(' static Transform[] toggles',' static readonly string[] lampNames')
sub(' static Transform LampSwitch',' static void MoveControl')
sub('  foreach(var pocket','\n }\n static void Arrange')
s=s.replace('focus,marked,apLever','focus,marked').replace('  for(int i=0;i<5;i++)toggles[i]=LampSwitch(i);','  MoveManuals();MountHorn();')
sub('    apLever=Node','   }\n   if(ctrl.name=="BeltButton"', '''    foreach(var r in ctrl.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
    var aim=ctrl.GetComponent<BoxCollider>();
    if(aim){aim.center=new Vector3(0,0,.03f);aim.size=new Vector3(.135f,.16f,.12f);}
''')
s=s.replace('  if(panel.buttons!=null)','  StockPanel(front);\n  if(panel.buttons!=null)')
sub('  if(apLever)','  if(autopilotInfo)', '''  if(auto16!=null)auto16.Show(aircraft.ApEngaged);
  if(lock16!=null)lock16.Show(locked);
  if(call16)call16.localPosition=new Vector3(-.104f,-.012f,PublicAddress.IsHolder(PlayerNet.Local.netId)?-.014f:-.021f);
''')
sub('   var stem=toggles','   if(seated', '''   var sw=lamps16[i];if(sw==null)continue;
   sw.Show(on);
''')
s=s.replace('Hint(stem,','Hint(sw.root,')
p.write_text(s)
p=Path('Systems.cs');s=p.read_text()
sub('   string[] captions=', '    knobs[i]=Mark', '''   for(int i=0;i<2;i++){
    float x=(i-1)*.104f;
''')
s=s.replace('new Vector3(x,-.013f,-.043f)','new Vector3(x,.044f,-.014f)').replace('knobs[1].text=!linked?"ТАБ":locked?"ЗАПЕРТО":"ОТКР";','knobs[1].text=locked?"ЗАПЕРТО":"ЗАМОК";')
p.write_text(s)
