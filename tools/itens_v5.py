# Ícones dos chefes finais, desenhados em código: as cinco invocações, as cinco bolsas (a bolsa do Eclipse com as cores
# trocadas e um emblema novo) e os dois ícones de debuff. Também amacia a borda da folha da fase 4 da Tecelã, onde o
# manto encosta no limite do quadro.
# Uso: python3 tools/itens_v5.py <pasta src/Ruptura> [pasta de prévia]
import math, os, sys, colorsys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pix import Tela, cor, mistura

SRC = sys.argv[1]
PREVIA = sys.argv[2] if len(sys.argv) > 2 else None
ITENS = os.path.join(SRC, 'Content/NPCs/Chefes/Itens')
BUFFS = os.path.join(SRC, 'Content/NPCs/Chefes/Buffs')

OURO = [cor('#6a4410'), cor('#b88424'), cor('#f4c850'), cor('#ffe9a0'), cor('#fffbe6')]
PORC = [cor('#5c607c'), cor('#9ca0bc'), cor('#cfd3e8'), cor('#eef0ff'), cor('#ffffff')]
ROXO = [cor('#1c0c38'), cor('#40207c'), cor('#7444c4'), cor('#b088f4'), cor('#e6d4ff')]
NOITE = [cor('#06041a'), cor('#141040'), cor('#2a2478'), cor('#5448b8'), cor('#9488ec')]
MADEIRA = [cor('#22100a'), cor('#422214'), cor('#683a22'), cor('#905634'), cor('#b87c52')]
PRATA = [cor('#3c4258'), cor('#747c98'), cor('#aab2cc'), cor('#dce2f4'), cor('#ffffff')]
feitos = []

def salvar(t, nome, pasta=ITENS):
    os.makedirs(pasta, exist_ok=True)
    t.img().save(os.path.join(pasta, nome + '.png'))
    feitos.append((nome, t.img()))

def estrela_pts(cx, cy, r1, r2, n=5, giro=-90):
    pts = []
    for k in range(n * 2):
        a = math.radians(giro + k * 180 / n)
        r = r1 if k % 2 == 0 else r2
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts

# ---------------------------------------------------------------- invocações
def estrela_mordida():
    # a isca da Estrela Devoradora: uma estrela caída com uma mordida no canto, ainda quente por dentro
    t = Tela(36, 36)
    t.halo(18, 19, 17, cor('#7c5cff'), 0.45)
    t.poli(estrela_pts(18, 19, 14, 6.2), OURO, luz=(-0.6, -0.8), bisel=3)
    # a mordida: três dentadas redondas no alto à direita
    for (mx, my, mr) in ((27, 9, 5.2), (22, 6, 3.4), (30, 14, 3.2)):
        for y in range(36):
            for x in range(36):
                if math.hypot(x - mx, y - my) <= mr: t.apaga(x, y)
    t.contorno(cor('#2a1408'))
    # a borda mordida brilha roxo, como o vazio de dentro dela
    for y in range(36):
        for x in range(36):
            for (mx, my, mr) in ((27, 9, 5.2), (22, 6, 3.4), (30, 14, 3.2)):
                d = math.hypot(x - mx, y - my)
                if mr < d <= mr + 1.3 and t.pega(x, y)[3] > 200 and t.pega(x, y)[:3] != (42, 20, 8): t.px(x, y, ROXO[3])
    t.brilho(13, 15, tam=1)
    t.px(26, 9, NOITE[4]); t.px(29, 6, ROXO[4]); t.px(31, 11, NOITE[3])
    salvar(t, 'EstrelaMordida')

def fuso(t, x0, y0, x1, y1, ramp_fio):
    # um fuso: haste de madeira com o novelo enrolado no meio
    t.linha(x0, y0, x1, y1, MADEIRA[2], 2)
    t.linha(x0, y0 - 0.5, x1, y1 - 0.5, MADEIRA[3], 1)
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    dx, dy = x1 - x0, y1 - y0
    l = math.hypot(dx, dy); dx, dy = dx / l, dy / l
    for k in range(-5, 6):
        w = 4.6 * math.sqrt(max(0.0, 1 - (k / 5.6) ** 2))
        cx, cy = mx + dx * k * 1.25, my + dy * k * 1.25
        for s in range(-int(w), int(w) + 1):
            tom = 2 + (1 if s < -w * 0.3 else 0) - (1 if s > w * 0.35 else 0) + (1 if k % 2 == 0 and abs(s) < w * 0.6 else 0)
            t.px(cx - dy * s, cy + dx * s, ramp_fio[max(0, min(4, tom))])
    t.px(x1, y1, PRATA[4]); t.px(x0, y0, MADEIRA[4])

