from pathlib import Path
def start(n):
 global p,s
 p=Path(n+'.cs');s=p.read_text(encoding='utf-8-sig')
def r(a,b):
 global s
 assert a in s,a
 s=s.replace(a,b)
def cut(a,b,v):
 r(s[s.index(a):s.index(b,s.index(a))],v)
def save():p.write_text(s,encoding='utf-8')
