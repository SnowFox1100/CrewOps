function at(x,y){let r=view.getBoundingClientRect();return {x:(x-r.left-ox)/z,y:(y-r.top-oy)/z}}
function parentAt(x,y){return panels().reverse().find(p=>x>=p.x&&x<=p.x+p.w&&y>=p.y&&y<=p.y+p.h)}
function create(t,point){
 let p=t==='panel'?null:point?parentAt(point.x,point.y):get(sel)?.type==='panel'?get(sel):get(get(sel)?.parent);
 let w=t==='panel'?480:t==='screen'?200:110,h=t==='panel'?280:t==='text'?40:t==='screen'?150:94;
 let r=view.getBoundingClientRect(),a=point||(p?{x:p.x+p.w/2,y:p.y+p.h/2}:at(r.left+r.width/2,r.top+r.height/2));
 let i=1;while(get('N'+i))i++;
 let b=make('N'+i,types[t]+(t==='panel'?' '+i:''),t,p?.id||'',grid(a.x-(p?.x||0)-w/2),grid(a.y-(p?.y||0)-h/2),w,h);
 change(()=>{items.push(b);sel=b.id});if(!point)fit([p||b])
}
$('addPanel').onclick=()=>create('panel');$('search').oninput=side;
for(let id of ['layers','lib'])$(id).onclick=()=>{layer=id==='layers';$('layers').classList.toggle('active',layer);$('lib').classList.toggle('active',!layer);$('search').value='';side()};
$('palette').onclick=e=>{let b=get(e.target.closest('[data-ref]')?.dataset.ref);if(b){pick(b.id);fit([get(b.parent)||b])}};
$('palette').onpointerdown=e=>{
 const t=e.target.closest('[data-type]')?.dataset.type;if(!t)return;e.preventDefault();
 drag={t,x:e.clientX,y:e.clientY,g:document.createElement('div')};drag.g.className='ghost';drag.g.textContent=types[t];drag.g.style.display='none';document.body.append(drag.g)
};
view.onpointerdown=e=>{
 if(drag||e.button===2)return;
 e.preventDefault();let b=get(e.target.closest('.obj')?.dataset.id),resize=e.target.classList.contains('handle');
 if(hand||space||e.button===1)b=null;
 if(b)pick(b.id);else if(!hand&&!space)pick('');
 drag={x:e.clientX,y:e.clientY,ox,oy,b,resize,before:JSON.stringify(items),start:b?{...b,...pos(b)}:null};
 view.setPointerCapture(e.pointerId)
};
window.onpointermove=e=>{
 let d=drag;if(!d)return;let dx=e.clientX-d.x,dy=e.clientY-d.y;
 if(!d.moved&&Math.hypot(dx,dy)<3)return;d.moved=true;
 if(d.t){Object.assign(d.g.style,{left:e.clientX+'px',top:e.clientY+'px',display:'block'});return}
 let b=d.b,s=d.start;
 if(!b){ox=d.ox+dx;oy=d.oy+dy;transform();return}
 if(d.resize){b.w=Math.max(32,grid(s.w+dx/z));b.h=Math.max(25,grid(s.h+dy/z))}
 else{
 let {x,y}=at(e.clientX,e.clientY),p=b.type==='panel'?null:parentAt(x,y);
 b.parent=p?.id||'';b.x=grid(s.x+dx/z-(p?.x||0));b.y=grid(s.y+dy/z-(p?.y||0))
 }
 scene();board.querySelector('.chosen').classList.add('moving');
 if(b.parent)board.querySelector('[data-id="'+b.parent+'"]').classList.add('target');
 for(let k of ['x','y','w','h','parent']){let el=$('props').querySelector('[data-field='+k+']');if(el)el.value=b[k]}
};
function release(e){
 let d=drag;if(!d)return;drag=null;
 if(d.t){d.g.remove();if(!d.moved)create(d.t);else if(view.contains(document.elementFromPoint(e.clientX,e.clientY)))create(d.t,at(e.clientX,e.clientY));return}
 if(d.b&&d.moved){remember(d.before);draw();save()}
}
window.onpointerup=release;
function cancel(){if(!drag)return;drag.g?.remove();if(drag.b)items=JSON.parse(drag.before);drag=null;draw()}
window.onpointercancel=cancel;window.onblur=()=>{space=false;cancel()};
view.ondblclick=e=>{let b=get(e.target.closest('.obj')?.dataset.id);if(b)fit([get(b.parent)||b]);else fit()};
$('snap').onclick=()=>{$('snap').classList.toggle('active',snap=!snap);view.style.backgroundImage=snap?'':'none'};
$('ids').onclick=()=>{$('ids').classList.toggle('active',showId=!showId);scene()};
for(let id of ['pointer','pan'])$(id).onclick=()=>{hand=id==='pan';$('pointer').classList.toggle('active',!hand);$('pan').classList.toggle('active',hand);view.style.cursor=hand?'grab':''};
window.onkeydown=e=>{
 if(e.target.matches('input,textarea,select')||$('modal').open)return;
 if(e.key==='Escape'){cancel();pick('');return}if(drag)return;
 if(e.code==='Space'){space=true;e.preventDefault()}
 if(e.ctrlKey||e.metaKey){if(['KeyZ','KeyY'].includes(e.code)){e.preventDefault();$(e.code==='KeyY'||e.shiftKey?'redo':'undo').click()}return}
 if(e.key==='Delete')remove();
 const b=get(sel),v={ArrowRight:[1,0],ArrowLeft:[-1,0],ArrowUp:[0,-1],ArrowDown:[0,1]}[e.key];if(b&&v){e.preventDefault();change(()=>{b.x+=v[0]*(e.shiftKey?10:1);b.y+=v[1]*(e.shiftKey?10:1)})}
};
window.onkeyup=e=>{if(e.code==='Space')space=false};
function modal(title,text,actions){
 let m=$('modal');m.innerHTML='<h2>'+title+'</h2><p>'+text+'</p>';
 for(let [name,fn] of [...actions,['Закрыть',()=>{}]]){
 let el=document.createElement('button');el.textContent=name;el.onclick=()=>{m.close();fn()};m.append(el)
 }m.showModal()
}
function download(ext,a=items){
 let bytes;
 if(ext==='json')bytes=JSON.stringify({version:1,units:'2D top-left, x right y down, child relative to panel',items:a},null,2);
 else{
 let ws=XLSX.utils.aoa_to_sheet(matrix(a));
 if(ext==='csv')bytes='\uFEFF'+XLSX.utils.sheet_to_csv(ws,{FS:';',RS:'\r\n',forceQuotes:true});
 else {ws['!cols']=cols.map((_,i)=>({wch:[10,24,12,10,10,11,11,12,23,12,11,15,40,20,30,22,55,45,14][i]}));let wb=XLSX.utils.book_new();XLSX.utils.book_append_sheet(wb,ws,'CrewOps');bytes=XLSX.write(wb,{type:'array',bookType:'xlsx'})}
 }
 let link=document.createElement('a');link.download='CrewOps-'+(a===base?'template':'layout')+'.'+ext;link.href=URL.createObjectURL(new Blob([bytes],{type:'application/octet-stream'}));link.click();setTimeout(()=>URL.revokeObjectURL(link.href),3000)
}
$('export').onclick=()=>modal('Экспорт макета','Передайте JSON для точного восстановления макета или Excel для табличных правок. Позиции заданы в единицах схемы, исходные XYZ сохранены отдельно.',[['Проект JSON',()=>download('json')],['Книга Excel (.xlsx)',()=>download('xlsx')],['Таблица CSV',()=>download('csv')]]);
function replace(a){if(!confirm('Открыть новый макет вместо текущего? Изменение можно отменить.'))return;change(()=>{items=a;sel=a[0]?.id});fit();toast('Макет открыт')}
$('load').onclick=()=>modal('Импорт макета','Поддерживаются исходная таблица CrewOps 0.22, выгрузки редактора и Excel с теми же заголовками на первом листе. Старые таблицы размещаются по ID. Поле «Новое место» сохраняется как комментарий.',[['Выбрать CSV, Excel или JSON',()=>$('file').click()],['Скачать шаблон Excel',()=>download('xlsx',base)],['Восстановить CrewOps 0.22',()=>replace(structuredClone(base))],['Начать с чистого листа',()=>replace([make('N1','Новая панель','panel','',0,0,800,480)])]]);
async function openFile(f){if(!f)return;try{if(f.size>10000000)throw Error('Максимальный размер файла 10 МБ');replace(parseFile(await f.arrayBuffer(),f.name.split('.').pop().toLowerCase()))}catch(err){modal('Не удалось открыть файл',esc(err.message),[])}}
$('file').onchange=e=>{openFile(e.target.files[0]);e.target.value=''};
window.ondragover=e=>e.preventDefault();window.ondrop=e=>{e.preventDefault();openFile(e.dataTransfer.files[0])};
$('help').onclick=()=>modal('Как собрать кабину','Перетащите прибор из библиотеки или нажмите на него. Перемещайте панель за свободную область. Перетащите прибор на другую панель для смены родителя. Оранжевый угол меняет размер.<br><br>Колесо меняет масштаб. Двойной щелчок приближает панель. Пробел с перетаскиванием двигает холст. Стрелки сдвигают на 1, с Shift — на 10. Ctrl+Z и Ctrl+Y отменяют и возвращают действия.<br><br>Панели и вкладки мониторов можно размещать независимо. Укажите физическое место новых панелей в комментарии. Для передачи изменений скачайте JSON. Файлы обрабатываются в браузере.',[]);
if(!get(sel))sel=items[0]?.id;
draw();fit();window.onresize=()=>fit();
