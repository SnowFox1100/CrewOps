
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
