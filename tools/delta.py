# Gera um pacote só com o que mudou em relação a um .bl base (para mandar pouco ao PC de teste).
# uso: delta.py <src> <dll> <base.bl> <delta.zip>
import sys, os, zipfile, zlib, json
src, dll, base, out = sys.argv[1:5]
with zipfile.ZipFile(base) as z:
    antigo = {i.filename: (i.CRC, i.file_size) for i in z.infolist()}
novo = {}
for dp, dn, fn in os.walk(src):
    dn.sort()
    for f in sorted(fn):
        if f.endswith('.cs'): continue
        p = os.path.join(dp, f)
        novo[os.path.relpath(p, src)] = p
novo[os.path.basename(dll)] = dll
mudou = []
for rel, p in novo.items():
    with open(p, 'rb') as fh: d = fh.read()
    if antigo.get(rel) != (zlib.crc32(d) & 0xffffffff, len(d)): mudou.append(rel)
tirar = [r for r in antigo if r not in novo]
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
    for rel in mudou: z.write(novo[rel], rel)
    z.writestr('__delta__.json', json.dumps({'tirar': tirar, 'ordem': list(novo.keys())}))
print(out, os.path.getsize(out), 'mudou', len(mudou), 'tirar', len(tirar))
