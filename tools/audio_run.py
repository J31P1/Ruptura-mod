# Gera efeitos sonoros na PixelLab (POST /v2/sound-effects). Uso: python3 audio_run.py jobs.json
# jobs.json: [[pasta, nome, prompt, segundos], ...]. Saída: audio/sfx/<pasta>/<nome>.wav; pula o que já existe.
import sys, json, time, os, urllib.request, concurrent.futures as cf
R = '/mnt/project-files/ruptura/audio/sfx/'
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=120) as f: return json.load(f)
def run(job):
    pasta, nome, prompt, seg = job
    out = f'{R}{pasta}/{nome}.wav'
    if os.path.exists(out): return nome, 'existe', 0
    os.makedirs(R + pasta, exist_ok=True)
    try: j = req('POST', '/sound-effects', {'prompt': prompt, 'seconds': seg, 'name': f'ruptura_{pasta}_{nome}'})
    except Exception as e: return nome, 'erro post', str(e)[:200]
    sid = (j.get('sound_effect') or {}).get('id') or j.get('id')
    s = {}
    for _ in range(60):
        time.sleep(4)
        try: s = req('GET', f'/sound-effects/{sid}')
        except Exception: continue
        if s.get('status') in ('completed', 'failed'): break
    if s.get('status') != 'completed': return nome, s.get('status'), s.get('error')
    for t in range(4):
        try:
            data = urllib.request.urlopen(urllib.request.Request(s['audio_url'], headers={'User-Agent': 'curl/8.5.0'}), timeout=120).read(); break
        except Exception as e:
            time.sleep(5); data = None
    if not data:
        open(R + 'pendentes.txt', 'a').write(f"{out}\t{s['audio_url']}\n"); return nome, 'download falhou'
    open(out, 'wb').write(data)
    return nome, 'ok', s.get('duration_ms'), j.get('quoted_generations')
jobs = json.load(open(sys.argv[1]))
with cf.ThreadPoolExecutor(4) as ex:
    for r in ex.map(run, jobs): print(r, flush=True)
