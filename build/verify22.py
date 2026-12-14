exec(open('build/door22.py').read().split('print(len')[0])
pos=objs[99][1];ln=struct.unpack_from('<i',b,pos)[0];off=pos+((ln+7)&~3)
print('readable',b[off+4+48+37])
a=[(x-.007 if x< -1.08 else x+.007 if x>-.02 else x,y-.01 if y<.03 else y+.006 if y>2.48 else y,z) for x,y,z in v]
print([(min(d),max(d)) for d in zip(*a)])
assert all(abs(m-e)<.00001 for m,e in zip([min(x for x,y,z in a),max(x for x,y,z in a),min(y for x,y,z in a),max(y for x,y,z in a)],[-1.1,0,0,2.5]))
assert 1.093-.13*.13>1.065 and 1.093+.13*.13<1.117