def fuso_gemeo():
    # os dois fusos cruzados dos Fiandeiros: um de fio de ouro (ela), um de fio roxo (ele), amarrados pelo mesmo nó
    t = Tela(36, 36)
    fuso(t, 6, 30, 30, 6, ROXO)
    fuso(t, 6, 6, 30, 30, OURO)
    t.disco(18, 18, 2.6, PORC)
    t.contorno(cor('#1a0c14'))
    t.linha(30, 6, 33, 10, OURO[3]); t.px(33, 11, OURO[4])
    t.linha(6, 30, 3, 26, ROXO[3]); t.px(3, 25, ROXO[4])
    salvar(t, 'FusoGemeo')

def intimacao():
    # a intimação do Juiz Sem Fio: um martelo de tribunal de porcelana, rachado, com o cabo enrolado em fio roxo
    t = Tela(36, 36)
    # cabo na diagonal
    t.linha(8, 30, 21, 17, MADEIRA[2], 3)
    t.linha(8, 29, 21, 16, MADEIRA[3], 1)
    for k in range(3):
        t.linha(10 + k * 3, 29 - k * 3, 12 + k * 3, 27 - k * 3 + 2, ROXO[3], 1)
    # cabeça do martelo: um cilindro deitado na outra diagonal
    for s in range(-9, 10):
        cx, cy = 23 + s * 0.72, 13 + s * 0.72
        w = 4.4 if abs(s) < 7 else 5.4
        for q in range(-int(w), int(w) + 1):
            tom = 2 + (1 if q < -1 else 0) + (1 if q < -3 else 0) - (1 if q > 2 else 0) - (1 if q > 3 else 0)
            if abs(s) >= 7: tom = max(0, tom - 1) if s > 0 else min(4, tom + 1)
            t.px(cx + q * 0.72, cy - q * 0.72, PORC[max(0, min(4, tom))])
    # anéis de ouro e a rachadura
    for q in range(-5, 6):
        t.px(23 - 6 * 0.72 + q * 0.72, 13 - 6 * 0.72 - q * 0.72, OURO[2])
        t.px(23 + 6 * 0.72 + q * 0.72, 13 + 6 * 0.72 - q * 0.72, OURO[1])
    for (x, y) in ((22, 9), (23, 10), (23, 11), (24, 12), (23, 13), (24, 14), (25, 15)): t.px(x, y, cor('#3a3550'))
    t.contorno(cor('#141224'))
    t.brilho(18, 7, tam=1)
    salvar(t, 'IntimacaoDePorcelana')

def rosto():
    # o rosto que Ilvane tirou: uma máscara de porcelana de olhos fechados, com um fio de ouro saindo de um canto
    t = Tela(36, 36)
    t.disco(18, 18, 11, PORC, luz=(-0.5, -0.8), ry=14.5)
    # queixo mais fino
    for y in range(26, 34):
        for x in range(36):
            if t.pega(x, y)[3] and abs(x - 18) > (33 - y) * 1.25 + 1.5: t.apaga(x, y)
    # olhos fechados, nariz e boca: riscos finos
    for x in range(11, 16): t.px(x, 16 + (1 if x in (11, 15) else 0), cor('#4a4a68'))
    for x in range(21, 26): t.px(x, 16 + (1 if x in (21, 25) else 0), cor('#4a4a68'))
    t.px(18, 19, PORC[1]); t.px(18, 20, PORC[1]); t.px(17, 21, PORC[1])
    for x in range(15, 22): t.px(x, 25, cor('#7a6a88') if 16 <= x <= 20 else PORC[1])
    # a rachadura dourada (kintsugi) descendo da testa
    for (x, y) in ((20, 5), (21, 6), (21, 7), (22, 8), (22, 9), (23, 10), (24, 11), (24, 12), (25, 13)): t.px(x, y, OURO[2])
    t.px(22, 7, OURO[3]); t.px(23, 9, OURO[3])
    t.contorno(cor('#16142a'))
    # o fio solto
    pts = [(27, 22), (30, 24), (31, 27), (29, 30), (31, 33)]
    t.poli_linha(pts, OURO[2]); t.px(31, 33, OURO[4])
    salvar(t, 'RostoDeIlvane')

