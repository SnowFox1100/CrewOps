const $=id=>document.getElementById(id),esc=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('"','&quot;').replaceAll('>','&gt;');
const base=validate(initial(original)),view=$('view'),board=$('board'),storage='crewstudio22-v1';
let items=structuredClone(base),sel='L04',z=1,ox=0,oy=0,snap=true,showId=false,hand=false,space=false,layer=false,drag=null,undo=[],redo=[],timer;
try{let data=localStorage.getItem(storage);if(data)items=validate(JSON.parse(data))}catch{}
const get=id=>items.find(b=>b.id===id),panels=()=>items.filter(b=>b.type==='panel'),pos=b=>({x:b.x+(get(b.parent)?.x||0),y:b.y+(get(b.parent)?.y||0)}),grid=n=>Math.round(n/(snap?10:1))*(snap?10:1);
function toast(t){$('toast').textContent=t;$('toast').style.display='block';clearTimeout(timer);timer=setTimeout(()=>$('toast').style.display='none',3300)}
function remember(before=JSON.stringify(items)){undo.push(before);if(undo.length>60)undo.shift();redo=[]}
function save(){try{localStorage.setItem(storage,JSON.stringify(items));$('saved').textContent='✓  Сохранено на устройстве'}catch{$('saved').textContent='Сохраните файл вручную'}}
function change(fn){remember();fn();draw();save()}
function historyStep(from,to){if(!from.length)return;to.push(JSON.stringify(items));items=JSON.parse(from.pop());draw();save()}
$('undo').onclick=()=>historyStep(undo,redo);$('redo').onclick=()=>historyStep(redo,undo);
function icon(t,id=''){
 const red=['L03','L07','L08','B05','C11','R06','R07','R08','R09','L02'].includes(id);
 const c=red?'#ff6866':'#69ebac',body='<circle cx="40" cy="33" r="26" fill="#121b28" stroke="#718195" stroke-width="2"/>';
 const lens=(x,y,r)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'" style="filter:drop-shadow(0 0 4px '+c+'88)"/>';
 let v='';
 if(t==='toggle')v=lens(40,8,5)+'<circle cx="40" cy="39" r="16" stroke="#687485" stroke-width="2" fill="#101620"/><path stroke="#897c69" stroke-width="12" stroke-linecap="round" d="M40 40l0 '+(red?16:-16)+'"/><path stroke="#ede2c9" stroke-width="9" stroke-linecap="round" d="M40 38l0 '+(red?16:-16)+'"/>';
 if(t==='lamp')v=body+lens(40,33,17);
 if(t==='button')v=body+'<circle cx="40" cy="31" r="20" stroke="#ffffff55" fill="'+(id==='L11'?'#d57c33':red?'#c74a46':id==='L01'?'#030608':'#344e68')+'"/><text x="40" y="39" text-anchor="middle" fill="white" font-size="24">'+({C09:'R',R01:'−',R02:'0',R03:'+',L01:'◖',L03:'♫',L11:'⋈'}[id]||'•')+'</text>';
 if(t==='key')v=body+'<circle cx="40" cy="33" r="16" fill="#687481"/><rect x="34" y="17" width="12" height="32" fill="#ddd4c6" rx="4"/><circle cx="40" cy="52" r="8" fill="none" stroke="#9faabd" stroke-width="3"/>';
 if(t==='dial'||t==='radar')v=body+'<circle cx="40" cy="33" r="22" fill="'+(t==='radar'?'#0c3534':'#172334')+'" stroke="#8fa3b6" stroke-dasharray="1 3" stroke-width="3"/>'+(t==='radar'?'<g stroke="#48d6a5" fill="none"><circle cx="40" cy="33" r="13"/><path d="M40 11v44M18 33h44"/></g><path fill="#42e8a578" d="M40 33L26 16Q38 7 52 15Z"/>':'<path stroke="#ffb24c" stroke-width="3" d="M40 34l11-14"/><circle cx="40" cy="33" r="4" fill="white"/>');
 if(t==='lever')v=id==='H04'?'<path d="M40 0v24L13 54h54L40 24" fill="none" stroke="#ffc568" stroke-width="6"/><path d="M11 54h58" stroke="#ed6056" stroke-width="9"/>':'<rect x="32" y="5" width="16" height="55" rx="6" fill="#08101a"/><path stroke="#adb9c6" stroke-width="3" d="M19 11h8m-8 14h8m-8 14h8m-8 14h8M40 48V24"/><rect x="14" y="19" width="52" height="14" rx="5" fill="'+(id==='C05'?'#fa7141':id==='C07'||id==='C08'?'#a95b52':'#eee1cc')+'"/>';
 if(t==='screen')v='<rect x="1" y="3" width="78" height="57" rx="4" fill="#071623" stroke="#64758a"/><path stroke="#57cbbc" d="M8 11h22m24 0h16M8 49h17m31 0h15M10 19v20m59-20v20" stroke-dasharray="4 1"/><path fill="#114468" d="M20 33V17H60V30Z"/><path stroke="#ffb454" d="M17 33l45-4M30 31h7l3 3 3-3h7" fill="none"/><path stroke="#92cde5" d="M36 23h8m-6 4h4m-5 12h6"/>';
 if(t==='wheel')v='<path d="M6 17l7 25h54l7-25" stroke="#091420" stroke-width="11" fill="none" stroke-linecap="round"/><circle cx="40" cy="41" r="12" stroke="#8794a2" stroke-width="3" fill="#29374a"/>';
 if(t==='other')v=id==='P09'?'<path d="M40 49V9M40 38H24V22M40 30h14V17" stroke="#64bd78" stroke-width="10" stroke-linecap="round"/><path d="M23 45h34l-5 16H28" fill="#cd845b"/>':id==='H03'?'<path fill="#f3c575" d="M38 5h4l3 19 29 15v4l-29-8-2 17 10 5v3H27v-3l10-5-2-17-29 8v-4l29-15z"/>':'<g fill="#334963" stroke="#758ba3"><rect x="16" y="3" width="48" height="55" rx="9"/><rect x="20" y="8" width="40" height="19" rx="5"/><rect x="10" y="29" width="9" height="25" rx="3"/><rect x="61" y="29" width="9" height="25" rx="3"/></g>';
 if(t==='text')v='<text x="40" y="47" fill="#ffd38d" font-size="46" text-anchor="middle">T</text>';
 return '<svg viewBox="0 0 80 66">'+v+'</svg>'
}
function transform(){board.style.transform='translate('+ox+'px,'+oy+'px) scale('+z+')';$('zoom').textContent=Math.round(z*100)+'%';view.style.backgroundSize=10*z+'px '+10*z+'px';view.style.backgroundPosition=ox-5*z+'px '+(oy-5*z)+'px'}
function fit(a=items){
 if(!a.length)return;
 let x=Math.min(...a.map(b=>pos(b).x)),y=Math.min(...a.map(b=>pos(b).y)),w=Math.max(...a.map(b=>pos(b).x+b.w))-x,h=Math.max(...a.map(b=>pos(b).y+b.h))-y;
 z=Math.max(.002,Math.min(3,(view.clientWidth-48)/w,(view.clientHeight-52)/h));ox=(view.clientWidth-w*z)/2-x*z;oy=(view.clientHeight-h*z)/2-y*z;transform()
}
function zoom(d,x=view.clientWidth/2,y=view.clientHeight/2){let n=Math.max(.02,Math.min(6,z*d));ox=x-(x-ox)*n/z;oy=y-(y-oy)*n/z;z=n;transform()}
$('fit').onclick=$('zoom').onclick=()=>fit();$('minus').onclick=()=>zoom(.8);$('plus').onclick=()=>zoom(1.25);
view.onwheel=e=>{e.preventDefault();let r=view.getBoundingClientRect();zoom(e.deltaY>0?.89:1.1236,e.clientX-r.left,e.clientY-r.top)};
function scene(){
 board.innerHTML=items.map((b,i)=>{
 let p=pos(b),plate=b.type==='panel',on=b.id===sel;
 let label='<span class="caption" style="color:'+b.color+';font-size:'+b.size+'px">'+esc(b.label)+'</span>';
 return '<div class="obj '+(plate?'plate ':'')+(on?'chosen':'')+'" data-id="'+b.id+'" title="'+esc(b.id+' · '+b.name)+'" style="left:'+p.x+'px;top:'+p.y+'px;width:'+b.w+'px;height:'+b.h+'px;z-index:'+((plate?0:5000)+(on?2500:0)+i)+';'+(b.type==='text'?'background:#111e2c;border:1px solid #53677d;border-radius:4px;':'')+'">'+(b.align==='верх'?label:'')+(!plate&&b.type!=='text'?icon(b.type,b.id):'')+(b.align==='верх'?'':label)+(showId||on?'<span class="tag">'+b.id+'</span>':'')+(on?'<span class="handle"></span>':'')+'</div>'
 }).join('');
 $('stats').textContent=panels().length+' панелей　/　'+(items.length-panels().length)+' эл.';
 $('undo').disabled=!undo.length;$('redo').disabled=!redo.length
}
function pick(id){sel=id;draw()}
function side(){
 let q=$('search').value.toLowerCase(),list=layer||q?items:panels();
 $('palette').innerHTML=(!layer&&!q?'<h4>Добавить на холст</h4><div class="grid">'+Object.entries(types).slice(1).map(([t,n])=>'<button class="tile" data-type="'+t+'">'+icon(t)+n+'</button>').join('')+'</div>':'')+'<h4>'+(layer||q?'Объекты':'Панели')+'</h4>'+list.filter(b=>(b.name+b.id+b.label).toLowerCase().includes(q)).map(b=>'<button data-ref="'+b.id+'" class="list '+(sel===b.id?'selected':'')+'"><span>'+esc(b.name)+'</span><small>'+b.id+'</small></button>').join('');
}
function props(){
 let b=get(sel);
 if(!b){$('props').innerHTML='<h2>Кабина 0.22</h2><p>Выберите прибор или панель. Перетащите новый элемент из библиотеки. Двойной щелчок приближает панель.</p>';return}
 const field=(k,n,type='text')=>'<label>'+n+'<input data-field="'+k+'" type="'+type+'" value="'+esc(b[k])+'"></label>';
 const pair=(a,c)=>'<div class="row">'+field(...a,'number')+field(...c,'number')+'</div>';
 function select(k,n,v){return '<label>'+n+'<select data-field="'+k+'">'+v.map(([x,y])=>'<option value="'+x+'" '+(b[k]===x?'selected':'')+'>'+esc(y)+'</option>').join('')+'</select></label>'}
 $('props').innerHTML='<code>'+b.id+'　/　'+types[b.type]+'</code><h2>'+esc(b.name)+'</h2>'+field('label','Подпись на схеме')+'<div class="row">'+field('size','Размер','number')+field('color','Цвет','color')+'</div>'+(b.type==='panel'?'':select('align','Положение подписи',[['верх','Сверху'],['низ','Снизу']]))+'<hr>'+(b.type==='panel'?field('name','Название панели'):select('parent','Панель',[['','Свободно на холсте'],...panels().map(p=>[p.id,p.id+' · '+p.name])]))+pair(['x','X'],['y','Y'])+pair(['w','Ширина'],['h','Высота'])+'<small>Единицы схемы · от левого верхнего угла '+(b.parent?'панели':'холста')+'</small><label>Комментарий для переноса<textarea data-field="note" rows="3" placeholder="Например, над левым штурвалом">'+esc(b.note)+'</textarea></label><div class="row"><button id="focus">Приблизить</button><button class="danger" id="remove">Удалить</button></div><hr><h4>Исходный узел</h4><p>'+esc(b.frame+' '+b.xyz)+'<br>'+esc(b.cmd)+'</p><p>'+esc(b.info)+'</p><small style="overflow-wrap:anywhere">'+esc(b.source)+'</small>';
 $('focus').onclick=()=>fit([b]);$('remove').onclick=remove
}
function draw(){scene();side();props()}
function remove(){const b=get(sel);if(!b)return;
 if(b.type==='panel'&&!confirm('Удалить панель? Её приборы останутся на холсте.'))return;
 change(()=>{for(let c of items)if(c.parent===b.id)Object.assign(c,pos(c),{parent:''});items=items.filter(c=>c!==b);sel=''})}
$('props').oninput=e=>{let b=get(sel),k=e.target.dataset.field;if(b&&['label','color'].includes(k)){let n=board.querySelector('.chosen .caption');if(k==='label')n.textContent=e.target.value;else n.style.color=e.target.value}};
$('props').onchange=e=>{
 let b=get(sel),k=e.target.dataset.field,v=e.target.value;if(!b||!k)return;
 if(typeof b[k]==='number'){v=Number(v);if(!e.target.value||!Number.isFinite(v)||Math.abs(v)>100000||(!['x','y'].includes(k)&&v<=0)){props();return}}
 change(()=>{if(k==='parent'){Object.assign(b,v?{x:20,y:40}:pos(b))}if(k==='name'&&b.label===b.name)b.label=v;b[k]=v})
};
