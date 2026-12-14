from scene import *
exec(open('build/scene.py').read().split('names={}')[0].replace('level1','sharedassets0.assets'))
for j,(t,p,n) in objs.items():
 if t!=43:continue
 st=p;l=read('i');name=b[p:p+l].decode()
 if name not in ['Wing_R','Flap_R','Gear_Main_R','Flap_L','Hull_MidR']:continue
 p=(p+l+3)&~3
 ns=read('i');p+=ns*48
 print(j,name)
 p+=44;nb=read('i');p=(p+nb+3)&~3
 nv,nc=read('2i');p+=nc*4;sz=read('i')
 v=[struct.unpack_from('<3f',b,p+i*(sz//nv)) for i in range(nv)]
 print(nv,nc,sz//nv,nice(map(min,zip(*v))),nice(map(max,zip(*v))))
 if name=='Wing_R':
  for x0 in [4.1,5,7.3,9,12.7]:
   for z0 in ([3.45,4.0] if x0==4.1 else [.8,1.15,1.6]):
    yy=[]
    for i in range(0,nb,6):
     (x,y,z),(u,h,w),(q,k,r)=[v[l] for l in struct.unpack_from('<3H',b,p-nc*4-12-((nb+3)//4)*4+i)]
     D=(u-x)*(r-z)-(w-z)*(q-x)
     if abs(D)<1e-8:continue
     a=((x0-x)*(r-z)-(z0-z)*(q-x))/D;c=((z0-z)*(u-x)-(x0-x)*(w-z))/D
     if a>=0 and c>=0 and a+c<=1:yy.append(y+(h-y)*a+(k-y)*c)
    print(x0,z0,nice(yy))
 if name=='Flap_R':
  print(sorted(set((round(x,2),round(y,2),round(z,2)) for x,y,z in v))[:18])

 if name=='Flap_R':
  for x0 in [-4.828,0,4.828]:
   print(x0,sorted(set((round(y,3),round(z,3)) for x,y,z in v if abs(x-x0)<.01))[:15])
