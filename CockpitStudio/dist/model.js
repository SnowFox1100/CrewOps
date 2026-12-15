const types={panel:'Панель',toggle:'Тумблер',button:'Кнопка',lamp:'Лампа',key:'Ключ',lever:'Рычаг',screen:'Монитор',dial:'Прибор',radar:'Радар',text:'Подпись',wheel:'Штурвал',other:'Объект'};
const keys=['id','name','parent','x','y','w','h','type','label','color','size','align','note','frame','xyz','cmd','info','source','kind'];
const cols=['ID','Элемент','Панель','X','Y','Ширина','Высота','Вид','Подпись','Цвет','Шрифт','Размещение','Новое место','Система XYZ','Позиция XYZ','Команда / клавиша','Функция и связи','Исходник','Тип'];
const make=(id,name,type,parent,x,y,w,h)=>({id,name,type,parent,x,y,w,h,label:name,color:type=='panel'?'#adc2db':'#f1f5ff',size:type=='panel'?16:14,align:type=='panel'?'верх':'низ',note:'',frame:'',xyz:'',cmd:'',info:'',source:'',kind:''});
function initial(table){
 const a=[],used=new Set();
 function panel(id,name,x,y,w,h){a.push(make(id,name,'panel','',x,y,w,h))}
 panel('A','Левый потолок',0,0,500,340);panel('B','Верхний экран',520,0,300,340);panel('C','Правый потолок',840,0,500,340);
 panel('D','Первый пилот',0,360,470,330);panel('E','Центральная панель',490,360,360,330);panel('F','Второй пилот',870,360,470,330);
 panel('G','Левое кресло',0,710,330,300);panel('H','Консоль',350,710,640,300);panel('I','Правое кресло',1010,710,330,300);panel('J','Задняя стенка',350,1030,640,130);
 const short={L07:'Посад',L08:'Рулёж',L12:'Двиг 1',L13:'Двиг 2',C01:'Шасси',C02:'Тормоз',C10:'Стоян. тормоз',C11:'Лампа',C06:'Авто',P02:'АП ВЫКЛ'};
 function part(id,type,parent,x,y,w,h){
 let r=table.slice(1).find(r=>r[0]===id);if(!r)return;
 used.add(id);let b=make(id,r[1],type,parent,x,y,w,h);
 Object.assign(b,{label:short[id]||b.name,frame:r[2],xyz:r[3],cmd:r[4],info:r[5],source:r[6],kind:r[7],note:r[8]||''});
 if(/^F0/.test(id))b.label=id.slice(-1);
 if(/^M.d?$/.test(id)||type=='screen')b.size=13;
 a.push(b)}
 function row(s,p,y,h,l,w){const v=s.split(' '),d=w/v.length;v.forEach((q,i)=>part(...q.split(':'),p,Math.round(l+i*d)+3,y,Math.round(d)-6,h))}
 row('L01:button L02:toggle L03:button','A',40,78,25,450);
 row('L04:toggle L05:toggle L06:toggle L07:toggle L08:toggle','A',135,83,15,470);
 row('L09:toggle L10:toggle L11:button L12:key L13:key','A',240,78,15,470);
 row('R01:button R02:button R03:button R04:button R05:button','C',78,84,15,470);
 row('R06:toggle R07:toggle R08:toggle R09:toggle','C',208,86,24,452);
 part('H01','screen','B',32,40,236,155);row('H04:lever H02:button H03:other','B',222,84,8,284);
 for(let [p,id,x] of [['D','M1',14],['E','M2',56],['F','M3',238]]){
 part(id,'screen',p,x,76,218,139);row(id+'a:text '+id+'b:text '+id+'c:text',p,220,30,x,218)}
 row('P02:text P01:toggle','D',34,41,245,210);
 row('F01:lamp F02:lamp F03:lamp','D',35,39,20,200);
 row('F06:lamp F05:lamp F04:lamp','F',35,39,248,200);
 row('P03:radar P04:dial','D',98,107,239,222);
 row('P07:dial P08:radar','F',98,107,9,220);
 part('P09','other','F',33,37,96,44);
 part('P05','dial','E',6,108,52,95);part('P06','dial','E',274,108,80,95);
 row('C01:text C02:text C03:lever','E',258,54,10,340);
 for(const [p,n] of [['D',1],['F',2]]){part('Y0'+n,'wheel',p,145,251,180,69);part('S0'+n,'other',n==1?'G':'I',70,70,190,154)}
 row('C04:lever C07:lever C08:lever C05:lever','H',38,99,15,610);
 row('C10:lever C11:lamp C09:button C06:button','H',152,78,29,582);
 part('C12','text','H',218,245,204,36);row('B04:text B05:lamp','J',42,68,70,500);
 let i=0;
 for(let r of table.slice(1))if(!used.has(r[0])){part(r[0],'button','',1400+i%5*120,Math.floor(i/5)*110,110,96);i++}
 return a
}
function validate(a){
 if(!Array.isArray(a)||!a.length||a.length>2000)throw Error('Нужно от 1 до 2000 строк');
 const ids=new Set();
 for(const b of a){
 for(let k of keys)if(['x','y','w','h','size'].includes(k)){
 if(b[k]==null||b[k]==='')throw Error('Не хватает координат или размеров');
 b[k]=Number(b[k]);if(!Number.isFinite(b[k])||Math.abs(b[k])>100000||(!['x','y'].includes(k)&&b[k]<=0))throw Error('Проверьте размеры и координаты '+b.id)
 }else b[k]=String(b[k]??'');
 if(!/^[a-zA-Z0-9_-]{1,60}$/.test(b.id)||ids.has(b.id))throw Error('Недопустимый или повторный ID '+b.id);
 if(!Object.hasOwn(types,b.type)||!/^#[0-9a-f]{6}$/i.test(b.color))throw Error('Неизвестный вид или цвет '+b.id);
 ids.add(b.id)}
 for(let b of a)if(b.parent&&(b.type==='panel'||!a.some(p=>p.id===b.parent&&p.type==='panel')))throw Error('Проверьте панель для '+b.id);
 return a
}
function matrix(a){return [cols,...a.map(b=>keys.map(k=>b[k]))]}
function readTable(t){
 t=t.filter(r=>r.some(x=>x!==''&&x!=null));if(!t.length)throw Error('Пустой файл');
 const h=t[0].map(x=>String(x).trim().replace(/^\uFEFF/,''));let old=!h.includes('Ширина');
 let names=old?original[0]:cols;
 if(!['ID','Элемент',...(old?[]:['Вид','X','Y','Высота'])].every(x=>h.includes(x)))throw Error('Нужны заголовки таблицы CrewOps. Скачайте шаблон в меню импорта.');
 let rows=t.slice(1).map(r=>names.map(n=>r[h.indexOf(n)]??''));
 if(!rows.length||rows.length>2000||new Set(rows.map(r=>r[0])).size!==rows.length)throw Error('Пустая таблица, дубли ID или более 2000 строк');
 return validate(old?initial([names,...rows]):rows.map(r=>Object.fromEntries(keys.map((k,i)=>[k,r[i]]))))
}
function parseFile(data,ext){
 if(ext==='json')return validate(JSON.parse(new TextDecoder().decode(data)).items);
 let book;
 if(ext==='csv'){
 let s=new TextDecoder().decode(data);
 if(s.includes('�'))s=new TextDecoder('windows-1251').decode(data);
 let first=s.split(/\r?\n/)[0],sep=[';',',','\t'].sort((a,b)=>first.split(b).length-first.split(a).length)[0];
 book=XLSX.read(s,{type:'string',raw:true,FS:sep})
 }else book=XLSX.read(data,{type:'array',sheetRows:2002,sheets:0});
 return readTable(XLSX.utils.sheet_to_json(book.Sheets[book.SheetNames[0]],{header:1,defval:'',raw:true}))
}
