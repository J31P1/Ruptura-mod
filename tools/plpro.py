# Gera com o modo Pro da PixelLab (generate-image-v2), espera o job e salva cada variante.
import sys, json, base64, time, urllib.request
key = open('/root/.secrets/pixellab').read().strip()
H = {'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'}
def req(method, path, body=None):
    r = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode() if body else None, headers=H, method=method)
    with urllib.request.urlopen(r, timeout=300) as f:
        return json.load(f)
endpoint, body, prefix = sys.argv[1], json.loads(sys.argv[2]), sys.argv[3]
j = req('POST', endpoint, body)
jid = j.get('background_job_id') or j.get('job_id') or j.get('id')
print('job', jid, {k: v for k, v in j.items() if k not in ('images',)})
for _ in range(120):
    s = req('GET', f'/background-jobs/{jid}')
    if s.get('status') in ('completed', 'failed', 'error'):
        break
    time.sleep(5)
print('status', s.get('status'), 'usage', s.get('usage'))
json.dump({k: v for k, v in s.items() if k != 'last_response'}, open(prefix + '_job.json', 'w'), default=str)
res = s.get('last_response') or s.get('result') or s
imgs = res.get('images') or []
for i, im in enumerate(imgs):
    b = im['base64'].split(',', 1)[-1] if isinstance(im, dict) else im.split(',', 1)[-1]
    open(f'{prefix}_{i:02d}.png', 'wb').write(base64.b64decode(b))
print('saved', len(imgs), 'keys', list(res.keys())[:10])
