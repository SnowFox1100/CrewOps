from scene import *
for i in [10888,11560,12247]+[i for i in tr if names[i] in ('OverheadBezel','Pedestal','Wheel') and tr[i][0] in (10888,10421)]:
 for j in tr[i][1]:
  if not names[j].startswith('ANCHOR'):print(j,names[j],nice(tr[j][2]),' '.join(names[q] for q in tr[j][1] if not names[q].startswith("ANCHOR"))[:75])
