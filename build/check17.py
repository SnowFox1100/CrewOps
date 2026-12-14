import math
exec(open('build/wing17.py').read().split('for j,')[0])
def mesh(j):
 global p
 t,p,n=objs[j];l=read('i');p=(p+l+3)&~3
 ns=read('i');p+=ns*48+44;nb=read('i')
 idx=struct.unpack_from('<%dH'%(nb//2),b,p)
 p=(p+nb+3)&~3
 nv,nc=read('2i');p+=nc*4;sz=read('i')
 v=[struct.unpack_from('<3f',b,p+i*(sz//nv)) for i in range(nv)]
 return v,list(zip(*[iter(idx)]*3))
v,idx=mesh(176)
def wing(x0,z0):
 yy=[]
 for a1,b1,c1 in idx:
  (x,y,z),(u,h,w),(q,k,r)=v[a1],v[b1],v[c1]
  D=(u-x)*(r-z)-(w-z)*(q-x)
  if abs(D)<1e-8:continue
  a=((x0-x)*(r-z)-(z0-z)*(q-x))/D;c=((z0-z)*(u-x)-(x0-x)*(w-z))/D
  if a>=0 and c>=0 and a+c<=1:yy.append(y+(h-y)*a+(k-y)*c)
 return sorted(yy)
def rot(x,y,d):
 a=math.radians(d);return x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a)
flap,_=mesh(205)
for angle in [-6.1,21.9,49.9]:
 pts=[]
 for x,y,z in set(flap):
  x,y=rot(x,y,-5.02)
  y,z=rot(.23*y,.54*z,angle)
  x,y=rot(x*.8,y,5.17)
  x+=9.05;y+=2.426;z+=1.57
  yy=wing(x,z)
  if yy:pts.append((y-max(yy),x,z))
 print('spoiler',angle,len(pts),nice(min(pts)),nice(max(pts)))
for x in [3.66,4.1,4.54]:
 for z in [3.25,3.65]:print('ports',x,z,nice(wing(x,z)))
