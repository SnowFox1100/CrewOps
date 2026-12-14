from pathlib import Path
def edit(name,a,b):
 p=Path(name);s=p.read_text(encoding="utf-8");assert a in s,a;p.write_text(s.replace(a,b),encoding="utf-8")
for f in ['Build.ps1','Build.Local.ps1']:edit(f,'Ops.cs Revision17.cs','Ops.cs Ramp19.cs Revision17.cs')
for f in ['Ops.cs','README.md']:edit(f,'0.18','0.19')
edit('README.md','Backup-0.17','Backup-0.18')
edit('README.md','## Проверка в игре','''## Проверка в игре

- Ramp19.cs управляет выдвижной секцией грузовой рампы. Проверить выпуск после остановки створки, проход через стык, закрытие и смену направления на полпути. Повторить с купленным конвейером и проверить подхват багажа у нижнего края на хосте и клиенте.''')
p=Path('Revision16.cs');s=p.read_text(encoding='utf-8');s=s[:s.index('  if(!cabin)return;\n  if(!rampLeaf)')]+' }\n}\n';p.write_text(s.replace(' static Transform rampLeaf;\n static Vector3 rampScale;\n',''),encoding='utf-8')
edit('Install.cs',' var toggle=method("DoorSystem","ServerToggle");',''' var ramp=method("DoorSystem","AnimateRamp");
 var startRamp=ramp.Body.Instructions.First();
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_0));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_2));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ldarg_3));
 add(ramp,startRamp,"SlideRamp");
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Brfalse,startRamp));
 ramp.InsertBefore(startRamp,ramp.Create(OpCodes.Ret));
 var toggle=method("DoorSystem","ServerToggle");''')
edit('Install.cs','count!=39','count!=40')
p=Path('DeckRules.cs');s=p.read_text(encoding="utf-8").split(' // Lowest point')[0];p.write_text(s+''' public const float LeafLength=4.8f, SlideDrop=.018f, TipDepth=.048f;
 public static readonly float SlideLength=(float)((Floor+Lift-(SlideDrop+TipDepth)*Math.Cos(20.6*Math.PI/180))/Math.Sin(20.6*Math.PI/180)-LeafLength);
 public static float SlideStep(float phase,bool open,bool settled,float dt){
  if(!settled)return 0;
  return Math.Min(1f,Math.Max(0f,phase+Math.Max(0f,dt)*(open?1f/.95f:-1f/.7f)));
 }
}
''',encoding='utf-8')
edit('DeckTests.cs','''  Check(DeckRules.Extension(0)==1);
  Check(Math.Abs(DeckRules.Extension(1)*1.77875f-2.44f)<.001f);''','''  Check(DeckRules.SlideStep(0,true,false,2)==0);
  float phase=DeckRules.SlideStep(0,true,true,.475f);
  Check(Math.Abs(phase-.5f)<.001f);
  Check(DeckRules.SlideStep(phase,false,true,.2f)<phase);
  Check(DeckRules.SlideStep(phase,true,true,1)==1);
  Check(DeckRules.SlideStep(1,false,true,.71f)==0);
  Check(DeckRules.SlideStep(1,true,false,.01f)==0);
  double slope=20.6*Math.PI/180;
  Check(DeckRules.SlideLength>1.8 && DeckRules.SlideLength<2);
  Check(Math.Abs((4.8+DeckRules.SlideLength)*Math.Sin(slope)+.066*Math.Cos(slope)-2.44)<.001);
  Console.WriteLine("Ramp sequencing, reversal and ground contact OK");''')
