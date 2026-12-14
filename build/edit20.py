from pathlib import Path
def edit(f,a,b):
 p=Path(f);s=p.read_text(encoding='utf-8');assert s.count(a)>0,a;p.write_text(s.replace(a,b),encoding='utf-8')
for f in ['Build.Local.ps1','Build.ps1']:edit(f,'Ramp19.cs Revision17.cs','Ramp19.cs Cockpit20.cs Revision17.cs')
for f in ['Ops.cs','README.md']:edit(f,'0.19','0.20')
edit('README.md','Backup-0.18','Backup-0.19')
edit('README.md','## Проверка в игре','''## Проверка в игре

- В Crew Ops 0.20 удерживать взаимодействие на «ДВИГ 1» или «ДВИГ 2» для запуска или остановки отдельного двигателя. K сохраняет штатное общее управление. Проверить оба порядка запуска и индикацию на клиенте.
- Проверить свечение стояночного тормоза, кнопку ремней и открытие двери с обеих сторон при открытых дверцах холодильника. После полного закрытия двери кабины обе дверцы снова доступны.''')
edit('Deck10.cs','MoveControl(key.transform,upper,.125f,-.233f,"ЗАПУСК",.084f);','MountKeys(key);')
edit('Deck10.cs','if(ctrl.name=="BeltButton")MoveControl(ctrl.transform,upper,.033f,-.233f,"РЕМНИ",.083f);','''if(ctrl.name=="BeltButton"){
    MoveControl(ctrl.transform,upper,.011f,-.229f,"РЕМНИ",.062f);
    ctrl.transform.localScale=Vector3.one*(.56f/ctrl.transform.parent.lossyScale.x);
   }''')
edit('Deck10.cs','  Update11(view,accessible);','  UpdateKeys(view,accessible);\n  Update11(view,accessible);')
edit('CrewNet.cs','   if(id==25&&Avionics)','   if(id>=31&&id<=34)EngineKeyAction(user,id);\n   if(id==25&&Avionics)')
p=Path('New11.cs');s=p.read_text(encoding='utf-8');p.write_text(s[:s.index('  red=Box(')]+'  MountBrakeLight();\n'+s[s.index('  foreach(var t in panel.transform.root',s.index('  red=Box(')):],encoding='utf-8')
edit('New11.cs','  red.gameObject.SetActive(on);','  ShowBrakeLight(on);')
edit('Install.cs',' var ramp=method("DoorSystem","AnimateRamp");',''' // One server-side interlock covers player actions and forced openings.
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
 var ramp=method("DoorSystem","AnimateRamp");''')
edit('Install.cs','t.Name=="DoorSystem"||','t.Name=="FridgeStation"||t.Name=="DoorSystem"||')
edit('Install.cs','count!=40','count!=42')
