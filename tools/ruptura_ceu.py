# Gera a ruptura do céu (quadros animados) a partir da fenda pintada no fundo do Arauto da Cicatriz,
# e as animações dos fundos que já têm uma ruptura pintada.
import sys, math
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

SRC = sys.argv[1] if len(sys.argv) > 1 else '/tmp/src_local/Ruptura/'
OUT = sys.argv[2] if len(sys.argv) > 2 else '/tmp/pf/rup/out/'
OUT_CHEFES = sys.argv[3] if len(sys.argv) > 3 else OUT
import os; os.makedirs(OUT, exist_ok=True); os.makedirs(OUT_CHEFES + 'EstrelaDevoradora', exist_ok=True)
N = 24            # quadros do laço
rng = np.random.default_rng(7)
V8 = np.ones((3, 3), bool)
CRUZ = ndi.generate_binary_structure(2, 1)

def lum(im): return im[..., 0] * 0.3 + im[..., 1] * 0.59 + im[..., 2] * 0.11

def maior_componente(m):
    r, n = ndi.label(m, structure=V8)
    t = ndi.sum(m, r, range(1, n + 1))
    return r == (1 + int(np.argmax(t)))

def furos_pequenos(m, maximo):
    r, n = ndi.label(~m)
    t = ndi.sum(~m, r, range(1, n + 1))
    f = np.zeros_like(m)
    for i, a in enumerate(t, 1):
        if a <= maximo: f |= (r == i)
    return f

def geodesica(semente, caminho):
    """distância em passos (8 vizinhos) a partir da semente, andando só por 'caminho'"""
    d = np.full(semente.shape, -1, int)
    d[semente] = 0
    frente = semente.copy(); k = 0
    livre = caminho & ~semente
    while frente.any():
        k += 1
        nova = ndi.binary_dilation(frente, structure=V8) & livre
        d[nova] = k; livre &= ~nova; frente = nova
    return d

def analisar(im, fenda, furos, vazio_min=30):
    """separa o vazio (parte grossa) das rachaduras (linhas finas) e mede tudo o que a animação usa"""
    grosso = ndi.binary_opening(fenda, structure=V8)
    r, n = ndi.label(grosso, structure=V8)
    t = ndi.sum(grosso, r, range(1, n + 1))
    vazio = np.zeros_like(fenda)
    for i, a in enumerate(t, 1):
        if a >= vazio_min: vazio |= (r == i)
    vazio = ndi.binary_dilation(vazio, structure=V8) & fenda      # devolve a borda comida pela abertura
    vazio |= furos & ndi.binary_dilation(vazio, structure=V8, iterations=40)
    masc = fenda | furos
    vazio |= furos_pequenos(vazio | ~masc, 0) & masc
    racha = fenda & ~vazio
    borda = vazio & ~ndi.binary_erosion(vazio | racha, structure=CRUZ, border_value=1)
    borda2 = vazio & ~borda & ~ndi.binary_erosion(vazio & ~borda | racha, structure=CRUZ, border_value=1)
    dist = geodesica(vazio, racha)
    ys, xs = np.nonzero(vazio)
    c = np.array([xs.mean(), ys.mean()])
    cov = np.cov(np.stack([xs - c[0], ys - c[1]]))
    w, v = np.linalg.eigh(cov); eixo = v[:, 1]
    if eixo[0] < 0: eixo = -eixo
    Y, X = np.mgrid[0:im.shape[0], 0:im.shape[1]]
    u = (X - c[0]) * eixo[0] + (Y - c[1]) * eixo[1]
    vv = -(X - c[0]) * eixo[1] + (Y - c[1]) * eixo[0]
    fundo_dentro = ndi.distance_transform_edt(vazio)
    return dict(vazio=vazio, racha=racha, borda=borda, borda2=borda2, dist=dist, u=u, v=vv, dentro=fundo_dentro, masc=masc)

def mistura(a, b, w):
    return a + (b - a) * w[..., None]

