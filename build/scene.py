import struct,re
b=open('../MaydayAirways_Data/level1','rb').read()
off=struct.unpack_from('>Q',b,32)[0]
p=b.index(b'\0',48)+6
def read(fmt):
 global p
 a=struct.unpack_from('<'+fmt,b,p);p+=struct.calcsize('<'+fmt);return a[0] if len(a)==1 else a
types=[]
for i in range(read('i')):
 t,s,x=read('iBh');types.append(t);p+=32 if t==114 else 16
objs={}
for i in range(read('i')):
 p=(p+3)&~3
 id,st,n,ti=read('qqii');objs[id]=(types[ti],off+st,n)
names={};tr={};comps={}
for id,(t,p,n) in objs.items():
 if t==1:
  ids=[read('iq')[1] for _ in range(read('i'))];p+=4;l=read('i');names[ids[0]]=b[p:p+l].decode();comps[ids[0]]=ids
 if t==4:
  p+=12;q=read('4f');v=read('3f');sc=read('3f');kids=[read('iq')[1] for _ in range(read('i'))];par=read('iq')[1];tr[id]=(par,kids,v,q,sc)
def nice(v): return ','.join('%g'%round(i,3) for i in v)
def show(i):
 par,kids,v,q,sc=tr[i];print(i,names.get(i),'<',names.get(par),nice(v),nice(q),nice(sc),[objs[k][0] for k in comps[i]],' '.join(names.get(k,'') for k in kids)[:110])
if __name__=='__main__':
 import sys
 for i in tr:
  if re.search(sys.argv[1],names.get(i,''),re.I):show(i)
