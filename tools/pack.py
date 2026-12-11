import sys, os, zipfile
src, dll, out = sys.argv[1], sys.argv[2], sys.argv[3]
skip_ext = ('.cs',)
with zipfile.ZipFile(out, 'w', zipfile.ZIP_STORED) as z:
    for dp, dn, fn in os.walk(src):
        dn.sort()
        for f in sorted(fn):
            if f.endswith(skip_ext):
                continue
            p = os.path.join(dp, f)
            z.write(p, os.path.relpath(p, src))
    z.write(dll, os.path.basename(dll))
print(out)
