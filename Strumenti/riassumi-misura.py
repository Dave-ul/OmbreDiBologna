import re,sys
def ts(l):
    m=re.search(r':(\d{4})/(\d\d)(\d\d)(\d\d)\.(\d+):',l); 
    return int(m.group(2))*3600+int(m.group(3))*60+int(m.group(4))+float('0.'+m.group(5)) if m else None
for f in sys.argv[1:]:
    L=open(f,errors='replace').read().splitlines()
    t0=next(ts(l) for l in L if ts(l))
    mis=[l for l in L if '[Misura] scena=Bologna' in l]
    tb=ts(mis[0])-5 if mis else None
    vals=[dict(kv.split('=') for kv in re.findall(r'\w+=[\w.\-]+',l.split('"',1)[1])) for l in mis[1:]]
    fpsm=min(float(v['fpsMedio']) for v in vals); fmin=min(float(v['fpsMinimo']) for v in vals)
    heap=max(float(v['heapMB']) for v in vals); tot=max(float(v['totMB']) for v in vals)
    nav=sum('Failed to create agent' in l for l in L); exc=sum('Exception' in l for l in L)
    print(f"{f.split('/')[-1]}: gioco pronto dopo {tb-t0:.1f}s, fps medio min {fpsm}, fps peggiore {fmin}, heap {heap} MB, tot {tot} MB, navmesh {nav}, eccezioni {exc}")
