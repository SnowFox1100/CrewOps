from scene import *
for i in [7253,8856,8862,8383,10426,9095,9670,10232]:
 show(i)
 for j in comps[i]:
  t,p,n=objs[j]
  if t==65: print(n,nice(struct.unpack_from('<6f',b,p+n-24)))
 if i in (7253,8856,8862):
  for j in tr[tr[i][0]][1][:15] if i!=8862 else tr[tr[i][1][0]][1]:show(j)
