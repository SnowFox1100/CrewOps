import csv,json
rows=list(csv.reader(open('../Cockpit-0.22/Cockpit.csv',encoding='utf-8-sig'),delimiter=';'))
open('dist/data.js','w',encoding='utf-8').write('const original='+json.dumps(rows,ensure_ascii=False)+';')
