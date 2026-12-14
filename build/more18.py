import sys
sys.path.insert(0,'build')
exec(open('build/check17.py').read().split('for angle in')[0])
v,idx=mesh(171)
for z in [15.65+i*.01 for i in range(25)]:
 print(round(z,3),nice([y+2.901 for y in wing(-.125,z-16.578)]))
v,idx=mesh(124)
print(len(v),max(max(a) for a in idx[:]))
for j in [72,176]:
 v,idx=mesh(j)
 for x in [0.85,1.05,1.22]:
  print(j,x,[(z,nice(wing(x,z))) for z in [2.4,2.95,3.4]])
