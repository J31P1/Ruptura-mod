# Músicas na PixelLab. Uso: python3 music_run.py jobs.json
# jobs.json: [[nome, estilo, bpm, segundos], ...] -> audio/musica/<nome>_t1.mp3 e _t2.mp3 (+ .json com dados)
# Loop: python3 music_run.py --loop <song_id> <nome>  -> <nome>_loop1.mp3/_loop2.mp3 com loop_start_s/loop_end_s no .json
import sys, json, time, os, urllib.request, urllib.error, concurrent.futures as cf
R = '/mnt/project-files/ruptura/audio/musica/'
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=120) as f: return json.load(f)
def baixar(url, out):
    for t in range(4):
        try:
            open(out, 'wb').write(urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'curl/8.5.0'}), timeout=180).read()); return True
        except Exception: time.sleep(5)
    return False
def esperar(songs, nome, suf):
    res = []
    for i, sg in enumerate(songs):
        s = {}
        for _ in range(60):
            time.sleep(10)
            try: s = req('GET', f"/music/{sg['id']}")
            except Exception: continue
            if s.get('status') in ('completed', 'failed'): break
        if s.get('status') == 'completed':
            out = f'{R}{nome}_{suf}{i+1}.mp3'; baixar(s['audio_url'], out)
            res.append({k: s.get(k) for k in ('id', 'duration_ms', 'loop_start_s', 'loop_end_s', 'audio_url')} | {'arquivo': out})
        else: res.append({'id': sg['id'], 'status': s.get('status'), 'erro': s.get('error')})
    json.dump(res, open(f'{R}{nome}_{suf}.json', 'w'), indent=1)
    return nome, suf, [r.get('duration_ms') or r.get('status') for r in res]
def run(job):
    nome, estilo, bpm, seg = job
    if os.path.exists(f'{R}{nome}_t.json'): return nome, 'existe'
    j = req('POST', '/music', {'style': estilo, 'instrumental': True, 'bpm': bpm, 'length_s': seg, 'name': 'ruptura_' + nome})
    return esperar(j['songs'], nome, 't')
if sys.argv[1] == '--loop':
    for tent in range(8):                      # a API recusa (429) se outra música estiver sendo feita
        try: j = req('POST', f'/music/{sys.argv[2]}/loop'); break
        except urllib.error.HTTPError as e:
            if e.code != 429 or tent == 7: raise
            time.sleep(45)
    print(esperar(j.get('songs') or [j.get('song')], sys.argv[3], 'loop'))
else:
    jobs = json.load(open(sys.argv[1]))
    with cf.ThreadPoolExecutor(3) as ex:
        for r in ex.map(run, jobs): print(r, flush=True)
