const fs=require("fs"),assert=require("assert"),XLSX=require('./dist/xlsx.full.min.js')
eval(['dist/data.js','dist/model.js'].map(x=>fs.readFileSync(x,'utf8')).join('\n')+`
const a=validate(initial(original));assert.equal(a.length,81);
assert.deepEqual(parseFile(fs.readFileSync('../Cockpit-0.22/Cockpit.csv'),'csv'),a)
a[10].label='Свет; "пуск"';a[10].parent="B";a[10].x=-35;
let sheet=XLSX.utils.aoa_to_sheet(matrix(a)),wb=XLSX.utils.book_new();XLSX.utils.book_append_sheet(wb,sheet,'CrewOps');
for(let ext of ['xlsx','xls','csv','json']){
let d=ext==='csv'?Buffer.from('\\uFEFF'+XLSX.utils.sheet_to_csv(sheet,{FS:';',RS:'\\r\\n',forceQuotes:true})):ext==='json'?Buffer.from(JSON.stringify({items:a})):XLSX.write(wb,{type:'buffer',bookType:ext})
assert.deepEqual(parseFile(d,ext),a);console.log(ext,'ok')}
`)
