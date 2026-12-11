# Monta o .bl novo no PC a partir do .bl base e do delta. uso: aplica_delta.py <base.bl> <delta.zip> <novo.bl>
import sys, zipfile, json, hashlib
base, delta, out = sys.argv[1:4]
with zipfile.ZipFile(base) as zb, zipfile.ZipFile(delta) as zd, zipfile.ZipFile(out, 'w', zipfile.ZIP_STORED) as zo:
    info = json.loads(zd.read('__delta__.json'))
    nd = set(zd.namelist())
    for rel in info['ordem']:
        zo.writestr(rel, zd.read(rel) if rel in nd else zb.read(rel))
h = hashlib.md5()
with open(out, 'rb') as f:
    for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
print(out, h.hexdigest())
