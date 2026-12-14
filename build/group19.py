exec(open('build/geo19.py').read().split('for i,j,k')[0])
print(objs[242],b[objs[242][1]:objs[242][1]+20])
for i,j,k in idx:
 a=[pt(u) for u in (i,j,k)]
 if min(x[1] for x in a)<2.98 and max(x[1] for x in a)>3 and max(x[2] for x in a)==0:print(i,j,k,a)
print([(i,pt(i),b[p+44*i+24:p+44*i+28].hex()) for i in [370,389,399,460,465,470,480,500]])
print([(i,pt(i),b[p+44*i+24:p+44*i+28].hex()) for i in [250,300,350,380,398,399,400,459,460,461,462]])
print([(i,b[objs[242][1]+i]) for i in range(90,122)])
