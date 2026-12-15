from scene import *
import csv,json,html,pathlib
from pathlib import Path
src={p.name:p.read_text(encoding="utf-8-sig") for p in Path('.').glob('*.cs')}
assert all(src.values()) and '0.22 active' in src['Ops.cs']
rows=[]
def ref(s):
 if not s:return 'Штатная сцена · level1'
 f,k=s.split('/',1);f+='.cs'
 n=next(i for i,l in enumerate(src[f].splitlines(),1) if k in l)
 return f+'#L'+str(n)
def add(id,name,frame,pos,cmd,desc,code='',kind='мод'):
 rows.append([id,name,frame,pos,cmd,desc,' · '.join(map(ref,code.split('|'))),kind])
def stock(id,name,i,desc,cmd='штатно',kind='игра'):
 par,_,v,_,_=tr[i]
 add(id,name,names[par],nice(v),cmd,names[i]+' · '+desc,'',kind)
U='upper';D='deck';W='сцена';L='levers'
add('L01','Вызов',U,'-.104,-.012,-.021','6 · F8','Чёрная копия R_Button. Отбой, занято или вызов. Центр наведения −.104,−.013. Подпись Y .044. Положение кнопки обновляется каждый кадр.','Panel16/call16=StockMesh|Systems/Громкая связь|Deck10/if(call16)')
add('L02','Замок',U,'0,-.021,-.015','10','Копия Toggle_Ready1 с лампой. Центр наведения 0,−.013. Подпись Y .044. Только изнутри при закрытой двери. Связан с B05.','Panel16/lock16=|Systems/Отпереть|Cabin/id==10')
add('L03','Музыка',U,'.105,-.015,-.014','8','Надпись «ПИЗДЕЦ» / «СТОП». Наведение в системе musicKey, Z −.053. Дальность 2,65 м.','Cabin/musicKey=Node|CrewNet/id==8')
for i,name in enumerate(['Маяк','Строб','БАНО','Посадочные','Рулёжные']):
 add('L0'+str(i+4),name,U,f'{(i-2)*.067:.3f},-.131,-.015',str(20+i)+(' · F6' if i==3 else ''),['Проблесковые маяки','Стробоскопы','Бортовые навигационные огни','Посадочные фары','Рулёжные фары при выпущенном шасси'][i]+'. Тумблер и лампа. Подпись Y −.078, наведение Y −.121. '+('По умолчанию включён.' if i<3 else 'По умолчанию выключен.'),'Panel16/lamps16[i]=|Deck10/var sw=lamps16|New11/bool power=')
for i,n in enumerate(['Щётки','Свет','Ремни']):
 add(['L09','L10','L11'][i],n,U,['-.132,-.233,-.015','-.057,-.233,-.015','.011,-.229,-.015'][i],['штатно','штатно','штатно · 13 / F7'][i],['Toggle_Wiper · стеклоочистители','Toggle_Lights · освещение','BeltButton · табло ремней, масштаб .56. Обновить restPos'][i]+'. MoveControl задаёт мировую позицию через TransformPoint. Подпись выше на .056.','Deck10/static void MoveControl|Deck10/'+('if(ctrl.name=="BeltButton")' if i==2 else 'else MoveControl'),'перенос')
for i in range(2):
 add('L'+str(12+i),'Двиг '+str(i+1),U,['.078,-.215,-.035','.141,-.215,-.035'][i],f'{31+i} / {33+i}','Запуск / остановка. K управляет обоими. Зона ±.028 × ±.026, дальность 3,2 м. Общая надпись «ЗАПУСК» .1095,−.177. Номер Y −.249. Ввод проверяется в upper, модель в CrewOps_EngineKeys.','Cockpit20/float KeyX|Cockpit20/void MountKeys|Cockpit20/void UpdateKeys|Cockpit20/void EngineKeyAction')
