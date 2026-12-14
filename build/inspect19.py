from scene import *
show(6665)
for i in tr[6665][1]:show(i)
exec(open('build/check17.py').read().split('for angle in')[0].split('flap,_')[0])
v,idx=mesh(242)
import collections
s=math.sin(math.radians(12.2));c=math.cos(math.radians(12.2))
print(b[objs[242][1]+76:objs[242][1]+108])
g=collections.defaultdict(list)
for x,y,z in v:g[round(y*s-z*c,3)].append((abs(x),y*c+z*s))
for d in sorted(g):
 if d<2.6:continue
 a,h=zip(*g[d]);print(d,len(a),nice((min(a),max(a),min(h),max(h))))
