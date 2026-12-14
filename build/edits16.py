from pathlib import Path
def edit(f,*pairs):
 p=Path(f);s=p.read_text(encoding="utf-8-sig")
 for a,b in pairs:
  assert a in s,a
  s=s.replace(a,b)
 p.write_text(s,encoding="utf-8")
for f in ['Build.ps1','Build.Local.ps1']:edit(f,('Ops.cs Splash.cs','Ops.cs Revision16.cs Panel16.cs Splash.cs'))
edit('CrewNet.cs',('byte water,waste','byte day,water,waste'),('w.WriteDouble(v.music);','w.WriteDouble(v.music);w.WriteByte(v.day);'),('music=r.ReadDouble()','music=r.ReadDouble(),day=r.ReadByte()'),('lastState=Time.unscaledTime;','if(seenDay!=v.day){seenDay=v.day;ResetLocalDeck();}\n   lastState=Time.unscaledTime;'),('State10{water=(byte)','State10{day=daySerial,water=(byte)'))
edit('Systems.cs',('lights=7;armed=hadAir=false;','ResetLocalDeck();'),('  SyncCrew();','  SyncCrew();\n  AdjustBoarding();'))
edit('Ops.cs',('0.15','0.16'))
edit('New11.cs',('||n=="ManualPocket_L"||n=="ManualPocket_R"',''))
p=Path('Nose.cs')
s=p.read_text();s=s[:s.index('  if(skin){')]+'  // Keep the factory cross section on every hull segment.\n'+s[s.index('  return a;'):]
s=s.replace('Shape(Vector3 a,bool skin)','Shape(Vector3 a)').replace(',skin)',')').replace('float peak=0;', 'float peak=0;bool modified=false;').replace('v[i]=target;', 'modified=true;v[i]=target;').replace('if(peak==0)return false;', 'if(!modified)return nose;')
p.write_text(s)