for i,n in enumerate(['Трим −','Ноль','Трим +','Точн','Масс']):
 add('R0'+str(i+1),n,D,f'{(i-2)*.061:.3f},-.019,-.018',str(26+i)+[' · −',' · обратная косая',' · =','',''][i],['Триммер −2%','Сброс триммера','Триммер +2%','Точное управление','Учёт массы'][i]+'. Группа caps. Обновлять создание, наведение и анимацию. Строка состояния 0,.026,−.011.','Ops/var cap=caps|Ops/bool hover=AtControls|CrewNet/id>=26')
for i in range(4):
 add('R0'+str(6+i),'Мастер '+str(i+1),D,f'{(i-1.5)*.082:.3f},-.148,-.015','штатно',f'Toggle_Ready{i+1}, рычажок Bat и лампа Lamp_Ready{i+1}. Подпись Y −.092. '+('Модель также используется как образец для света, замка и АП.' if not i else ''),'Deck10/if(id>=2&&id<=5)|Deck10/static void MoveControl','перенос')
stock('H01','Верхний экран',10641,'Центральный экран обзора над лобовым стеклом. Отдельный от трёх дисплеев Crew Ops.','экран','прибор')
stock('H02','Режим экрана',10116,'Кнопка под верхним экраном, связана с его режимом и камерой. Не путать с F9.')
stock('H03','Самолётик',9429,'Подвесной декор у экрана.','декор','декор')
add('H04','Гудок',W,'0,4.065,15.78','штатно','Треугольная ручка на шнуре. Переиспользован HornButton_L, размер коллайдера .31 × .245 × .12, дальность 3,3 м. Старые кнопки обоих штурвалов скрыты.','Panel16/void MountHorn','перенос')
for i,(id,name,pos,mode) in enumerate([('M1','Левый','-1.29,3.376,16.586','Полёт'),('M2','Центр','0,3.576,16.554','Системы'),('M3','Правый','1.29,3.376,16.586','Маршрут')]):
 idx=[0,2,1][i]
 add(id,name+' экран',W,pos,'экран',f'Бортовой дисплей {idx}. При создании «{mode}». '+['Поворот 2°, −23°, 0°.','Масштаб 1,32, без поворота.','Поворот 2°, +23°, 0°.'][i]+' Требуется питание и исправная авионика.','Instruments/public Display(int|Instruments/bool powered=','прибор')
 for j,n in enumerate(['Полёт','Маршрут','Системы']):
  add(id+'abc'[j],n,id,f'{(j-1)*.123:.3f},-.155,-.008','локально', ['Горизонт, скорость в воздухе и относительно земли, высота, вертикальная скорость, AGL, крен или касание.','Дистанция, скорость, пеленг, время до цели и стрелка направления.','РУД обоих двигателей, топливо, гидравлика, обогрев, ремни, сервис и стояночный тормоз.'][j]+' Зона Y −.155 ±.024. Границы по X ±.0615. Шаблон общий для трёх экранов.','Instruments/float x=(k-1)|Instruments/var hit=Aim')
add('P01','Автопилот','front','.128,-.032,-.054','штатно','Тумблер с лампой. Отдельный невидимый ApButton в .128,0,−.053, коллайдер .135 × .16 × .12, дальность 3,2 м. Переносить вместе.','Panel16/auto16=|Deck10/apTarget=ctrl|Deck10/bool targeted','перенос')
add('P02','Статус АП','front','-.066,0,-.049','индикация','Слева от тумблера. Надпись АП ВКЛ или АП ВЫКЛ.','Deck10/autopilotInfo.transform|Deck10/if(autopilotInfo)','прибор')
for id,n,i in [('P03','Радар Л',12513),('P04','Скорость Л',11726),('P05','Топливо',11038),('P06','Авиагоризонт',11297),('P07','Скорость П',11510),('P08','Радар П',10940)]:
 stock(id,n,i,'Штатный прибор. '+('Мод скрывает при отказе навигационного экрана.' if 'Радар' in n else 'Переносить со стрелкой или горизонтом.'),'индикация','прибор')
for i,t in enumerate([10246,11680,11437,12048,12624,10788]):
 stock('F0'+str(i+1),'Лампа '+('Л' if i<3 else 'П')+str(i%3+1),t,'Штатная сигнализация. Проверить видимость за новыми панелями.','штатно','прибор')
