import sys
sys.path.insert(0,'build')
from scene import *
for i in [12535,9108,10128,8223,8383,8856]:
 show(i)
 if objs[comps[i][1]][0]==33:print(struct.unpack_from('<iq',b,objs[comps[i][1]][1]+12))
exec(open('build/check17.py').read().split('for angle in')[0])
v,idx=mesh(171)
print("brake")
for x in [-.24,-.125,-.01]:
 for z in [15.67,15.77,15.87]:print(x,z,nice([y+2.901 for y in wing(x,z-16.578)]))
for j in [72,176]:
 v,idx=mesh(j)
 for x in [.75,1,1.3,1.55,1.8,2,2.25,2.5,2.7,2.9]:print(j,x,nice(wing(x,2.95)))
for j,(t,p,n) in objs.items():
 if t==43:
  l=read('i');name=b[p:p+l].decode()
  if name=='Gear_Nose':break
print(j,name)
v,idx=mesh(j)
group=list(range(len(v)))
def root(i):
 while group[i]!=i:i=group[i]
 return i
lookup={}
for i,xyz in enumerate(v):
 if xyz in lookup:group[i]=lookup[xyz]
 else:lookup[xyz]=i
for a,d,c in idx:
 for i in [d,c]:group[root(i)]=root(a)
for g in set(map(root,range(len(v)))):
 ids=[i for i in range(len(v)) if root(i)==g]
 pts=[v[i] for i in ids]
 print(min(ids),max(ids),len(ids),nice(map(min,zip(*pts))),nice(map(max,zip(*pts))))
