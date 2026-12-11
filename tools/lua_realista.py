# Senhor da Lua Restaurado no jeito do jogo base: pega o desenho parado da folha antiga (pixels de 8), refaz em alta
# resolução (pixels de 2, como o Senhor da Lua original) e separa em peças para o jogo animar: asas, braços e corpo.
#
#   python3 lua_realista.py <folha original> <pasta de saída> [painel.png]
#
# Escreve as peças PNG e o FolhaLua.g.cs com as medidas.
import sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from realista import refazer, BRILHO, disco

L, A, F = 256, 255, 4
ESCALA_ANTIGA = 8           # a folha antiga era desenhada a 8x; as peças novas, a 8 / F = 2x


def poli(pts):
    m = Image.new('L', (L, A), 0)
    ImageDraw.Draw(m).polygon([(float(x), float(y)) for x, y in pts], fill=1)
    return np.array(m, bool)


# recortes medidos no quadro 0 (coordenadas da folha antiga)
# braço = bola do ombro (disco) + o resto do braço até a mão
BRACO_E = [(85, 89), (100.5, 89), (100.5, 118), (84, 132), (64, 150), (48, 157), (22, 152), (22, 127), (34, 118), (50, 120.5),
           (64, 116.5), (72, 110.5), (79, 107.5), (79, 91)]
BRACO_D = [(155.5, 89), (171.5, 89), (177.5, 91), (177.5, 104), (186, 112.5), (194, 119.5), (208, 118), (224, 116), (235, 127),
           (235, 152), (208, 157), (192, 150), (172, 132), (155.5, 118)]
OMBRO_E, OMBRO_D, RAIO_OMBRO = (96.3, 79.5), (160.7, 79.5), 11.3
ASA_E = [(0, 0), (96.5, 0), (96.5, 67.5), (86.5, 68.5), (86.5, 90.5), (80, 91.5), (79, 105), (72, 110), (60, 115), (40, 117), (0, 127)]
ASA_D = [(256, 0), (160.5, 0), (160.5, 67.5), (170.5, 68.5), (170.5, 90.5), (177, 91.5), (178, 104.5), (185, 110.5), (197, 115),
         (217, 117), (256, 127)]
CABECA = [(96, 8), (162, 8), (162, 70), (96, 70)]        # aqui os espinhos são pele, não garra
# eixos de giro (folha antiga)
EIXO = {'AsaE': (94, 66), 'AsaD': (163, 66), 'BracoE': (96, 79), 'BracoD': (161, 79)}
PESCOCO, QUADRIL, PEITO = 64, 150, 92


def maior(m):
    rot, n = ndi.label(m, structure=np.ones((3, 3)))
    if n <= 1:
        return m, []
    tam = ndi.sum(m, rot, range(1, n + 1))
    k = int(np.argmax(tam)) + 1
    caixas = ndi.find_objects(rot)
    sobras = [(int(t), caixas[i - 1]) for i, t in enumerate(tam, 1) if i != k]
    return rot == k, sobras


def camada(a, m):
    b = a.copy()
    b[~m] = 0
    return b


