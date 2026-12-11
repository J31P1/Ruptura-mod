# Animações a partir de um quadro (animate-with-text-v3). Uso: python3 anim_run.py jobs.json
# jobs.json: [[prefixo_saida, primeiro_quadro, acao, quadros, ultimo_quadro_opcional], ...]; pula se <prefixo>_01.png existe.
import sys, json, base64, time, os, urllib.request, concurrent.futures as cf
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=300) as f: return json.load(f)
def b64(p): return base64.b64encode(open(p, 'rb').read()).decode()
def run(job):
    name, first, action, n = job[:4]
    last = job[4] if len(job) > 4 else None
    if os.path.exists(f'{name}_01.png'): return name, 'existe'
    os.makedirs(os.path.dirname(name), exist_ok=True)
    body = {'first_frame': {'type': 'base64', 'base64': b64(first)}, 'action': action, 'frame_count': n, 'no_background': True, 'enhance_prompt': True}
    if last: body['last_frame'] = {'type': 'base64', 'base64': b64(last)}
    try: jid = req('POST', '/animate-with-text-v3', body).get('background_job_id')
    except Exception as e: return name, 'erro', str(e)[:200]
    s = {}
    for _ in range(100):
        time.sleep(6)
        try: s = req('GET', f'/background-jobs/{jid}')
        except Exception: continue
        if s.get('status') in ('completed', 'failed', 'error'): break
    imgs = (s.get('last_response') or {}).get('images') or []
    for i, im in enumerate(imgs):
        open(f'{name}_{i:02d}.png', 'wb').write(base64.b64decode(im['base64'].split(',', 1)[-1]))
    return name, s.get('status'), s.get('usage'), len(imgs)
jobs = json.load(open(sys.argv[1]))
with cf.ThreadPoolExecutor(6) as ex:
    for r in ex.map(run, jobs): print(r, flush=True)
