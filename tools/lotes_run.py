# Roda lotes do catalogo/lotes.csv no generate-image-v2 (32 px, 64 variantes, 10 gerações cada).
# Uso: python3 lotes_run.py L001 L002 ...   Saída: arte/bruto/itens/<lote>/NN.png + folha de contato.
import sys, csv, json, base64, time, os, urllib.request, concurrent.futures as cf
from PIL import Image
R = '/mnt/project-files/ruptura/'
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=300) as f: return json.load(f)
STY = R + 'arte/bruto/p_faca_13.png'
if not os.path.exists(STY): STY = '/tmp/pl/p_faca_13.png'
STYLE = base64.b64encode(open(STY, 'rb').read()).decode(); SW, SH = Image.open(STY).size
def run(l):
    out = R + 'arte/bruto/itens/' + l['lote']; os.makedirs(out, exist_ok=True)
    body = {'description': l['prompt'], 'image_size': {'width': 32, 'height': 32}, 'no_background': True,
            'style_image': {'image': {'type': 'base64', 'base64': STYLE}, 'size': {'width': SW, 'height': SH}},
            'style_options': {'color_palette': False, 'outline': True, 'detail': True, 'shading': True}}
    for tent in range(3):
        try: jid = req('POST', '/generate-image-v2', body).get('background_job_id'); break
        except Exception as e: err = e; time.sleep(10)
    else: return l['lote'], 'erro', str(err), 0
    for _ in range(150):
        time.sleep(6)
        try: s = req('GET', f'/background-jobs/{jid}')
        except Exception: continue
        if s.get('status') in ('completed', 'failed', 'error'): break
    imgs = (s.get('last_response') or {}).get('images') or []
    folha = Image.new('RGBA', (8 * 72, 8 * 72), (40, 40, 48, 255))
    for i, im in enumerate(imgs):
        p = f'{out}/{i:02d}.png'; open(p, 'wb').write(base64.b64decode(im['base64'].split(',', 1)[-1]))
        g = Image.open(p).convert('RGBA').resize((64, 64), Image.NEAREST)
        folha.alpha_composite(g, (i % 8 * 72 + 4, i // 8 * 72 + 4))
    folha.save(f'/tmp/itens/{l["lote"]}.png')
    return l['lote'], s.get('status'), s.get('usage'), len(imgs)
lotes = {l['lote']: l for l in csv.DictReader(open(os.environ.get('LOTES', R + 'catalogo/lotes.csv')))}
alvo = [lotes[k] for k in sys.argv[1:]]
res = {}
with cf.ThreadPoolExecutor(4) as ex:
    for r in ex.map(run, alvo): print(r, flush=True); res[r[0]] = r
rows = list(csv.DictReader(open(os.environ.get('LOTES', R + 'catalogo/lotes.csv'))))
for row in rows:
    if row['lote'] in res and res[row['lote']][3]: row['status'] = 'gerado'
with open(os.environ.get('LOTES', R + 'catalogo/lotes.csv'), 'w', newline='') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)