stock('P09','Кактус',11741,'Декор справа от центра.','декор','декор')
for i,t in enumerate([10421,10141]):
 stock('Y0'+str(i+1),'Штурвал '+('Л' if not i else 'П'),t,'Опора штурвала. Колесо Wheel смещено на 0,.43,−.671. Учитывать движение и отдельные YokeCollision.')
 stock('S0'+str(i+1),'Кресло '+('Л' if not i else 'П'),[11262,11637][i],'Опора кресла. Для доступности проверять EyeAnchor_Flight и SitAnchor.')
for i,n in enumerate(['Положение шасси','Состояние тормоза']):
 add('C0'+str(i+1),n,'annunciator',f'0,{.06 if i==0 else -.06},-.011','индикация',['ВЫП, УБР или ХОД.','СТОЯН. ТОРМОЗ, ТОРМОЖЕНИЕ или ТОРМОЗ ОТП.'][i]+' Обе строки гаснут без батареи.','New11/var annunciator|New11/gearState.text','прибор')
add('C03','Шасси','gearPlate','-.04,±.073,0','14','Справа от двух строк. Верх УБР, низ ВЫП. Метки X .051. Зона X −.04 ±.084, Y 0 ±.137.','New11/gearPlate=Plate|New11/selector.localPosition|New11/var g=Aim')
for i,name in enumerate(['Закрылки','Щитки']):
 add('C0'+str(i+4),name,L,['-.341','.341'][i]+',.070…−.144,-.016',['4 / 11 · ] / [',"5 / 12 · ' / ;"][i],['Белая ручка. АВТО, УБР, ВЗЛ, ПОС.','Оранжевая ручка. 0, 50, 100%.'][i]+' Первый номер увеличивает, второй уменьшает. Подпись Y .18, статус .132. Отдельные зоны ручки и паза.','Systems/levers=Node|Systems/var face=Aim|CrewNet/id==11')
add('C06','Автощитки',L,'.341,-.249,-.039','25 · F5','Под щитками. Кнопка автовыпуска при касании. Наведение Z −.051, ±.10 × ±.04.','Systems/knobs[2]=Mark|Systems/var autoHit')
for i,t in enumerate([11121,12708]):
 stock('C0'+str(i+7),'РУД '+str(i+1),t,'Общий центр вращения двух моделей. Видимые рукоятки смещены внутри мешей. Сохранить HandTarget и анимацию.')
