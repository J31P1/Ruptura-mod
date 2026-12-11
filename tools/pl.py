# Cliente mínimo da PixelLab (v2): gera uma imagem pixflux e salva em PNG.
import sys, json, base64, urllib.request, os
key = open('/root/.secrets/pixellab').read().strip()
def call(path, body):
    req = urllib.request.Request('https://api.pixellab.ai/v2' + path, data=json.dumps(body).encode(), headers={'Authorization': 'Bearer ' + key, 'Content-Type': 'application/json'})
    with urllib.request.urlopen(req, timeout=300) as r:
        return json.load(r)
if __name__ == '__main__':
    desc, w, h, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
    extra = json.loads(sys.argv[5]) if len(sys.argv) > 5 else {}
    body = {'description': desc, 'image_size': {'width': w, 'height': h}, 'no_background': True}
    body.update(extra)
    r = call('/create-image-pixflux', body)
    b64 = r['image']['base64'].split(',', 1)[-1]
    open(out, 'wb').write(base64.b64decode(b64))
    print(out, r.get('usage'))
