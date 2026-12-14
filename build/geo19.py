exec(open('build/inspect19.py').read().split('for d in sorted')[0])
print('readable',b[objs[242][1]+104],b[p-64:p].hex())
def pt(i):
 x,y,z=v[i];return (round(x,3),round(y*s-z*c,3),round(y*c+z*s,3))
for i,j,k in idx:
 a=[pt(u) for u in (i,j,k)]
 if min(x[0] for x in a)<0 or min(x[1] for x in a)>4.51 or max(x[1] for x in a)<4.49 or max(x[2] for x in a)>.01:continue
 print(i,j,k,a,b[p+44*i+24:p+44*i+28].hex())