def main():
    src, pasta = sys.argv[1], sys.argv[2]
    painel = sys.argv[3] if len(sys.argv) > 3 else None
    a = np.array(Image.open(src).convert('RGBA').crop((0, 0, L, A)))
    op = a[..., 3] > 127
    fig, sobras = maior(op)                       # as bolinhas soltas em volta saem: o jogo desenha as dele
    yy, xx = np.mgrid[0:A, 0:L]
    verde = a[..., 1].astype(int) - a[..., 0].astype(int) > 26          # membrana da asa: nunca é ombro
    bola_e = fig & ((xx - OMBRO_E[0]) ** 2 + (yy - OMBRO_E[1]) ** 2 <= RAIO_OMBRO ** 2) & ~verde
    bola_d = fig & ((xx - OMBRO_D[0]) ** 2 + (yy - OMBRO_D[1]) ** 2 <= RAIO_OMBRO ** 2) & ~verde
    be, bd = (fig & poli(BRACO_E)) | bola_e, (fig & poli(BRACO_D)) | bola_d
    ae, ad = fig & poli(ASA_E) & ~be, fig & poli(ASA_D) & ~bd
    # cantinhos de membrana entre o recorte da asa e a bola do ombro também são asa
    ae |= fig & verde & (xx < 99) & (yy < 92) & ~be
    ad |= fig & verde & (xx > 158) & (yy < 92) & ~bd
    corpo = fig & ~(be | bd | ae | ad)
    corpo, soltos = maior(corpo)
    for t, sl in soltos:
        print('pedaço solto do corpo:', t, sl)
    ae, s1 = maior(ae); ad, s2 = maior(ad); be, s3 = maior(be); bd, s4 = maior(bd)
    for nome, ss in (('asaE', s1), ('asaD', s2), ('bracoE', s3), ('bracoD', s4)):
        for t, sl in ss:
            print('pedaço solto', nome, t, sl)
    # o corpo guarda uma cópia da bola do ombro: o braço gira por cima dela sem abrir buraco
    corpo_m = corpo | (be & bola_e) | (bd & bola_d)
    escuro = a[..., :3].max(-1) < 62
    lum = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]

    def com_sobra(m, vizinhos, r=3.5):
        """Estende a peça por baixo das vizinhas, copiando a cor mais próxima (sem o contorno), para o giro não abrir fresta."""
        ext = ndi.binary_dilation(m, structure=disco(r)) & vizinhos & ~m
        base = m & ~escuro & (lum > 96)
        _, (iy, ix) = ndi.distance_transform_edt(~base, return_indices=True)
        b = camada(a, m)
        b[ext] = a[iy, ix][ext]
        return b

    sem_osso = poli(CABECA)
    pecas = {
        'Corpo': camada(a, corpo_m),
        'AsaE': com_sobra(ae, corpo_m | be),
        'AsaD': com_sobra(ad, corpo_m | bd),
        'BracoE': camada(a, be),
        'BracoD': camada(a, bd),
    }
    medidas = {}
    feitas = {}
    for nome, arr in pecas.items():
        img, mat, tons = refazer(Image.fromarray(arr, 'RGBA'), F, completo=True, sem_osso=sem_osso)
        g = np.array(img)
        ys, xs = np.nonzero(g[..., 3])
        x0, y0 = (xs.min() // 8) * 8, (ys.min() // 8) * 8
        x1, y1 = -(-(xs.max() + 1) // 8) * 8, -(-(ys.max() + 1) // 8) * 8
        x1, y1 = min(x1, L * F), min(y1, -(-(A * F) // 8) * 8)
        rec = Image.new('RGBA', (x1 - x0, y1 - y0), (0, 0, 0, 0))
        rec.paste(img.crop((x0, y0, min(x1, L * F), min(y1, A * F))), (0, 0))
        nome_arq = 'SenhorDaLuaRestaurado' if nome == 'Corpo' else 'Lua' + nome
        rec.save(f'{pasta}/{nome_arq}.png')
        medidas[nome] = (x0, y0, x1 - x0, y1 - y0)
        feitas[nome] = (img, mat, tons)
        if nome == 'Corpo':
            # luz própria: olhos, fios da boca e núcleo do peito (as veias escuras ficam de fora)
            luz = (mat == BRILHO) & (tons >= 0.5)
            luz = ndi.binary_opening(luz, structure=disco(1.0))
            gl = np.zeros_like(g)
            gl[luz] = g[luz]
            Image.fromarray(gl, 'RGBA').crop((x0, y0, x1, y1)).save(f'{pasta}/LuaCorpoBrilho.png')
        print(nome, medidas[nome])

    cx, cy = L * F / 2, A * F / 2
    esc = ESCALA_ANTIGA / F

    def rel(x, y):          # da folha antiga para pixels do jogo em relação ao centro do desenho
        return f'new({(x - L / 2) * ESCALA_ANTIGA:.1f}f, {(y - A / 2) * ESCALA_ANTIGA:.1f}f)'

    lin = ['// Gerado por tools/lua_realista.py: não editar à mão.', 'using Microsoft.Xna.Framework;', '',
           'namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;', '', 'public static class FolhaLua', '{',
           f'    public const int L = {medidas["Corpo"][2]}, A = {medidas["Corpo"][3]}, Colunas = 1;',
           f'    public const float EscalaDesenho = {esc:.1f}f;',
           '    public static readonly Anim Idle = new(0, 1);', '    public static readonly Anim Rugido = new(0, 1);',
           '    public static readonly Anim Pilares = new(0, 1);', '    public static readonly Anim Morte = new(0, 1);',
           '    // desvio do desenho em relação ao centro da caixa (tronco), já na escala do jogo',
           '    public static Vector2 Desvio => new(0.0f, 132.0f);',
           '    // peças: canto de cima à esquerda de cada textura em relação ao centro do desenho, em pixels da textura']
    for nome, (x0, y0, w, h) in medidas.items():
        lin.append(f'    public static readonly Vector2 Canto{nome} = new({x0 - cx:.1f}f, {y0 - cy:.1f}f);')
    lin.append('    // eixos de giro das asas e dos braços, em pixels da textura a partir do centro do desenho')
    for nome, (x, y) in EIXO.items():
        lin.append(f'    public static readonly Vector2 Eixo{nome} = new({x * F - cx:.1f}f, {y * F - cy:.1f}f);')
    lin += [f'    // linhas do corpo (pixels da textura do corpo, de cima para baixo): pescoço, peito e quadril',
            f'    public const int LinhaPescoco = {PESCOCO * F - medidas["Corpo"][1]}, LinhaPeito = {PEITO * F - medidas["Corpo"][1]}, '
            f'LinhaQuadril = {QUADRIL * F - medidas["Corpo"][1]};',
            '    // pontos do corpo em relação ao centro da caixa, já na escala do jogo (olhando para a frente)',
            '    public static Vector2 Cabeca => new(0.0f, -496.0f);', '    public static Vector2 Coracao => new(0.0f, -144.0f);',
            '    public static Vector2 MaoE => new(-624.0f, 200.0f);', '    public static Vector2 MaoD => new(616.0f, 200.0f);',
            '    public static Vector2 Tentaculos => new(0.0f, 424.0f);',
            '    public static readonly string[] Sons = { "acoite", "agarrar", "arrastar", "dano", "lua_cai", "morte", "raio_peito", "rugido" };',
            '}', '']
    open(f'{pasta}/FolhaLua.g.cs', 'w').write('\n'.join(lin))

    if painel:
        # montagem de conferência: tudo no lugar, e as peças tingidas para ver os recortes
        mont = Image.new('RGBA', (L * F, A * F), (38, 36, 66, 255))
        tint = Image.new('RGBA', (L * F, A * F), (38, 36, 66, 255))
        cores = {'AsaE': (255, 120, 120), 'AsaD': (120, 120, 255), 'Corpo': (255, 255, 255), 'BracoE': (120, 255, 120), 'BracoD': (255, 255, 120)}
        for nome in ('AsaE', 'AsaD', 'Corpo', 'BracoE', 'BracoD'):
            img = feitas[nome][0]
            mont.alpha_composite(img)
            g = np.array(img).astype(np.float32)
            c = np.array(cores[nome], np.float32) / 255
            g[..., :3] *= c
            tint.alpha_composite(Image.fromarray(g.astype(np.uint8), 'RGBA'))
        dois = Image.new('RGBA', (L * F * 2, A * F))
        dois.paste(mont, (0, 0)); dois.paste(tint, (L * F, 0))
        dois.save(painel)


if __name__ == '__main__':
    main()
