from scene import *
exec(open('build/scene.py').read().split('names={}')[0].replace('level1','sharedassets0.assets'))
for j,(t,p,n) in objs.items():
 if t!=43:continue
 st=p;l=read('i');name=b[p:p+l].decode()
 if name not in ['Cockpit','Pedestal','InstrumentPanel','PlaneInterior','Door_Ramp']:continue
 p=(p+l+3)&~3
 ns=read('i');p+=ns*48
 print(j,name,n,ns,b[p:p+80].hex())
 p+=44;nb=read('i');p=(p+nb+3)&~3
 nv,nc=read('2i');p+=nc*4;sz=read('i')
 v=[struct.unpack_from('<3f',b,p+i*(sz//nv)) for i in range(nv)]
 print(nv,nc,sz//nv,nice(map(min,zip(*v))),nice(map(max,zip(*v))))
 if name in ['Cockpit','PlaneInterior','InstrumentPanel']:
  print(sorted(set((round(y,3),round(z,3)) for x,y,z in v if abs(x)<.55 and 15<z<16.2 and 2<y<2.8))[:35])
 if name=='InstrumentPanel':
  print(sorted(set((round(z+16.578,3),round(y+2.901,3),round(abs(x),3)) for x,y,z in v if abs(x)<.57 and z<-.82 and y<-.22))[:42])
 if name=='Door_Ramp':
  print(min(.84057*y+.54171*z for x,y,z in v))
