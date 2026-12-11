# Pedidos Pro livres (generate-image-v2). Uso: python3 pro_run.py jobs.json
# jobs.json: [[pasta_saida, descricao, largura, altura, [refs opcionais], estilo_opcional, sem_fundo_opcional], ...]; salva NN.png e folha de contato em <pasta>/folha.png
import sys, json, base64, time, os, urllib.request, concurrent.futures as cf
from PIL import Image
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=300) as f: return json.load(f)
def run(job):
    out, desc, w, h = job[:4]
    if os.path.exists(out + '/folha.png'): return out, 'existe'
    os.makedirs(out, exist_ok=True)
    body = {'description': desc, 'image_size': {'width': w, 'height': h}, 'no_background': True}
    if len(job) > 6: body['no_background'] = job[6]
    refs = job[4] if len(job) > 4 else []
    if refs:
        body['reference_images'] = [{'image': {'type': 'base64', 'base64': base64.b64encode(open(p, 'rb').read()).decode()},
                                     'size': dict(zip(('width', 'height'), Image.open(p).size))} for p in refs]
    if len(job) > 5 and job[5]:
        p = job[5]; body['style_image'] = {'image': {'type': 'base64', 'base64': base64.b64encode(open(p, 'rb').read()).decode()},
                                          'size': dict(zip(('width', 'height'), Image.open(p).size))}
    jid = req('POST', '/generate-image-v2', body).get('background_job_id'); s = {}
    for _ in range(150):
        time.sleep(6)
        try: s = req('GET', f'/background-jobs/{jid}')
        except Exception: continue
        if s.get('status') in ('completed', 'failed', 'error'): break
    imgs = (s.get('last_response') or {}).get('images') or []
    n = len(imgs); cols = 4 if n <= 16 else 8; cell = max(w, h) * 2 + 8
    folha = Image.new('RGBA', (cols * cell, ((n + cols - 1) // cols) * cell), (40, 40, 48, 255))
    for i, im in enumerate(imgs):
        p = f'{out}/{i:02d}.png'; open(p, 'wb').write(base64.b64decode(im['base64'].split(',', 1)[-1]))
        g = Image.open(p).convert('RGBA'); g = g.resize((g.width * 2, g.height * 2), Image.NEAREST)
        folha.alpha_composite(g, (i % cols * cell + 4, i // cols * cell + 4))
    if n: folha.save(out + '/folha.png')
    return out, s.get('status'), s.get('usage'), n
jobs = json.load(open(sys.argv[1]))
with cf.ThreadPoolExecutor(4) as ex:
    for r in ex.map(run, jobs): print(r, flush=True)
