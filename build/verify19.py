exec(open('build/geo19.py').read().split('for i,j,k')[0])
r=math.radians(20.6)
travel=(2.44-.066*math.cos(r))/math.sin(r)-4.8
print('travel',travel)
assert len(v)==1579 and b[objs[242][1]+105]==1
assert all(pt(i)[1]>=4.49 and abs(pt(i)[2])<.001 for i in range(400,459))
for fraction in [.01,.25,.5,.75,1,0]:
 t=fraction*travel
 k=1+t/4.15
 assert abs(.25*(1-k)+4.4*k-4.4-t)<1e-5
 pts=[]
 for x,y,z in v:
  d=y*s-z*c;h=y*c+z*s
  w=max(0,min(2.2,4.8-d))
  x*=1.585/(1.7+w*(.405-.047*w))
  if d+t<4.8:continue
  pts.append((x,2.44-(d+t)*math.sin(r)+(max(h,h*.5)-.018)*math.cos(r)))
 print(fraction,'width',2*max(abs(x) for x,y in pts),'bottom',min(y for x,y in pts))
 if fraction==1:assert abs(min(y for x,y in pts))<.002
