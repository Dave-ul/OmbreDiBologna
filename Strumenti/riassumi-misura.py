import re,sys
def ts(l):
    m=re.search(r':(\d{4})/(\d\d)(\d\d)(\d\d)\.(\d+):',l); 
    return int(m.group(2))*3600+int(m.group(3))*60+int(m.group(4))+float('0.'+m.group(5)) if m else None

# Le chiavi dei contatori arrivano dalle righe nuove ([Misura] dc=… triK=…); le righe vecchie non le hanno e
# restano valide: quello che manca si dice "nd".
CONTATORI=[('dc','dcMax'),('setpass',None),('batch',None),('triK','triKMax'),('ombre','ombreMax'),
           ('gcKB','gcKBMax'),('memMB','memMBMax'),('texMB',None),('meshMB',None),('audioMB',None),('animMB',None)]

def lettura(l):
    try:
        return dict(kv.split('=') for kv in re.findall(r'\w+=[\w.\-]+',l.split('"',1)[1]))
    except IndexError:
        return dict(kv.split('=') for kv in re.findall(r'\w+=[\w.\-]+',l))

def estremo(vals, chiavi, massimo_vero):
    numeri=[]
    for v in vals:
        for k in chiavi:
            if v.get(k, 'nd') != 'nd':
                try:
                    numeri.append(float(v[k]))
                except ValueError:
                    pass
    if not numeri:
        return None
    return max(numeri) if massimo_vero else min(numeri)

def numero(valore):
    return 'nd' if valore is None else f"{valore:g}"

for f in sys.argv[1:]:
    L=open(f,errors='replace').read().splitlines()
    marche=[ts(l) for l in L if ts(l)]
    t0=marche[0] if marche else None
    mis=[l for l in L if '[Misura] scena=Bologna' in l] or [l for l in L if '[Misura] scena=' in l]  # il menu non ha Bologna
    tb=ts(mis[0])-5 if mis and ts(mis[0]) is not None else None
    vals=[lettura(l) for l in mis[1:]]
    fpsm=estremo(vals,['fpsMedio'],False); fmin=estremo(vals,['fpsMinimo'],False)
    heap=estremo(vals,['heapMB'],True); tot=estremo(vals,['totMB'],True)
    nav=sum('Failed to create agent' in l for l in L); exc=sum('Exception' in l for l in L)
    contatori=', '.join(f"{chiave} {numero(estremo(vals,[chiave] + ([m] if m else []),True))}"
                        for chiave,m in CONTATORI)
    pronta='?' if tb is None or t0 is None else f"{tb-t0:.1f}"
    print(f"{f.split('/')[-1]}: gioco pronto dopo {pronta}s, fps medio min {numero(fpsm)}, fps peggiore {numero(fmin)}, "
          f"heap {numero(heap)} MB, tot {numero(tot)} MB, navmesh {nav}, eccezioni {exc}; massimi: {contatori}")