def niveis(w, n=4):
    return np.round(np.clip(w, 0, 1) * n) / n

def quadros_da_fenda(im, A, estrelas_novas=30, forca=1.0, tinge_racha=0.30, nevoa=1.0):
    """devolve N quadros RGB (float) da região animada + a máscara dos pixels que mudam"""
    vazio, racha, borda, borda2, dist, u, v, dentro = [A[k] for k in ('vazio', 'racha', 'borda', 'borda2', 'dist', 'u', 'v', 'dentro')]
    L = lum(im)
    estrela = vazio & (L > 84) & ~borda
    escuro = vazio & ~estrela
    # cada estrela (grupo de pixels claros) ganha uma fase
    r, n = ndi.label(estrela, structure=V8)
    fase = rng.random(n + 1); ritmo = rng.integers(1, 3, n + 1)
    fase_px = fase[r]; ritmo_px = ritmo[r]
    # estrelas novas: pontos escuros longe da borda
    cand = np.argwhere(escuro & (dentro > 2.5))
    novas = cand[rng.choice(len(cand), min(estrelas_novas, len(cand)), replace=False)] if len(cand) else []
    nf = rng.random(len(novas)); ncor = rng.random(len(novas))
    dmax = max(1, dist.max())
    P = 26.0                                  # período do pulso nas rachaduras, em pixels
    saida = []
    for i in range(N):
        t = i / N
        q = im.astype(float).copy()
        # névoa do vazio: faixas violeta que andam ao longo do rasgo
        onda = 0.5 + 0.5 * np.sin(2 * math.pi * (u / 62.0 + v / 34.0 - t))
        onda2 = 0.5 + 0.5 * np.sin(2 * math.pi * (u / 37.0 - v / 21.0 + 2 * t) + 1.3)
        nev = niveis(onda * 0.65 + onda2 * 0.35, 3) * np.clip((dentro - 1.5) / 4.0, 0, 1)
        q[escuro] += (np.array([30.0, 9.0, 46.0]) * nevoa)[None, :] * nev[escuro][:, None]
        # estrelas piscando
        b = 0.72 + 0.48 * np.sin(2 * math.pi * (ritmo_px * t + fase_px))
        q[estrela] = np.clip(q[estrela] * b[estrela][:, None], 0, 255)
        for (y, x), f, c in zip(novas, nf, ncor):
            s = max(0.0, math.sin(2 * math.pi * (t + f))) ** 5
            if s > 0.08:
                cor = np.array([196, 206, 255.0]) if c < 0.6 else np.array([255, 190, 250.0])
                q[y, x] = q[y, x] + (cor - q[y, x]) * min(1.0, s)
                if s > 0.8:        # brilho em cruz no auge
                    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                        yy, xx = y + dy, x + dx
                        if 0 <= yy < q.shape[0] and 0 <= xx < q.shape[1] and escuro[yy, xx]:
                            q[yy, xx] = q[yy, xx] + (cor - q[yy, xx]) * 0.35
        # borda acesa: zonas claras andando pelo contorno, mais uma respiração geral
        w = 0.5 + 0.5 * np.sin(2 * math.pi * (u / 54.0 - 2 * t))
        resp = 0.5 + 0.5 * math.sin(2 * math.pi * t)
        wb = niveis(np.clip(w ** 2 * 0.8 + 0.2 * resp, 0, 1), 4)
        cor_b = mistura(np.array([104.0, 62.0, 188.0])[None, None, :] * np.ones(q.shape), np.array([255.0, 216.0, 255.0])[None, None, :] * np.ones(q.shape), wb)
        q[borda] = mistura(q, cor_b, np.full(L.shape, 0.9 * forca))[borda]
        cor_b2 = np.array([70.0, 40.0, 140.0])[None, None, :] * np.ones(q.shape)
        q[borda2] = mistura(q, cor_b2, (0.22 + 0.30 * wb) * forca)[borda2]
        # rachaduras: tom violeta leve e pulsos de energia que saem do rasgo
        fora = np.clip(1.0 - dist / (dmax * 1.05), 0.15, 1.0)
        ph = ((dist - t * P) % P) / P
        pulso = np.clip(1.0 - ph * 4.5, 0, 1) + 0.45 * np.clip(1.0 - np.abs(ph - 0.5) * 9.0, 0, 1)
        wr = niveis(np.clip(pulso, 0, 1) * fora, 4)
        base_r = mistura(q, np.array([78.0, 52.0, 150.0])[None, None, :] * np.ones(q.shape), np.full(L.shape, tinge_racha * forca))
        acesa = mistura(base_r, np.array([222.0, 180.0, 255.0])[None, None, :] * np.ones(q.shape), wr * forca)
        q[racha] = acesa[racha]
        saida.append(np.clip(q, 0, 255))
    return saida