stock('C09','Реверс R',10716,'Штатная кнопка за РУД. Её модель служит образцом L01. Положение относительно развёрнутого CenterBlock.')
add('C10','Стоян. тормоз','parkPlate','-.04,0,-.081 / -.026','15','Слева и ближе к экипажу относительно R. Две глубины для включённого и выключенного положений. Надпись на самой ручке.','New11/parkPlate=Plate|New11/brake.localPosition=|New11/var b=Aim')
add('C11','Лампа тормоза','parkPlate','.072,0,-.001','индикация','Справа от рычага. Красный фонарь RampFx, масштаб .235.','Cockpit20/brakeLamp=new|New11/ShowBrakeLight(on)','прибор')
add('C12','Руководство',W,'0,2.325,15.198','штатно','На задней стенке консоли между креслами. ManualPocket_L развёрнут на 180°, масштаб .71. Гнездо с дальностью 3,2 м. Правый держатель удалён из использования.','Panel16/void MoveManuals|Revision17/SingleBook','перенос')
add('B04','Дверь кабины',W,'.55,1.8,13.97','9','За креслами. Точка петли Door_Cockpit, открывается к кухне. Наведение по BoxCollider до 2,4 м.','Cabin/void FitDoor|Cabin/void DoorView|Cockpit20/void FitLeaf','перенос')
add('B05','Лампа замка','Door_Cockpit','-1.025,1.093,.004','индикация','На кухонной стороне над ручкой. Связана с L02. Движется вместе с дверью.','Cockpit20/doorLamp=new|Cabin/ShowDoorLight','прибор')
print(len(rows))
out=Path('Cockpit-0.22')
out.mkdir(exist_ok=True)
head=['ID','Элемент','Система XYZ','Позиция XYZ','Команда / клавиша','Функция и связи','Исходник','Тип','Новое место']
with (out/'Cockpit.csv').open('w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f,delimiter=';');w.writerow(head)
 for r in rows:w.writerow(r+[''])
sections=[
('01   Потолок слева','L01 L02 L03/L04 L05 L06 L07 L08/L09 L10 L11 L12 L13'),
('02   Над лобовым стеклом','H01/H02 H03/H04'),
('03   Потолок справа','R01 R02 R03 R04 R05/R06 R07 R08 R09'),
('04   Левое место','P02 P01/F01 F02 F03/M1 P03 P04/M1a M1b M1c/Y01'),
('05   По центру','M2/M2a M2b M2c/P05 P06/C01 C03/C02'),
('06   Правое место','P09/F06 F05 F04/P07 P08 M3/M3a M3b M3c/Y02'),
('07   Левое кресло','S01'),
('08   Консоль между креслами','C04 C07 C08 C05/C10 C11 C09 C06/C12'),
('09   Правое кресло','S02'),
('10   Позади экипажа · вид с кухни','B04 B05')]
seen=[]
def key(i):
 seen.append(i)
 r=next(r for r in rows if r[0]==i)
 return f'<button data-id="{i}" class="{r[7]}"><small>{i}</small>{r[1]}</button>'
plan=''
for title,items in sections:
 plan+='<section><h3>'+title+'</h3>'+''.join('<div class="row">'+''.join(map(key,line.split()))+'</div>' for line in items.split('/'))+'</section>'
assert sorted(seen)==sorted(r[0] for r in rows) and len(set(seen))==len(rows)
def links(s):
 return ' · '.join(f'<a href="../{k}" target="_blank">{k}</a>' if '#L' in k else k for k in s.split(' · '))
table=''.join('<tr id="'+r[0]+'">'+''.join('<td>'+(links(x) if j==6 else html.escape(x))+'</td>' for j,x in enumerate(r))+'<td><input aria-label="Новое место '+r[0]+'" placeholder="Куда?"></td></tr>' for r in rows)
doc="""<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Crew Ops 0.22 · Карта кабины</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1640px;padding:3vw;background:#091621;color:#ecf4fa;font:15px/1.5 system-ui}h1{font-size:clamp(28px,4vw,48px);margin:8px 0;letter-spacing:-.04em}h2{margin:28px 0 8px}h3{margin:0 0 10px;color:#a6c4d9;font-size:14px}p{color:#bed0dc;margin:7px 0 15px}b,a{color:#74e0ce}header{color:#7eddd8;letter-spacing:.13em;font-weight:700}main{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}section,aside,details{background:#102537;border:1px solid #2c4354;border-radius:12px;padding:14px}section:last-child{grid-column:2}button,input{color:inherit;font:inherit;border:1px solid #466579;border-radius:6px;padding:8px;background:#1a364b}button{cursor:pointer;font-size:13px;font-weight:600;line-height:1.3}button:hover,button.sel{outline:2px solid #ffd280;background:#355367}button.edited small:after{content:" ●";color:#ffd280}.row{display:flex;gap:5px;margin:5px 0}.row button{flex:1;min-width:0;padding:7px 2px;overflow-wrap:anywhere}small{display:block;color:#9ebccd;font:12px monospace;margin-bottom:4px}.мод{border-color:#268988}.перенос{border-color:#d19a56}.прибор{background:#0b1c2a;color:#8ee4ff}.декор{color:#a7bac7;background:#132837}aside{margin:12px 0;position:sticky;top:6px;z-index:3;background:#153248;border-left:4px solid #53d9be;box-shadow:0 6px 20px #0005}aside div{margin:4px 0}#note{width:min(360px,100%)}input{background:#091a27;padding:6px 9px}summary{cursor:pointer;color:#a3d8fc;font-weight:600}details{margin-top:12px}.scroll{overflow:auto;max-height:72vh}table{border-collapse:collapse;font-size:13px;width:100%}th,td{text-align:left;padding:9px;vertical-align:top;border-bottom:1px solid #294052}th{position:sticky;top:0;background:#204056}td:first-child{color:#79e0d1;font-weight:700}td:nth-child(4){font:13px monospace;white-space:nowrap}td:nth-child(6){min-width:235px}td input{width:128px}tr:hover{background:#16334a}#save{background:#166358;margin:6px}#count{color:#a7c4d9}code{color:#ffda99} @media(max-width:1140px){main{grid-template-columns:1fr}section:last-child{grid-column:1}aside{position:static}}@media print{body{background:white;color:black;padding:0}main{grid-template-columns:repeat(3,1fr)}section,button,p,small,h3,td,th,a,b,code,summary,header,input{background:white!important;color:black!important;font-size:9pt!important}section{break-inside:avoid;padding:5px}aside,#filter,#save{display:none}.scroll{max-height:none;overflow:visible}td,th{padding:3px;white-space:normal!important;min-width:0!important;overflow-wrap:anywhere}table{table-layout:fixed}td input{width:100%}tr{break-inside:avoid}}
</style>
<header>MAYDAY AIRWAYS　 /　 CREW OPS 0.22　 /　 71 ПОЗИЦИЯ</header>
<h1>Карта кабины пилотов</h1>
<p>Вид из кресел по направлению полёта. В каждом блоке читайте ряды слева направо. На консоли верх схемы ближе к носу. Схема условная, размеры и промежутки не в масштабе. Выберите элемент, чтобы увидеть его координаты и обработчик.</p>
<p><b>Бирюзовая рамка</b> — управление мода　 <code>Охристая</code> — перенесённый штатный узел　 Голубой текст — прибор или индикатор　 Серая рамка — штатный объект или декор.</p>
<aside><b id="heading"></b><div id="info"></div><div id="source"></div><label>Новое место　<input id="note" placeholder="Например, справа от R09"></label></aside>
<main>PLAN</main>
<details open><summary>Как читать координаты и что переносить вместе</summary>
<p>Порядок X, Y, Z. В сцене +X вправо, +Y вверх, +Z к носу. Десятичный разделитель — точка. «Сцена» означает position. Остальные строки используют оси указанного родителя или опорного блока TransformPoint. Это точки привязки, не обязательно центры видимой геометрии.</p>
<p><b>Потолок.</b> upper = (−.907, 4.49, 16.06), deck = (.907, 4.49, 16.06). Наклон −59° по X, масштаб 2.18. Источники Systems.cs → Handles и Ops.cs → Deck. Верхняя панель игры OverheadBezel = (0, 4.744, 16.338), повёрнута. У H03 локальный минус X соответствует правой стороне при взгляде вперёд.</p>
<p><b>Приборная доска.</b> InstrumentPanel = (0, 2.901, 16.578) относительно Cockpit. CenterBlock = (0, .117, .188) внутри InstrumentPanel с разворотом. front = (−.507, 3.676, 16.625). annunciator = (−.122, 3.027, 16.627). gearPlate = (.244, 3.027, 16.627). У M1–M3 вкладки привязаны к своему экрану. Верхняя строка показывает АП, курс, режим или предупреждение.</p>
<p><b>Между креслами.</b> Pedestal = (0, 2.669, 16.412) в Cockpit. levers = (0, 2.77, 16.38), наклон 78°. parkPlate = (−.125, 2.5308, 15.765), наклон 91.4°. Точки глаз кресел по сцене относительно сиденья (0, 1.75, .2).</p>
<p><b>При перестановке.</b> Сначала перемещайте родительский блок. У отдельных кнопок сверяйте модель, подпись, лампу, коллайдер или Aim, а также обновление позиции в каждом кадре. Номера команд относятся к CrewNet.cs → ApplyAction, это не номера мест. Штатные элементы используют собственную логику. Условия доступа проверяются в Revision17.cs → AtControls и DeckRules.cs. F9 — свободная камера, F10 — подсказки, отдельных физических кнопок на панели у них нет.</p>
<p><b>Скрытые узлы.</b> Старые GearButton и Handbrake скрыты, коллайдеры отключены. У NavScreen скрыта графика, код не отключает коллайдеры. Старый ApButton сохраняет ввод. Штатные телефонные трубки отключены, их заменяет L01. У общего ключа скрыты графика и коллайдеры. Красные кнопки гудка убраны со штурвалов. Второй держатель руководства отключён. См. New11.cs → Fit11, Deck10.cs → Conceal / Arrange, Panel16.cs, Cockpit20.cs.</p>
<p>Сверено по исходникам, сцене level1 и игровой сборке. Привязки штатных объектов указаны до анимации. Видимость за перекрывающими панелями, наличие улучшений и доступность из кресел требуют проверки в игре. Ссылки открывают файлы рядом с папкой карты. После #L указан номер строки версии 0.22.</p></details>
<h2>Ведомость перестановки</h2><p>Запишите новое место возле нужного ID. Скачайте CSV до закрытия страницы. Правки существуют только во вкладке и не меняют игру. В выгрузку входят все строки, включая скрытые фильтром.</p>
<input id="filter" placeholder="Поиск по ID, названию, коду"><button id="save">Скачать план CSV</button> <span id="count"></span>
<div class="scroll"><table><thead><tr>HEAD</tr></thead><tbody>TABLE</tbody></table></div>
"""
doc=doc.replace('PLAN',plan).replace('HEAD',''.join('<th>'+v+'</th>' for v in head)).replace('TABLE',table)
doc+=r"""<script>
const by=id=>document.getElementById(id), lines=[...document.querySelectorAll('tbody tr')], keys=[...document.querySelectorAll('[data-id]')];
let chosen;
function pick(btn){
 if(chosen)chosen.classList.remove('sel');
 chosen=btn;chosen.classList.add('sel');
 const r=by(btn.dataset.id), c=[...r.cells].map(x=>x.textContent);
 by('heading').textContent=c[0]+'　'+c[1]+'　 /　'+c[2]+'　('+c[3]+')　 /　'+c[4];
 by('info').textContent=c[5];
 by('source').innerHTML=r.cells[6].innerHTML;
 by('note').value=r.querySelector('input').value;
 if(innerWidth<=1140)document.querySelector('aside').scrollIntoView();
}
keys.forEach(btn=>{
 btn.onclick=()=>pick(btn);
 const input=by(btn.dataset.id).querySelector('input');
 input.oninput=()=>{btn.classList.toggle('edited',!!input.value);if(btn===chosen)by('note').value=input.value};
});
by('note').oninput=e=>{const input=by(chosen.dataset.id).querySelector('input');input.value=e.target.value;input.oninput()};
by('filter').oninput=()=>{
 let n=0;for(const r of lines){r.hidden=!r.textContent.toLowerCase().includes(by('filter').value.toLowerCase());if(!r.hidden)n++}
 by('count').textContent=n+' / '+lines.length;
};
by('save').onclick=()=>{
 const quote=v=>'"'+v.replaceAll('"','""')+'"';
 const data=[document.querySelector('thead tr'),...lines].map(row=>[...row.cells].map(c=>{
 const i=c.querySelector('input');let v=i?i.value:c.textContent;
 if(i&&/^\s*[=+@-]/.test(v))v="'"+v;
 return quote(v);
 }).join(';')).join('\r\n');
 const a=document.createElement('a');a.href=URL.createObjectURL(new Blob(['\ufeff'+data],{type:'text/csv;charset=utf-8'}));a.download='CrewOps-layout.csv';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),2000);
};
pick(keys[0]);by('filter').oninput();
</script></html>"""
(out/'Cockpit.html').write_text(doc,encoding='utf-8')
Path('build/test-map.js').write_text(doc.split('<script>')[1].split('</script>')[0],encoding='utf-8')
