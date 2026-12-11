# Punho do Colosso: o punho de pedra do chefe como item (só o punho, sem cabo) e como golpe da estocada.
# Desenhado em código com a pix.py; o punho aponta para a direita (o jogo gira para a mira).
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pix import Tela, cor, mistura

PEDRA = [cor('#3a352f'), cor('#5a5246'), cor('#7b715c'), cor('#9a8f72'), cor('#bcb08c')]
SOMBRA = [cor('#2c2824'), cor('#47413a'), cor('#62594a'), cor('#7b715c'), cor('#968b70')]
MUSGO = [cor('#2a4a20'), cor('#3f6e2a'), cor('#5c9436'), cor('#86b84a')]
RUNA = [cor('#2a6ad0'), cor('#58a8ff'), cor('#b8e6ff')]
FORA = cor('#16131a')

def bloco(t, pts, ramp, luz=(-0.5, -0.85), bisel=3.0):
    b = Tela(t.w, t.h)
    b.poli(pts, ramp, luz=luz, bisel=bisel)
    b.contorno(FORA)
    t.cola(b)

def punho():
    t = Tela(46, 38)
    # pulso cortado (toco de pedra), mais escuro por ficar atrás
    bloco(t, [(3, 12), (13, 10), (13, 28), (3, 26)], SOMBRA, bisel=2.5)
    # costas da mão: um bloco grande
    bloco(t, [(12, 7), (27, 5), (31, 9), (31, 28), (27, 32), (13, 31)], PEDRA, bisel=5.0)
    # quatro dedos dobrados, um bloco cada, o do meio mais à frente
    frente = [39, 41, 40, 38]
    for i in range(4):
        y = 5 + i * 6.6
        x = frente[i]
        bloco(t, [(29, y), (x - 1, y + 0.4), (x + 1, y + 3), (x - 0.5, y + 6.2), (29.4, y + 6)], PEDRA if i < 3 else SOMBRA[1:] + [PEDRA[3]], bisel=2.2)
    # polegar atravessado por cima dos dedos de baixo
    bloco(t, [(19, 22), (30, 20.5), (35, 23), (35, 28), (31, 31), (20, 30)], [PEDRA[1], PEDRA[2], PEDRA[3], PEDRA[4], mistura(PEDRA[4], (255, 255, 240), 0.3)], bisel=3.0)
    # trincas
    for (a, b) in (((15, 24), (17, 27)), ((17, 27), (16, 29)), ((24, 8), (26, 11)), ((33, 25), (34, 27))):
        t.linha(a[0], a[1], b[0], b[1], PEDRA[0])
    # runa azul nas costas da mão (as mesmas dos braços do chefe)
    for (x, y) in ((17, 11), (17, 12), (17, 13), (17, 14), (17, 15), (17, 16), (18, 11), (19, 12), (20, 13), (19, 14), (18, 15),
                   (22, 11), (22, 12), (22, 13), (22, 14), (22, 15), (22, 16), (23, 13), (24, 13), (24, 16), (23, 16)):
        t.px(x, y, RUNA[1] if (x + y) % 3 else RUNA[2])
    for (x, y) in ((16, 12), (16, 15), (21, 14), (25, 14), (18, 17), (23, 17)):
        t.px(x, y, RUNA[0])
    # faixa de runa no pulso
    for (x, y) in ((6, 15), (6, 16), (6, 17), (7, 18), (8, 17), (8, 16), (6, 21), (7, 21), (8, 21), (7, 22), (7, 23)):
        t.px(x, y, RUNA[1])
    # musgo por cima da mão e do pulso
    musgo = [(12, 7, 3), (13, 6, 2), (14, 6, 3), (15, 6, 2), (16, 6, 3), (17, 5, 2), (18, 5, 3), (19, 5, 2), (20, 5, 1),
             (13, 8, 1), (14, 7, 2), (15, 8, 1), (16, 7, 1), (18, 7, 1), (19, 6, 2), (14, 9, 0), (17, 8, 0),
             (4, 12, 2), (5, 12, 3), (6, 11, 2), (7, 11, 3), (8, 11, 2), (9, 10, 3), (10, 10, 2), (11, 10, 1), (6, 13, 1), (9, 12, 0),
             (30, 5, 2), (31, 5, 3), (32, 5, 2), (33, 6, 1), (31, 7, 0)]
    for (x, y, k) in musgo:
        t.px(x, y, MUSGO[k])
    return t

if __name__ == '__main__':
    raiz = sys.argv[1] if len(sys.argv) > 1 else '/mnt/project-files/ruptura/src/Ruptura/'
    t = punho()
    img = t.img()
    caixa = img.getbbox()
    img = img.crop(caixa)
    if len(sys.argv) > 2 and sys.argv[2] == 'previa':
        img.resize((img.size[0] * 10, img.size[1] * 10), 0).save('/tmp/prev/punho_novo.png')
        print(img.size)
    else:
        img.save(os.path.join(raiz, 'Content/Miticos/Efeitos/punho.png'))
        # ícone do item: o mesmo punho, virado para cima à direita (como as armas do inventário)
        from PIL import Image
        lado = max(img.size) + 8
        q = Image.new('RGBA', (lado, lado), (0, 0, 0, 0))
        q.paste(img, ((lado - img.size[0]) // 2, (lado - img.size[1]) // 2))
        ic = q.rotate(45, Image.NEAREST)
        ic = ic.crop(ic.getbbox())
        ic.save(os.path.join(raiz, 'Content/Miticos/Icones/M20A.png'))
        print(img.size, ic.size)
