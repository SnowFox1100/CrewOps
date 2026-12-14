from scene import *
refs={}
for i in [10232,9095,11555,10364,10716,10128,12707,6657,10696,11957,11966,*tr[10716][1]]:
 t,p,n=objs[comps[i][1]]
 f,j=struct.unpack_from('<iq',b,p+12)
 refs[j]=names[i];print(names[i],f,j)
exec(open('build/scene.py').read().split('names={}')[0].replace('level1','sharedassets0.assets'))
for j,k in refs.items():
 if j>300:continue
 t,p,n=objs[j];l=read('i');print(k,t,b[p:p+l][:40]);p=(p+l+3)&~3
 if t==43:
  for i in range(min(2,read('i'))):print(read('6i'),nice(read('6f')))