def carretel():
    # a ponta do Primeiro Fio: um carretel de osso com o fio de ouro que brilha sozinho, a ponta solta subindo
    t = Tela(36, 36)
    t.halo(18, 19, 16, cor('#ffd870'), 0.5)
    # novelo
    for y in range(11, 28):
        w = 9.5 - abs(y - 19) * 0.22
        for x in range(int(18 - w), int(18 + w) + 1):
            tom = 2 + (1 if x < 14 else 0) + (1 if x < 11 else 0) - (1 if x > 22 else 0) - (1 if x > 25 else 0)
            if (y + x // 3) % 2 == 0: tom += 1
            t.px(x, y, OURO[max(0, min(4, tom))])
    # tampas do carretel
    for (y0, ramp) in ((7, PORC), (27, PORC)):
        for y in range(y0, y0 + 4):
            for x in range(6, 31):
                tom = 2 + (1 if x < 14 else 0) - (1 if x > 24 else 0) + (1 if y == y0 else 0) - (1 if y == y0 + 3 else 0)
                t.px(x, y, ramp[max(0, min(4, tom))])
    t.contorno(cor('#2a1808'))
    # a ponta solta, mais clara que tudo
    pts = [(27, 14), (31, 11), (32, 7), (29, 4), (26, 3)]
    t.poli_linha(pts, OURO[3]); t.px(26, 3, OURO[4]); t.brilho(25, 2, tam=1)
    salvar(t, 'PontaDoPrimeiroFio')

# ---------------------------------------------------------------- bolsas: a do Eclipse com outro pano, outra fita e outro emblema
def bolsa(nome, pano, fita, emblema):
    base = Image.open(os.path.join(ITENS, 'BolsaEclipse.png')).convert('RGBA')
    a = np.array(base)
    out = a.copy()
    for y in range(a.shape[0]):
        for x in range(a.shape[1]):
            r, g, b, al = [int(v) for v in a[y, x]]
            if al < 20: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v < 0.12: continue                              # contorno
            if s > 0.45 and (h < 0.05 or h > 0.92): ramp = fita    # a fita vermelha
            elif s > 0.4 and 0.08 < h < 0.2: ramp = None           # o emblema dourado: sai, entra o novo
            else: ramp = pano
            if ramp is None: ramp = pano
            i = max(0, min(4, int(round(v * 5.2 - 0.3))))
            out[y, x] = ramp[i][:3] + (al,)
    t = Tela(32, 32); t.a = out
    emblema(t)
    salvar(t, nome)

def emb_estrela(t):
    for (x, y) in estrela_pts(16, 21, 4.4, 1.9): pass
    e = Tela(32, 32); e.poli(estrela_pts(16, 21, 4.6, 2.0), [OURO[2], OURO[3], OURO[4]])
    for y in range(32):
        for x in range(32):
            if math.hypot(x - 19.5, y - 18) <= 2.2: e.apaga(x, y)
    t.cola(e)

def emb_fusos(t):
    t.linha(12, 24, 20, 18, ROXO[3]); t.linha(12, 18, 20, 24, OURO[3]); t.px(16, 21, PORC[4])

def emb_balanca(t):
    t.linha(16, 17, 16, 25, OURO[3]); t.linha(12, 19, 20, 19, OURO[3])
    t.px(12, 20, OURO[2]); t.px(12, 21, OURO[4]); t.px(20, 20, OURO[2]); t.px(20, 22, OURO[4]); t.px(15, 25, OURO[2]); t.px(17, 25, OURO[2])

def emb_rosto(t):
    t.disco(16, 21, 3.2, PORC, ry=4.2)
    t.px(14, 20, cor('#4a4a68')); t.px(15, 20, cor('#4a4a68')); t.px(17, 20, cor('#4a4a68')); t.px(18, 20, cor('#4a4a68'))

def emb_no(t):
    t.anel(16, 21, 3.6, cor('#fffbe6')); t.anel(14.5, 21, 2, OURO[1]); t.anel(17.5, 21, 2, OURO[1]); t.px(16, 21, cor('#ffffff'))

# ---------------------------------------------------------------- ícones de debuff (32x32, moldura escura como os outros)
def moldura(fundo, borda):
    t = Tela(32, 32)
    t.ret(1, 1, 30, 30, borda)
    t.ret(2, 2, 29, 29, fundo)
    for (x, y) in ((1, 1), (30, 1), (1, 30), (30, 30)): t.apaga(x, y)
    return t

def desfiado():
    # um ponto de costura se abrindo: o fio de ouro escapa e a costura some
    t = moldura(cor('#181430'), cor('#6a4410'))
    for k in range(4):
        y = 7 + k * 6
        t.linha(8, y, 13, y + 3, PRATA[2] if k < 2 else PRATA[0]); t.linha(13, y, 8, y + 3, PRATA[2] if k < 2 else PRATA[0])
    pts = [(13, 9), (18, 8), (22, 11), (20, 16), (24, 19), (22, 24), (26, 27)]
    t.poli_linha(pts, OURO[2]); t.poli_linha([(p[0], p[1] - 1) for p in pts[:3]], OURO[3])
    t.brilho(26, 27, OURO[4], 1)
    salvar(t, 'Desfiado', BUFFS)

def sentenciado():
    # o martelo do Juiz caindo sobre um réu pequeno
    t = moldura(cor('#1c1030'), cor('#40207c'))
    t.linha(9, 22, 18, 13, MADEIRA[3], 2)
    for s in range(-6, 7):
        for q in range(-3, 4):
            tom = 2 + (1 if q < -1 else 0) - (1 if q > 1 else 0)
            t.px(20 + s * 0.72 + q * 0.72, 11 + s * 0.72 - q * 0.72, PORC[max(0, min(4, tom))] if abs(s) < 5 else OURO[2])
    t.linha(6, 26, 25, 26, ROXO[3]); t.linha(8, 28, 23, 28, ROXO[2])
    t.px(26, 22, OURO[4]); t.px(27, 19, OURO[3]); t.px(24, 24, OURO[3])
    salvar(t, 'Sentenciado', BUFFS)

# ---------------------------------------------------------------- borda das folhas de quadro cheio
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

def amaciar(caminho, l, a, margem=14):
    """some com o desenho perto do limite do quadro num pontilhado, para o corte reto não aparecer. Rodar de novo não muda nada."""
    if not os.path.exists(caminho): return
    im = Image.open(caminho).convert('RGBA')
    arr = np.array(im)
    h, w = arr.shape[:2]
    for y in range(h):
        fy = y % a
        dy = min(fy, a - 1 - fy)
        for x in range(w):
            if arr[y, x, 3] == 0: continue
            fx = x % l
            d = min(dy, fx, l - 1 - fx)
            if d >= margem: continue
            if (BAYER[y % 4][x % 4] + 0.5) / 16.0 > (d + 0.5) / margem: arr[y, x] = (0, 0, 0, 0)
    Image.fromarray(arr, 'RGBA').save(caminho)
    print('borda amaciada:', os.path.basename(caminho))

if __name__ == '__main__':
    estrela_mordida(); fuso_gemeo(); intimacao(); rosto(); carretel()
    bolsa('BolsaEstrela', NOITE, [cor('#0c4c64'), cor('#1888a8'), cor('#48c8e0'), cor('#a0f0ff'), cor('#ffffff')], emb_estrela)
    bolsa('BolsaFiandeiros', [cor('#3c2c50'), cor('#6c5888'), cor('#a894c0'), cor('#d8c8ec'), cor('#f8f0ff')], OURO, emb_fusos)
    bolsa('BolsaJuiz', PORC, ROXO, emb_balanca)
    bolsa('BolsaTecela', [cor('#12101e'), cor('#262238'), cor('#3e3a58'), cor('#5c5880'), cor('#8884ac')], OURO, emb_rosto)
    bolsa('BolsaPrimeiroFio', OURO, PORC, emb_no)
    desfiado(); sentenciado()
    chefes = os.path.join(SRC, 'Content/NPCs/Chefes')
    amaciar(os.path.join(chefes, 'TeceloaSemRosto/TeceloaSemRosto2.png'), 192, 192)
    if PREVIA:
        os.makedirs(PREVIA, exist_ok=True)
        W = sum(i.width + 6 for _, i in feitos)
        o = Image.new('RGBA', (W, 40), (46, 48, 66, 255)); x = 3
        for _, i in feitos:
            o.alpha_composite(i, (x, 2)); x += i.width + 6
        o.resize((W * 5, 200), Image.NEAREST).save(os.path.join(PREVIA, 'itens_v5.png'))
        print('prévia em', os.path.join(PREVIA, 'itens_v5.png'))
