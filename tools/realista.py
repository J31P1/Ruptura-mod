# Refaz uma arte de pixels grandes em alta resolução, no jeito das artes do jogo base: contorno preto vira sombra,
# as faixas de cor viram degradês de muitos tons e a silhueta perde os degraus. Tudo por código, sem gerador de imagem.
#
#   from realista import refazer
#   grande = refazer(imagem_rgba, fator=4)
#
# Materiais reconhecidos pela cor: pele (bege), brilho (verde-água) e osso (garras e chifres).
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

NADA, PELE, BRILHO, OSSO = 0, 1, 2, 3

# rampas de cor medidas no Senhor da Lua do jogo base (só as cores; nenhum pixel dele é copiado)
RAMPAS = {
    PELE: [(0.00, (38, 26, 30)), (0.10, (51, 36, 35)), (0.24, (93, 68, 65)), (0.36, (117, 93, 91)), (0.47, (146, 108, 93)),
           (0.57, (170, 122, 97)), (0.68, (181, 150, 104)), (0.80, (202, 182, 141)), (0.90, (218, 201, 169)), (1.00, (237, 224, 188))],
    BRILHO: [(0.00, (10, 44, 44)), (0.14, (24, 93, 66)), (0.36, (28, 150, 128)), (0.52, (21, 201, 122)), (0.64, (34, 221, 151)),
             (0.78, (109, 227, 191)), (0.90, (181, 255, 224)), (1.00, (246, 255, 250))],
    OSSO: [(0.00, (58, 46, 46)), (0.22, (104, 92, 84)), (0.45, (163, 150, 132)), (0.70, (218, 205, 185)), (0.88, (255, 241, 219)),
           (1.00, (255, 252, 240))],
}
NIVEIS = {PELE: 13, BRILHO: 11, OSSO: 8}
# luminância de origem que vira tom 0 e tom 1, por material
FAIXA = {PELE: (48, 205), BRILHO: (62, 250), OSSO: (72, 250)}
# manchas de osso menores que isto (em pixels de origem) são brilho claro da pele, não garra
ILHA_OSSO = 14


def disco(r):
    n = int(np.ceil(r))
    y, x = np.ogrid[-n:n + 1, -n:n + 1]
    return x * x + y * y <= r * r + 0.01


def cor_da_rampa(mat, t):
    pts = RAMPAS[mat]
    xs = [p[0] for p in pts]
    out = np.zeros(t.shape + (3,), np.float32)
    for c in range(3):
        out[..., c] = np.interp(t, xs, [p[1][c] for p in pts])
    return out


def classificar(a, sem_osso=None):
    """a: matriz (h, w, 4) uint8. Devolve (material, tom, contorno). sem_osso: máscara onde osso vira pele."""
    r, g, b, al = [a[..., i].astype(np.int32) for i in range(4)]
    op = al > 127
    mx = np.maximum(np.maximum(r, g), b)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    contorno = op & (mx < 62)
    brilho = op & ~contorno & (g - r > 26) & (g >= b - 12)
    branco = op & ~contorno & (r > 225) & (g > 232) & (b > 205)
    osso = op & ~contorno & ~brilho & ~branco & (np.abs(r - g) <= 10) & (r - b >= 10) & (r - b <= 42)
    if sem_osso is not None:
        osso &= ~sem_osso
    pele = op & ~contorno & ~brilho & ~branco & ~osso
    mat = np.zeros(a.shape[:2], np.uint8)
    mat[pele] = PELE
    mat[brilho] = BRILHO
    mat[osso] = OSSO
    # branco puro (reflexo): fica com o material do vizinho classificado mais próximo
    if branco.any():
        _, (iy, ix) = ndi.distance_transform_edt(mat == NADA, return_indices=True)
        mat[branco] = mat[iy, ix][branco]
    # ilhas pequenas de osso dentro da pele (brilho claro da pele) voltam a ser pele
    rot, n = ndi.label(mat == OSSO)
    if n:
        tam = ndi.sum(np.ones_like(rot), rot, range(1, n + 1))
        for i, t in enumerate(tam, 1):
            if t < ILHA_OSSO:
                mat[rot == i] = PELE
    # contorno: herda o material mais próximo e fica com o tom mais escuro
    falta = contorno
    if falta.any():
        _, (iy, ix) = ndi.distance_transform_edt(mat == NADA, return_indices=True)
        prox = mat[iy, ix]
        mat = np.where(falta, prox, mat)
    tom = np.zeros(a.shape[:2], np.float32)
    for m, (l0, l1) in FAIXA.items():
        s = mat == m
        tom[s] = np.clip((lum[s] - l0) / (l1 - l0), 0, 1)
    tom[contorno] = 0.0
    mat[~op] = NADA
    return mat, tom, contorno


def ampliar(m, f):
    return np.repeat(np.repeat(m, f, 0), f, 1)


