# Desenha a arte dos medidores (estrelas, aro, cristais, frutas, poções e blocos de cristal) em pixel art com volume.
import sys, math, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

SAIDA = sys.argv[1]
CORES = {'Almas': (128, 168, 74), 'Feiticaria': (246, 120, 204), 'Fe': (255, 226, 120)}
SS = 8

def mascara(w, h, desenhar):
    im = Image.new('L', (w*SS, h*SS), 0)
    desenhar(ImageDraw.Draw(im), SS)
    a = np.asarray(im.resize((w, h), Image.BOX)).astype(np.float32)/255
    return a > 0.5

def hsv_mix(c, f):
    c = np.array(c, np.float32)/255
    return np.clip(c*f, 0, 1) if f <= 1 else np.clip(c + (1-c)*(f-1), 0, 1)

def volume(mask, base, luz=(-0.6, -0.7, 0.7), forca=1.0, plano=None):
    """mask bool; base HxWx3 em 0..1; devolve cor com relevo, brilho e borda escura."""
    d = ndimage.distance_transform_edt(mask)
    r = max(1.5, d.max())
    h = np.sin(np.clip(d/r, 0, 1)*np.pi/2)
    if plano is not None: h = 0.6*h + 0.4*plano
    h = ndimage.gaussian_filter(h, 0.7)
    gy, gx = np.gradient(h)
    n = np.dstack([-gx*5*forca, -gy*5*forca, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    L = np.array(luz, np.float32); L /= np.linalg.norm(L)
    dif = np.clip(n @ L, 0, 1)
    R = 2*(n @ L)[..., None]*n - L
    spec = np.clip(R[..., 2], 0, 1)**14
    cor = base*(0.45 + 0.8*dif)[..., None] + 0.7*spec[..., None]
    return np.clip(cor, 0, 1)

def contorno(mask, cor, escuro):
    borda = mask & ~ndimage.binary_erosion(mask)
    cor = cor.copy(); cor[borda] = cor[borda]*0.35 + np.array(escuro)*0.65
    return cor

def quantiza(cor, niveis=7):
    return np.round(cor*niveis)/niveis

def salvar(nome, cor, alfa):
    rgba = np.dstack([np.clip(cor, 0, 1), alfa.astype(np.float32)])
    Image.fromarray((rgba*255).astype(np.uint8), 'RGBA').save(f'{SAIDA}/{nome}.png')

def estrela_pts(cx, cy, R, r, rot=-math.pi/2):
    p = []
    for i in range(10):
        a = rot + i*math.pi/5
        rr = R if i % 2 == 0 else r
        p.append((cx + rr*math.cos(a), cy + rr*math.sin(a)))
    return p

def estrela(nome, c, w=22, h=22):
    m = mascara(w, h, lambda d, s: d.polygon([(x*s, y*s) for x, y in estrela_pts(w/2, h/2+0.6, 10.6, 4.6)], fill=255))
    yy = np.linspace(0, 1, h)[:, None]*np.ones((1, w))
    base = np.dstack([hsv_mix(c, 1.25 - 0.55*v) for v in yy.ravel()]).T.reshape(w, h, 3).transpose(1, 0, 2) if False else None
    cc = np.array(c, np.float32)/255
    base = cc*(1.35 - 0.45*yy)[..., None]
    base = np.clip(base + (1 - cc)*np.clip(0.6 - yy, 0, 1)[..., None]*0.7, 0, 1)
    cor = volume(m, base, forca=1.3)
    # miolo claro como a estrela de mana
    nucleo = mascara(w, h, lambda d, s: d.polygon([(x*s, y*s) for x, y in estrela_pts(w/2-0.5, h/2, 4.2, 1.9)], fill=255))
    cor[nucleo] = cor[nucleo]*0.4 + 0.6
    cor = contorno(m, cor, (cc*0.25).tolist())
    salvar(nome, quantiza(cor, 9), m)

def aro(nome, w=26, h=26):
    fora = mascara(w, h, lambda d, s: d.polygon([(x*s, y*s) for x, y in estrela_pts(w/2, h/2+0.7, 12.8, 5.6)], fill=255))
    dentro = mascara(w, h, lambda d, s: d.polygon([(x*s, y*s) for x, y in estrela_pts(w/2, h/2+0.7, 10.4, 4.5)], fill=255))
    m = fora & ~dentro
    ouro = np.array((255, 200, 70), np.float32)/255
    cor = volume(fora, np.ones((h, w, 3))*ouro, forca=1.6)
    cor = contorno(m, cor, (0.35, 0.2, 0.05))
    salvar(nome, quantiza(cor, 9), m)

def cristal_formas(d, s, ox, oy, esc=1.0):
    # três prismas: (base x, base y, largura, altura, inclinação)
    formas = [(-4.6, 0, 5.0, 11, -2.4), (4.7, 0, 4.8, 10, 2.2), (0, 0, 5.6, 16, 0.0)]
    faces = []
    for bx, by, lw, alt, inc in formas:
        bx, lw, alt, inc = bx*esc, lw*esc, alt*esc, inc*esc
        x0, x1 = ox + bx - lw/2, ox + bx + lw/2
        meio = ox + bx + inc*0.3
        topo = (ox + bx + inc, oy - alt)
        esq = [(x0, oy), (meio, oy + 1.2*esc), (meio + inc*0.15, oy - alt*0.72), topo, (x0 + inc*0.6, oy - alt*0.72)]
        dir_ = [(meio, oy + 1.2*esc), (x1, oy), (x1 + inc*0.6, oy - alt*0.72), topo, (meio + inc*0.15, oy - alt*0.72)]
        faces.append((esq, dir_))
    return faces

def cristal(nome, c, w, h, ox, oy, esc, alvo=None):
    cc = np.array(c, np.float32)/255
    cor = np.zeros((h, w, 3), np.float32); total = np.zeros((h, w), bool)
    pedra = mascara(w, h, lambda d, s: d.ellipse([(ox-8.6*esc)*s, (oy-3.2*esc)*s, (ox+8.6*esc)*s, (oy+1.6*esc)*s], fill=255))
    cp = volume(pedra, np.ones((h, w, 3))*np.array((0.42, 0.38, 0.4)), forca=1.2)
    cp = contorno(pedra, cp, (0.12, 0.1, 0.12))
    for esq, dir_ in cristal_formas(None, SS, ox, oy - 1.2*esc, esc):
        for pts, f in ((esq, 1.25), (dir_, 0.72)):
            m = mascara(w, h, lambda d, s, pts=pts: d.polygon([(x*s, y*s) for x, y in pts], fill=255))
            yy = np.linspace(0, 1, h)[:, None]*np.ones((1, w))
            face = hsv_mix(c, f)[None, None, :]*(1.1 - 0.35*yy)[..., None]
            cor[m] = np.clip(face, 0, 1)[m]; total |= m
    cor = volume(total, cor, forca=0.5)
    so_pedra = pedra & ~total
    cor[so_pedra] = cp[so_pedra]
    # brilho nas pontas e um reflexo vertical
    brilho = mascara(w, h, lambda d, s: [d.line([((ox-0.6)*s, (oy-14*esc)*s), ((ox-0.6)*s, (oy-6*esc)*s)], fill=255, width=int(s*0.9))])
    cor[brilho & total] = 0.25*cor[brilho & total] + 0.75
    cor = contorno(total, cor, (cc*0.22).tolist())
    return quantiza(cor, 10), total | pedra

def fruta(nome, c, w=22, h=24):
    cc = np.array(c, np.float32)/255
    corpo = mascara(w, h, lambda d, s: [d.ellipse([3*s, 6*s, 19*s, 22*s], fill=255), d.ellipse([5*s, 4*s, 13*s, 12*s], fill=255), d.ellipse([9*s, 4*s, 17*s, 12*s], fill=255)])
    folha = mascara(w, h, lambda d, s: d.polygon([(11*s, 6*s), (14*s, 1*s), (18.5*s, 1.5*s), (15*s, 5.5*s)], fill=255))
    talo = mascara(w, h, lambda d, s: d.line([(11*s, 7*s), (11.5*s, 2.5*s)], fill=255, width=int(1.2*s)))
    yy = np.linspace(0, 1, h)[:, None]*np.ones((1, w))
    base = np.clip(cc*(1.2 - 0.5*yy)[..., None], 0, 1)
    cor = volume(corpo, base, forca=1.4)
    marca = mascara(w, h, lambda d, s: d.polygon([(x*s, y*s) for x, y in estrela_pts(11, 14.5, 3.6, 1.6)], fill=255))
    cor[marca] = cor[marca]*0.45 + 0.55
    cor = contorno(corpo, cor, (cc*0.22).tolist())
    verde = np.array((0.35, 0.7, 0.3), np.float32)
    cf = volume(folha, np.ones((h, w, 3))*verde, forca=1.0); cf = contorno(folha, cf, (0.08, 0.2, 0.06))
    cor[folha] = cf[folha]
    cor[talo & ~corpo] = (0.36, 0.24, 0.12)
    m = corpo | folha | talo
    salvar(nome, quantiza(cor, 9), m)

def pocao(nome, c, maior):
    w, h = (20, 28) if maior else (16, 24)
    cc = np.array(c, np.float32)/255
    if maior:
        frasco = lambda d, s: [d.ellipse([1*s, 9*s, 19*s, 27*s], fill=255), d.rectangle([7*s, 3*s, 13*s, 11*s], fill=255)]
        rolha = lambda d, s: d.rectangle([6*s, 0*s, 14*s, 4*s], fill=255)
        nivel = 13
    else:
        frasco = lambda d, s: [d.ellipse([1*s, 8*s, 15*s, 23*s], fill=255), d.rectangle([5*s, 3*s, 11*s, 10*s], fill=255)]
        rolha = lambda d, s: d.rectangle([4.5*s, 0*s, 11.5*s, 3.5*s], fill=255)
        nivel = 12
    mf = mascara(w, h, frasco); mr = mascara(w, h, rolha) & ~mf | (mascara(w, h, rolha) & (np.arange(h)[:, None] < 3))
    vidro = np.ones((h, w, 3), np.float32)*np.array((0.78, 0.86, 0.95))
    cor = volume(mf, vidro*0.55, forca=1.0)
    liq = mf & (np.arange(h)[:, None] >= nivel)
    yy = np.linspace(0, 1, h)[:, None]*np.ones((1, w))
    cl = volume(liq, np.clip(cc*(1.25 - 0.6*yy)[..., None], 0, 1), forca=1.3)
    cor[liq] = cl[liq]
    # reflexo no vidro
    refl = mascara(w, h, lambda d, s: d.line([(4*s, (nivel+2)*s), (4*s, (h-6)*s)], fill=255, width=int(1.3*s)))
    cor[refl & mf] = cor[refl & mf]*0.3 + 0.7
    # bolhas
    for bx, by in ((w*0.6, nivel + 4), (w*0.45, nivel + 7)):
        bx, by = int(bx), int(by)
        if 0 <= by < h and liq[by, bx]: cor[by, bx] = cor[by, bx]*0.4 + 0.6
    if maior:
        faixa = mf & (np.abs(np.arange(h)[:, None] - (nivel + 2)) < 1) & liq
        cor[faixa] = (0.95, 0.8, 0.35)
    cor = contorno(mf, cor, (cc*0.2).tolist())
    madeira = volume(mr, np.ones((h, w, 3))*np.array((0.62, 0.42, 0.24)), forca=1.0)
    madeira = contorno(mr, madeira, (0.22, 0.12, 0.05))
    cor[mr] = madeira[mr]
    salvar(nome, quantiza(cor, 9), mf | mr)

def bloco(nome, c):
    # cristal 2x2: 32x32 desenhado inteiro, depois cortado em quatro quadros de 16 com 2 px de espaço (folha 36x36)
    cor, m = cristal(None, c, 32, 32, 16, 30, 1.65)
    folha = np.zeros((36, 36, 4), np.float32)
    rgba = np.dstack([cor, m.astype(np.float32)])
    for i in range(2):
        for j in range(2):
            folha[j*18:j*18+16, i*18:i*18+16] = rgba[j*16:j*16+16, i*16:i*16+16]
    Image.fromarray((folha*255).astype(np.uint8), 'RGBA').save(f'{SAIDA}/{nome}.png')

for k, c in CORES.items():
    estrela('Estrela' + k, c)
    cor, m = cristal(None, c, 22, 24, 11, 22, 1.05)
    salvar('CristalDe' + k, cor, m)
    fruta('FrutaDe' + k, c)
    pocao('PocaoDe' + k, c, False)
    pocao('PocaoMaiorDe' + k, c, True)
    bloco('CristalTile' + k, c)
aro('EstrelaAro')
print('ok')
