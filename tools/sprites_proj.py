# Sprites extras dos projéteis dos chefes (P352 em diante), desenhados em código com tools/pix.py.
# Uso: python3 sprites_proj.py <pasta de saída> [previa.png]
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pix import *

S = {}      # número -> função que desenha
EM_PE = []  # sprites que ficam em pé (não giram com a direção)
GIRO = {}   # sprites desenhados na diagonal: giro de correção em graus
LADO = []   # sprites de lado: não giram, só espelham conforme o sentido (ondas rente ao chão)

def sprite(n, pe=False, giro=0, lado=False):
    def reg(f):
        S[n] = f
        if pe: EM_PE.append(n)
        if lado: LADO.append(n)
        if giro: GIRO[n] = giro
        return f
    return reg

@sprite(352, pe=True)
def ancora():
    # âncora fantasma em pé (cai reta): argola, haste, travessa e os dois braços com unhas
    t = Tela(32, 32); f = R['osso']
    t.anel(16, 4.5, 3, f[3], 1); t.anel(16, 4.5, 2, f[2], 1)
    t.ret(15, 7, 16, 25, f[3]); t.ret(15, 7, 15, 25, f[4]); t.ret(17, 8, 17, 25, f[2])
    t.ret(10, 10, 21, 11, f[3]); t.ret(10, 10, 21, 10, f[4]); t.px(9, 10, f[2]); t.px(22, 10, f[2]); t.px(9, 11, f[2]); t.px(22, 11, f[2])
    for lado in (-1, 1):
        pts = [(16 + lado * k * 0.0, 0) for k in range(1)]
        for i in range(0, 60):
            ang = math.radians(90 + lado * i * 1.9)
            x, y = 16 + math.cos(ang) * 9.2, 17.5 + math.sin(ang) * 9.2
            t.px(x, y, f[3]); t.px(x, y - 1, f[4] if i < 40 else f[3]); t.px(x - lado * 0.0, y + 1, f[2])
        # unha
        tx = 16 + lado * 9
        t.poli([(tx - lado * 2, 16), (tx + lado * 3, 13), (tx + lado * 1, 19)], [f[2], f[3], f[4]])
    t.poli([(14, 25), (18, 25), (16, 29)], [f[2], f[3], f[4]])
    t.contorno(cor('#16302c'))
    t.brilho(13, 9, (255, 255, 255, 255), 1)
    return t

@sprite(353)
def bala_canhao():
    # bala de ferro com rastro de fogo-fátuo, apontando para a direita
    t = Tela(32, 32)
    ch = R['fantasma']
    for k, (x, r, c) in enumerate([(6, 2, ch[1]), (9, 3, ch[2]), (12, 4, ch[2]), (15, 5, ch[3]), (18, 6, ch[3])]):
        t.disco(x, 16 + (1 if k % 2 else -1) * (1 if k < 3 else 0), r, [c, c, mistura(c, ch[4], 0.4)])
    t.px(3, 15, ch[1]); t.px(4, 18, ch[2]); t.px(2, 17, ch[1]); t.px(7, 12, ch[2]); t.px(8, 20, ch[2]); t.px(11, 10, ch[3]); t.px(12, 22, ch[3])
    t.disco(21, 16, 7, R['ferro'])
    t.px(18, 13, R['ferro'][4]); t.px(19, 12, R['ferro'][4]); t.px(18, 12, cor('#ffffff'))
    t.anel(21, 16, 7, ch[4], 1, de=-70, ate=70)
    t.contorno(cor('#0a1a1c'))
    return t

@sprite(354)
def bala_encadeada():
    # duas balas presas por uma corrente (gira no ar)
    t = Tela(32, 32)
    for i in range(7):
        x, y = 10 + i * 2, 22 - i * 2
        t.px(x, y, R['ferro'][3]); t.px(x + 1, y, R['ferro'][2]); t.px(x, y - 1, R['ferro'][4] if i % 2 else R['ferro'][3])
    t.disco(8, 24, 5, R['ferro']); t.disco(24, 8, 5, R['ferro'])
    t.px(6, 22, cor('#ffffff')); t.px(22, 6, cor('#ffffff'))
    t.contorno(cor('#0a1a1c'))
    t.px(3, 28, R['fantasma'][3]); t.px(28, 3, R['fantasma'][3])
    return t


