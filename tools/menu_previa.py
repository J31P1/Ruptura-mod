# Prévia do menu animado da lore (os mesmos efeitos que o ModMenu vai desenhar no jogo).
# Uso: python3 menu_previa.py saida.mp4 [segundos] [musica.mp3]
import sys, json, math, subprocess
import numpy as np
from PIL import Image, ImageFilter

R = '/mnt/project-files/ruptura/arte/menu/'
C = R + 'camadas/'
saida = sys.argv[1]; DUR = float(sys.argv[2]) if len(sys.argv) > 2 else 16; MUS = sys.argv[3] if len(sys.argv) > 3 else None
FPS = 24; W, H = 640, 360; S = 3                       # o fundo é 640x360 desenhado a 3x (1920x1080)

def carregar(n): return np.array(Image.open(C + n).convert('RGBA')).astype(np.float32) / 255
base = carregar('base.png')[..., :3]
mk = {k: carregar(f'b_{k}.png')[..., 3] for k in ['fios', 'ouro', 'borda', 'cristal', 'horizonte', 'lava', 'cachoeira', 'fogo']}
def halo(m, r):
    im = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))
    return np.array(im).astype(np.float32) / 255
halos = {k: halo(mk[k], r) for k, r in [('borda', 3), ('ouro', 4), ('cristal', 3), ('horizonte', 5), ('lava', 4), ('fogo', 6)]}
agulhas = [(a, carregar(a['arquivo'])) for a in json.load(open(C + 'agulhas.json'))]
estrelas = json.load(open(C + 'estrelas.json'))
logo = Image.open(R + 'lore_logo/00.png').convert('RGBA')
logo = logo.resize((logo.width * 2, logo.height * 2), Image.NEAREST)
la = np.array(logo).astype(np.float32) / 255
lr, lg, lb = la[..., 0], la[..., 1], la[..., 2]
logo_brilho = ((lb > 0.7) & (lr > 0.5) & (lg < 0.55) & (la[..., 3] > 0.5)).astype(np.float32)   # a fenda violeta do logo
logo_halo = np.array(Image.fromarray((logo_brilho * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))).astype(np.float32) / 255