def halo(masc, sigma=4.5, cor=(150, 92, 255), ganho=1.55):
    g = ndi.gaussian_filter(masc.astype(float), sigma)
    g = np.clip(g * ganho, 0, 1) ** 1.2
    out = np.zeros(masc.shape + (4,), np.uint8)
    for k in range(3): out[..., k] = (cor[k] * g).astype(np.uint8)      # pré-multiplicado
    out[..., 3] = (255 * g).astype(np.uint8)
    return out

def folha(quadros, alfa, x0, y0, x1, y1, colunas, caminho):
    fw, fh = x1 - x0, y1 - y0
    linhas = (len(quadros) + colunas - 1) // colunas
    f = np.zeros((linhas * fh, colunas * fw, 4), np.uint8)
    for i, q in enumerate(quadros):
        cx, cy = (i % colunas) * fw, (i // colunas) * fh
        f[cy:cy + fh, cx:cx + fw, :3] = q[y0:y1, x0:x1].astype(np.uint8)
        f[cy:cy + fh, cx:cx + fw, 3] = np.where(alfa[y0:y1, x0:x1], 255, 0)
    f[f[..., 3] == 0] = 0
    Image.fromarray(f).save(caminho)
    return fw, fh

# ------------------------------------------------------------------ 1. a ruptura do céu (vem do fundo do Arauto)
def ruptura_do_ceu():
    im = np.array(Image.open(SRC + 'Content/NPCs/Chefes/ArautoDaCicatriz/ArautoDaCicatriz_Fundo.png').convert('RGB')).astype(int)
    H, W, _ = im.shape
    ceus = [(137, 177, 209), (154, 190, 214), (171, 203, 217), (194, 219, 221)]
    ceu = np.zeros((H, W), bool)
    for c in ceus: ceu |= (np.abs(im - np.array(c)).sum(-1) <= 6)
    escuro = lum(im) < 78; escuro[124:] = False
    escuro[78:110, 255:276] = False          # contorno de uma pedra solta, que não faz parte do rasgo
    fenda = maior_componente(escuro)
    furos = furos_pequenos(fenda, 40)
    # furos com cor de céu ficam vazados (mostram o céu de verdade); os outros são estrelas e poeira
    furos &= ~ceu
    A = analisar(im, fenda, furos)
    q = quadros_da_fenda(im, A)
    alfa = A['masc']
    ys, xs = np.nonzero(alfa)
    x0, x1, y0, y1 = xs.min() - 2, min(W, xs.max() + 3), 0, ys.max() + 3
    fw, fh = folha(q, alfa, x0, y0, x1, y1, 6, OUT + 'RupturaCeu.png')
    m = 14     # margem do halo
    hm = np.zeros((y1 - y0 + m, x1 - x0 + 2 * m), bool)
    hm[0:y1 - y0, m:m + x1 - x0] = alfa[y0:y1, x0:x1]
    hm_alto = np.vstack([hm[:6][::-1], hm])                 # espelha o topo para o brilho não apagar na borda da tela
    h = halo(hm_alto)[6:]
    Image.fromarray(h).save(OUT + 'RupturaCeuHalo.png')
    print(f'RupturaCeu: quadro {fw}x{fh}, origem no fundo do Arauto ({x0},{y0}), halo {h.shape[1]}x{h.shape[0]} margem {m}')
    return q, alfa, (x0, y0, x1, y1), im

# ------------------------------------------------------------------ 2. Cicatriz Celeste (camada de longe)
def cicatriz():
    im = np.array(Image.open(SRC + 'Content/Biomas/Fundos/CicatrizLonge.png').convert('RGB')).astype(int)
    escuro = lum(im) < 60; escuro[112:] = False
    fenda = maior_componente(escuro)
    furos = furos_pequenos(fenda, 30)
    A = analisar(im, fenda, furos)
    q = quadros_da_fenda(im, A, estrelas_novas=64, forca=0.8, tinge_racha=0.2, nevoa=0.5)
    alfa = A['masc']
    ys, xs = np.nonzero(alfa)
    x0, x1, y0, y1 = max(0, xs.min() - 1), min(im.shape[1], xs.max() + 2), 0, ys.max() + 2
    fw, fh = folha(q, alfa, x0, y0, x1, y1, 6, OUT + 'CicatrizLonge_Anim.png')
    print(f'CicatrizLonge_Anim: quadro {fw}x{fh}, origem ({x0},{y0})')
    return q, alfa, (x0, y0, x1, y1), im

# ------------------------------------------------------------------ 3. Estrela Devoradora: estrelas piscando e o redemoinho girando
def estrela():
    im = np.array(Image.open(SRC + 'Content/NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradora_Fundo.png').convert('RGB')).astype(int)
    H, W, _ = im.shape
    L = lum(im)
    cx, cy, R = 246.0, 96.0, 52.0
    Y, X = np.mgrid[0:H, 0:W]
    dx, dy = X - cx, Y - cy
    r = np.hypot(dx, dy); ang = np.arctan2(dy, dx)
    disco = r < R
    viz = ndi.uniform_filter(L, 5)
    est = (L > 135) & (L > viz + 40)                 # pontos claros isolados
    rr, n = ndi.label(est, structure=V8)
    fase = rng.random(n + 1); ritmo = rng.integers(1, 3, n + 1); pisca = rng.random(n + 1) < 0.7
    fase_px, ritmo_px, pisca_px = fase[rr], ritmo[rr], pisca[rr]
    muda = (est & pisca_px) | disco
    q = []
    for i in range(N):
        t = i / N
        f = im.astype(float).copy()
        # redemoinho: um brilho de dois braços que gira, mais forte no anel e apagando na beirada
        braco = 0.5 + 0.5 * np.sin(2 * ang + r / 4.2 - 2 * math.pi * t)
        anel = np.clip((r - 9) / 14.0, 0, 1) * np.clip((R - r) / 12.0, 0, 1)
        g = niveis(braco ** 2, 4) * anel
        claro = np.clip((L - 14) / 60.0, 0, 1)        # só as faixas do redemoinho acendem; o preto fica preto
        f[disco] = (f * (1 + 0.55 * (g * claro))[..., None] + np.array([26.0, 10.0, 44.0])[None, None, :] * (g * (0.35 + 0.65 * claro))[..., None])[disco]
        # centro respirando
        miolo = np.clip(1 - r / 11.0, 0, 1) * (0.5 + 0.5 * math.sin(2 * math.pi * t))
        f[disco] += (np.array([20.0, 8.0, 40.0])[None, None, :] * niveis(miolo, 3)[..., None])[disco]
        b = 0.62 + 0.55 * np.sin(2 * math.pi * (ritmo_px * t + fase_px))
        e = est & pisca_px
        f[e] = f[e] * b[e][:, None]
        q.append(np.clip(f, 0, 255))
    fw, fh = folha(q, muda, 0, 0, W, H, 6, OUT_CHEFES + 'EstrelaDevoradora/EstrelaDevoradora_FundoAnim.png')
    print(f'EstrelaDevoradora_FundoAnim: quadro {fw}x{fh}')
    return q, muda, im

# ------------------------------------------------------------------ 4. Chuva de Estilhaços: só os raios, para piscar por cima
def chuva():
    im = np.array(Image.open(SRC + 'Content/Biomas/Fundos/EventoChuvaEstilhacos.png').convert('RGB')).astype(int)
    L = lum(im)
    raio = (L > 168) & (im[..., 2] > 200)
    g = np.clip(ndi.gaussian_filter(raio.astype(float), 2.2) * 2.2, 0, 1)
    a = np.clip(np.maximum(raio * 1.0, g * 0.6), 0, 1)
    out = np.zeros(im.shape[:2] + (4,), np.uint8)
    cor = np.where(raio[..., None], im, np.array([120, 190, 255])[None, None, :])
    for k in range(3): out[..., k] = (cor[..., k] * a).astype(np.uint8)      # pré-multiplicado
    out[..., 3] = (255 * a).astype(np.uint8)
    Image.fromarray(out).save(OUT + 'EventoChuvaEstilhacos_Raios.png')
    print('EventoChuvaEstilhacos_Raios: pixels de raio', int(raio.sum()))
    return out, im

def previa_tira(q, alfa, im, caixa, nome, quais=(0, 8, 16)):
    x0, y0, x1, y1 = caixa
    tiras = []
    for i in quais:
        f = np.where(alfa[..., None], q[i], im)[y0:y1, x0:x1]
        tiras.append(f)
    P = np.hstack(tiras)
    Image.fromarray(np.clip(P, 0, 255).astype(np.uint8)).resize((P.shape[1] * 2, P.shape[0] * 2), Image.NEAREST).save(nome)

if __name__ == '__main__':
    qc, ac, cc, imc = cicatriz()
    previa_tira(qc, ac, imc, (40, 0, 344, 110), '/tmp/pf/rup/previa_cic.png', (0, 12))
    qe, ae, ime = estrela()
    previa_tira(qe, ae, ime, (150, 20, 344, 172), '/tmp/pf/rup/previa_est.png', (0, 6, 12))
    rc, imr = chuva()
    Image.fromarray(np.clip(np.hstack([imr, imr + rc[..., :3] * 0.9]), 0, 255).astype(np.uint8)).save('/tmp/pf/rup/previa_chuva.png')
    q, alfa, caixa, im = ruptura_do_ceu()
    x0, y0, x1, y1 = caixa
    # prévia: 4 quadros sobre céu claro, noite e pôr do sol
    hal = np.array(Image.open(OUT + 'RupturaCeuHalo.png')).astype(float)
    fw, fh = x1 - x0, y1 - y0
    fundos = [(120, 170, 230), (12, 14, 34), (230, 140, 80), (40, 30, 30)]
    P = np.zeros((len(fundos) * (fh + 20), 4 * (fw + 28), 3), float)
    for j, cor in enumerate(fundos):
        for k, i in enumerate((0, 6, 12, 18)):
            bloco = np.ones((fh + 20, fw + 28, 3)) * np.array(cor)
            hh = hal[:fh + 14, :, :]
            pul = 0.55 + 0.25 * math.sin(2 * math.pi * i / N)
            bloco[0:hh.shape[0], 0:hh.shape[1]] += hh[..., :3] * pul
            reg = bloco[0:fh, 14:14 + fw]
            a = alfa[y0:y1, x0:x1][..., None]
            bloco[0:fh, 14:14 + fw] = np.where(a, q[i][y0:y1, x0:x1], reg)
            P[j * (fh + 20):(j + 1) * (fh + 20), k * (fw + 28):(k + 1) * (fw + 28)] = bloco
    Image.fromarray(np.clip(P, 0, 255).astype(np.uint8)).resize((P.shape[1] * 2, P.shape[0] * 2), Image.NEAREST).save('/tmp/pf/rup/previa_ceu.png')