# ---------------------------------------------------------------- Sineiro Afogado: som e água
@sprite(355)
def crescente_de_som():
    # onda de som: três arcos abrindo para a direita, o da frente mais grosso e claro
    t = Tela(32, 32); a = R['agua']
    for k, (r, esp, c) in enumerate([(6, 1, a[2]), (10, 1, a[3]), (14, 2, a[4])]):
        t.anel(6, 16, r, c, esp, ry=r * 1.05, de=-62 + k * 4, ate=62 - k * 4)
    t.anel(6, 16, 15, cor('#ffffff'), 1, ry=15.5, de=-34, ate=34)
    t.contorno(cor('#0c2c50'))
    return t

@sprite(356, lado=True)
def crista_de_choque():
    # onda de choque correndo pelo chão: crista d'água quebrando para a direita, com espuma
    t = Tela(32, 32); a = R['agua']
    t.poli([(2, 30), (8, 22), (15, 13), (22, 8), (28, 9), (30, 14), (27, 15), (24, 13), (21, 16), (20, 22), (23, 30)], a[1:5], luz=(0.3, -1))
    t.poli([(4, 30), (10, 24), (15, 18), (17, 22), (16, 30)], [a[1], a[2]], luz=(0.2, -1))
    for (x, y) in [(22, 8), (25, 7), (28, 8), (30, 11), (29, 14), (26, 12), (20, 10), (17, 13)]: t.px(x, y, cor('#ffffff'))
    for (x, y) in [(31, 18), (28, 20), (30, 23), (26, 4), (30, 5), (13, 10), (9, 17)]: t.px(x, y, a[4])
    t.contorno(cor('#0c2c50'))
    return t

@sprite(357)
def gota():
    # gota d'água voando para a direita
    t = Tela(32, 32); a = R['agua']
    t.poli([(6, 16), (14, 12), (20, 11), (20, 21), (14, 20)], [a[1], a[2], a[3]], luz=(0.3, -1))
    t.disco(20, 16, 6, a)
    t.px(18, 13, cor('#ffffff')); t.px(19, 13, cor('#ffffff')); t.px(18, 14, cor('#ffffff'))
    t.px(3, 16, a[3]); t.px(1, 15, a[2])
    t.contorno(cor('#0c2c50'))
    return t

@sprite(358, pe=True)
def bolha():
    # bolha grande: casca fina, reflexo em cima e um brilho pequeno embaixo
    t = Tela(32, 32); a = R['agua']
    t.halo(16, 16, 11, a[2], 0.35)
    t.anel(16, 16, 11, a[3], 1); t.anel(16, 16, 10, a[2], 1, de=20, ate=160)
    t.anel(16, 16, 8, cor('#ffffff'), 1, de=200, ate=262); t.anel(16, 16, 7, cor('#ffffff'), 1, de=205, ate=250)
    t.px(21, 22, a[4]); t.px(22, 21, a[4]); t.px(11, 10, cor('#ffffff'))
    t.contorno(cor('#0c2c50'))
    return t

if __name__ == '__main__':
    saida = sys.argv[1]
    os.makedirs(saida, exist_ok=True)
    feitos = []
    for n in sorted(S):
        t = S[n]()
        t.salvar(os.path.join(saida, 'P%d.png' % n))
        feitos.append(('P%d' % n, t))
    if len(sys.argv) > 2: previa(feitos, sys.argv[2], escala=6, colunas=10)
    if len(sys.argv) > 3:
        pe = ' || '.join('s == %d' % n for n in sorted(EM_PE)) or 'false'
        lado = ' || '.join('s == %d' % n for n in sorted(LADO)) or 'false'
        giro = ' : '.join('s == %d ? %sf' % (n, repr(round(math.radians(g), 4))) for n, g in sorted(GIRO.items()))
        giro = (giro + ' : 0f') if giro else '0f'
        open(sys.argv[3], 'w', encoding='utf-8').write(
            '// Gerado por tools/sprites_proj.py: não editar à mão.\n'
            'namespace Ruptura.Content.NPCs.Chefes;\n\n'
            'public static class SpritesExtras\n{\n'
            '    public const int Ultimo = %d;\n'
            '    public static bool EmPe(int s) => %s;\n'
            '    public static bool Lado(int s) => %s;\n'
            '    public static float Giro(int s) => %s;\n}\n' % (max(S), pe, lado, giro))
    print(len(feitos), 'sprites; ultimo', max(S))