rng = np.random.default_rng(3)
Y, X = np.mgrid[0:H, 0:W]
# névoa: ruído suave que se repete na horizontal
def ruido(w, h, esc, seed):
    g = np.random.default_rng(seed).random((h // esc + 2, w // esc + 1))
    g = np.concatenate([g, g[:, :1]], 1)
    im = Image.fromarray((g * 255).astype(np.uint8)).resize(((w // esc + 1) * esc, (h // esc + 2) * esc), Image.BICUBIC)
    return np.array(im).astype(np.float32)[:h, :w] / 255
nevoa1 = ruido(W, 70, 22, 1); nevoa2 = ruido(W, 70, 14, 2)
# fundo do rasgo por coluna (de onde caem as partículas douradas)
borda_ys = [np.where(mk['borda'][:, x] > 0)[0] for x in range(W)]
cols_borda = [x for x in range(W) if len(borda_ys[x])]
fundo_borda = {x: int(borda_ys[x].max()) for x in cols_borda}
motas = [dict(x=rng.choice(cols_borda), fase=rng.random(), per=rng.uniform(5, 9), amp=rng.uniform(2, 6), q=rng.uniform(40, 90)) for _ in range(46)]
faiscas = [dict(fase=rng.random(), per=rng.uniform(2.2, 3.6), dx=rng.uniform(-6, 6)) for _ in range(18)]
brasas = [dict(fase=rng.random(), per=rng.uniform(1.2, 2.2), dx=rng.uniform(-4, 4)) for _ in range(8)]
est = [dict(x=x, y=y, f=rng.uniform(0.2, 0.9), p=rng.random()) for x, y in estrelas]
PULSO = 7.0                                           # a cada 7 s o rasgo pulsa

def quadro(t):
    img = base.copy(); add = np.zeros((H, W, 3), np.float32); hl = np.zeros((H, W, 3), np.float32)
    pulso = math.exp(-((t % PULSO)) / 0.35) + 0.5 * math.exp(-(((t % PULSO) - 0.5) % PULSO) / 0.25)
    resp = 0.5 + 0.5 * math.sin(t * 2 * math.pi / 3.5)
    # agulhas flutuando no vazio
    for i, (a, spr) in enumerate(agulhas):
        dy = round(1.6 * math.sin(t * 2 * math.pi / (4.0 + i * 0.7) + i)); dx = round(0.8 * math.sin(t * 2 * math.pi / (6.0 + i) + i * 2))
        x0, y0 = a['x'] + dx, a['y'] + dy; h_, w_ = spr.shape[:2]
        reg = img[y0:y0 + h_, x0:x0 + w_]; al = spr[:reg.shape[0], :reg.shape[1], 3:4]
        reg[:] = reg * (1 - al) + spr[:reg.shape[0], :reg.shape[1], :3] * al
    # estrelas piscando
    for e in est:
        k = max(0, math.sin(t * 2 * math.pi * e['f'] + e['p'] * 6.28)) ** 3
        add[e['y'], e['x']] += 0.7 * k
        if k > 0.8:
            for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if 0 <= e['x'] + ox < W and 0 <= e['y'] + oy < H: add[e['y'] + oy, e['x'] + ox] += 0.25 * k
    # borda do rasgo e costura dourada
    ib = 0.18 + 0.12 * resp + 0.7 * pulso
    add += mk['borda'][..., None] * np.array([0.55, 0.35, 0.75]) * ib
    hl += halos['borda'][..., None] * np.array([0.6, 0.3, 0.9]) * (0.35 + 0.9 * pulso)
    io = 0.12 + 0.1 * math.sin(t * 2 * math.pi / 2.3) + 0.4 * pulso
    add += mk['ouro'][..., None] * np.array([0.6, 0.45, 0.2]) * io
    hl += halos['ouro'][..., None] * np.array([0.8, 0.6, 0.25]) * (0.3 + 0.1 * math.sin(t * 9) + 0.6 * pulso)
    # brilho que desce pelos fios pendurados
    onda = ((Y * 0.09 - t * 0.6 + (X * 0.37 % 1.0)) % 1.0) < 0.12
    add += (mk['fios'] * onda)[..., None] * np.array([0.7, 0.55, 0.25])
    # cristais e horizonte
    fase_x = np.sin(X * 0.05 + t * 1.7) * 0.5 + 0.5
    add += (mk['cristal'] * fase_x)[..., None] * np.array([0.25, 0.05, 0.3])
    hl += (halos['cristal'] * (0.5 + 0.5 * fase_x))[..., None] * np.array([0.5, 0.1, 0.6]) * 0.6
    hl += halos['horizonte'][..., None] * np.array([0.6, 0.2, 0.7]) * (0.25 + 0.15 * math.sin(t * 2.1) + 0.5 * pulso)
    # lava respirando
    lv = 0.12 + 0.1 * np.sin(X * 0.08 - t * 1.3) * np.sin(Y * 0.11 + t * 0.9)
    add += (mk['lava'] * lv)[..., None] * np.array([1.0, 0.45, 0.1])
    hl += halos['lava'][..., None] * np.array([0.6, 0.18, 0.02]) * (0.35 + 0.1 * math.sin(t * 1.7))
    # cachoeiras correndo
    corre = ((Y - t * 16 + (X * 0.61 % 1.0) * 7) % 7) < 1.2
    add += (mk['cachoeira'] * corre)[..., None] * np.array([0.14, 0.16, 0.22])
    # fogueira
    fl = 0.25 + 0.25 * math.sin(t * 23) * math.sin(t * 7.3) + 0.1 * math.sin(t * 41)
    add += mk['fogo'][..., None] * np.array([0.8, 0.5, 0.1]) * fl
    hl += halos['fogo'][..., None] * np.array([0.9, 0.45, 0.1]) * (0.45 + 0.25 * fl)
    for b in brasas:
        u = ((t / b['per']) + b['fase']) % 1.0
        x = int(167 + b['dx'] * u + math.sin(u * 9 + b['fase'] * 6) * 2); y = int(236 - u * 26)
        add[y, x] += np.array([1.0, 0.6, 0.2]) * (1 - u)
    # faíscas subindo pelo feixe
    for f in faiscas:
        u = ((t / f['per']) + f['fase']) % 1.0
        x = int(331 + f['dx'] * (1 - u) + math.sin(u * 12 + f['fase'] * 6)); y = int(212 - u * 100)
        if 0 <= x < W and 0 <= y < H: add[y, x] += np.array([1.0, 0.85, 0.45]) * math.sin(u * math.pi)
    # motas douradas caindo do rasgo
    for m in motas:
        u = ((t / m['per']) + m['fase']) % 1.0
        x = int(m['x'] + math.sin(u * 6.28 * 1.5 + m['fase'] * 6) * m['amp']); y = int(fundo_borda[m['x']] + 2 + u * m['q'])
        if 0 <= x < W and 0 <= y < H: add[y, x] += np.array([0.9, 0.75, 0.35]) * math.sin(u * math.pi) * 0.9
    img = np.clip(img + add, 0, 1)
    # névoa no vale (duas camadas em velocidades diferentes)
    for nv, y0, vel, a, cor in ((nevoa1, 205, 3.0, 0.22, (0.42, 0.32, 0.62)), (nevoa2, 262, 6.5, 0.18, (0.35, 0.25, 0.5))):
        sh = int(t * vel) % W; n = np.roll(nv, -sh, axis=1)
        al = np.clip((n - 0.45) * 2.2, 0, 1) * a
        fade = np.sin(np.linspace(0, math.pi, nv.shape[0]))[:, None]
        al = (al * fade)[..., None]; reg = img[y0:y0 + nv.shape[0]]
        reg[:] = reg * (1 - al) + np.array(cor) * al
    # clarão do pulso na tela toda
    img = np.clip(img + np.array([0.35, 0.15, 0.5]) * 0.07 * pulso, 0, 1)
    grande = np.array(Image.fromarray((img * 255).astype(np.uint8)).resize((W * S, H * S), Image.NEAREST)).astype(np.float32) / 255
    hl_g = np.array(Image.fromarray((np.clip(hl, 0, 1) * 255).astype(np.uint8)).resize((W * S, H * S), Image.BILINEAR)).astype(np.float32) / 255
    grande = np.clip(grande + hl_g * 0.55, 0, 1)
    # logo no alto, balançando de leve
    lx = (W * S - la.shape[1]) // 2; ly = 40 + round(6 * math.sin(t * 2 * math.pi / 4.5))
    reg = grande[ly:ly + la.shape[0], lx:lx + la.shape[1]]; al = la[..., 3:4]
    reg[:] = reg * (1 - al) + la[..., :3] * al
    reg += (logo_brilho * (0.15 + 0.6 * pulso))[..., None] * np.array([0.5, 0.25, 0.7])
    reg += (logo_halo * (0.25 + 0.15 * resp + 0.8 * pulso))[..., None] * np.array([0.5, 0.2, 0.7])
    np.clip(reg, 0, 1, out=reg)
    return (grande * 255).astype(np.uint8)

cmd = ['ffmpeg', '-nostdin', '-loglevel', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W*S}x{H*S}', '-r', str(FPS), '-i', '-']
if MUS: cmd += ['-i', MUS, '-af', f'afade=t=in:d=1.5,afade=t=out:st={DUR-2}:d=2', '-shortest', '-c:a', 'aac', '-b:a', '128k']
cmd += ['-c:v', 'libx264', '-preset', 'medium', '-crf', '20', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', saida]
p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
for i in range(int(DUR * FPS)):
    fr = quadro(i / FPS)
    if i == int(1.5 * FPS): Image.fromarray(fr).save(saida.rsplit('.', 1)[0] + '_quadro.png')
    p.stdin.write(fr.tobytes())
p.stdin.close(); p.wait(); print(saida)
