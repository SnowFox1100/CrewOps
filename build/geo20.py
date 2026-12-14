exec(open('build/check17.py').read().split('v,idx=mesh(176)')[0])
for j in [77,20,216,209]:
 v,_=mesh(j)
 print(j,[(round(min(x),4),round(max(x),4)) for x in zip(*v)])
