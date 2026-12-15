const fs=require('fs'),assert=require('assert'),html=fs.readFileSync('Cockpit-0.22/Cockpit.html','utf8');
let blob;
const stub=()=>({value:'',classList:{add(){},remove(){},toggle(){}},click(){}});
const items={};for(const id of ['heading','info','source','note','filter','count','save'])items[id]=stub();
const lines=[...html.matchAll(/<tr id="(.*?)">(.*?)<\/tr>/g)].map(m=>{let input=stub();return items[m[1]]={cells:[...m[2].matchAll(/<td>(.*?)<\/td>/g)].map((t,i)=>({textContent:t[1],innerHTML:t[1],querySelector:()=>i==8?input:null})),textContent:m[2],querySelector:()=>input}});
const keys=[...html.matchAll(/data-id="(.*?)"/g)].map(m=>({...stub(),dataset:{id:m[1]}}));
global.document={getElementById:id=>items[id],querySelectorAll:s=>s=='tbody tr'?lines:keys,querySelector:()=>({cells:[]}),createElement:stub};
global.innerWidth=1500;URL.createObjectURL=b=>{blob=b;return 'blob:abc'};global.setTimeout=()=>{};
require('./test-map.js');
for(const k of keys){k.onclick();assert(items.heading.textContent.startsWith(k.dataset.id));}
items.note.oninput({target:{value:'новое место'}});items.filter.value='триммер';items.filter.oninput();assert(lines.some(l=>l.hidden)&&lines.some(l=>!l.hidden));items.save.onclick();
blob.text().then(s=>{assert(s.includes('новое место')&&s.split('\r\n').length===72);console.log('71 IDs, selection, filter, edit and export OK')});