def alisar(m, f, sigma=2.6, r=2.0, voltas=14):
    """m: máscara na resolução de origem. Devolve a máscara f vezes maior, sem degraus, com a borda perto de onde estava."""
    M = ampliar(m, f)
    if not m.any():
        return M
    d = disco(r)
    g = disco(r + 1.2)
    grosso = ndi.binary_opening(M, structure=g)
    fino = M & ~grosso
    C = ~M
    vao_fino = C & ~ndi.binary_opening(C, structure=g)
    dentro = ndi.binary_erosion(grosso, structure=d)
    fora = ndi.binary_dilation(M, structure=d)
    X = grosso.copy()
    for _ in range(voltas):
        B = ndi.gaussian_filter(X.astype(np.float32), sigma)
        X = ((B > 0.5) | dentro) & fora
    # partes finas (garras, fios, pontas) e vãos finos: vêm da ampliação cúbica, que arredonda sem partir o traço
    zona = ndi.binary_dilation(fino | vao_fino, structure=disco(2.5))
    if zona.any():
        cub = ndi.zoom(m.astype(np.float32), f, order=3, mode='nearest', grid_mode=True) > 0.5
        X = np.where(zona, cub, X)
    return X


def ruido(h, w, semente=7):
    rng = np.random.default_rng(semente)
    tot = np.zeros((h, w), np.float32)
    for esc, peso in ((48, 0.5), (20, 0.3), (8, 0.2)):
        base = rng.random((h // esc + 3, w // esc + 3)).astype(np.float32)
        z = ndi.zoom(base, esc, order=3)[:h, :w]
        tot += peso * (z - 0.5)
    return tot


def refazer(img, fator=4, sigma_tom=2.4, textura=0.05, semente=7, alisar_borda=True, completo=False, sem_osso=None):
    """img: PIL RGBA de pixels grandes. Devolve PIL RGBA fator vezes maior, redesenhada."""
    a = np.array(img.convert('RGBA'))
    mat, tom, contorno = classificar(a, sem_osso)
    h, w = mat.shape
    H, W = h * fator, w * fator
    # silhueta e fronteiras entre materiais, sem degraus
    S = ampliar(mat != NADA, fator)
    if alisar_borda:
        S = alisar(mat != NADA, fator)
    grande = np.zeros((H, W), np.uint8)
    blocos = ampliar(mat, fator)
    mb = alisar(mat == BRILHO, fator) if alisar_borda else blocos == BRILHO
    mo = alisar(mat == OSSO, fator) if alisar_borda else blocos == OSSO
    grande[S] = PELE
    grande[S & mb] = BRILHO
    grande[S & mo] = OSSO
    # onde a silhueta alisada passou da original, o material vem do vizinho mais próximo
    tem = blocos != NADA
    _, (iy, ix) = ndi.distance_transform_edt(~tem, return_indices=True)
    perto = blocos[iy, ix]
    so_pele = S & (grande == PELE) & (perto != PELE) & ~tem
    grande[so_pele] = perto[so_pele]
    # tom: amplia e borra dentro de cada material, sem misturar um com o outro
    tomb = ampliar(tom, fator)
    tomb = tomb[iy, ix]
    saida = np.zeros((H, W, 4), np.uint8)
    tons = np.zeros((H, W), np.float32)
    rd = ruido(H, W, semente)
    for m in (PELE, BRILHO, OSSO):
        s = grande == m
        if not s.any():
            continue
        orig = (blocos == m)
        peso = ndi.gaussian_filter(orig.astype(np.float32), sigma_tom)
        val = ndi.gaussian_filter(np.where(orig, tomb, 0).astype(np.float32), sigma_tom)
        t = np.where(peso > 1e-3, val / np.maximum(peso, 1e-3), tomb)
        # um pouco de contraste local para as dobras não sumirem no borrão
        largo = ndi.gaussian_filter(np.where(orig, tomb, 0).astype(np.float32), sigma_tom * 3.2) / np.maximum(
            ndi.gaussian_filter(orig.astype(np.float32), sigma_tom * 3.2), 1e-3)
        t = t + 0.22 * (t - largo)
        if m == PELE:
            t = t + textura * rd * 2.0
        elif m == BRILHO:
            t = t + textura * 0.6 * rd * 2.0
        n = NIVEIS[m]
        q = np.clip(np.round(np.clip(t, 0, 1) * (n - 1)) / (n - 1), 0, 1)
        tons[s] = q[s]
        cor = cor_da_rampa(m, q)
        saida[s, :3] = np.clip(cor[s], 0, 255).astype(np.uint8)
        saida[s, 3] = 255
    res = Image.fromarray(saida, 'RGBA')
    return (res, grande, tons) if completo else res


if __name__ == '__main__':
    import sys
    src, dst = sys.argv[1], sys.argv[2]
    f = int(sys.argv[3]) if len(sys.argv) > 3 else 4
    refazer(Image.open(src), f).save(dst)
    print('ok', dst)
