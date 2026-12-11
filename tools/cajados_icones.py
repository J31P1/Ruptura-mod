# nome, pasta/arquivo, L, A, Colunas, idle(ini,n), ataque(ini,n)
F = [
 ("Ferromandibula","NPCs/Ferromandibula/Ferromandibula",252,160,8,(0,8),(24,8)),
 ("MariposaDaVelaMorta","NPCs/Chefes/MariposaDaVelaMorta/MariposaDaVelaMorta",125,126,16,None,None),
 ("CoroDeQuartzo","NPCs/Chefes/CoroDeQuartzo/CoroDeQuartzo",154,155,13,(0,9),(9,9)),
 ("EscaravelhoDasAreias","NPCs/Chefes/EscaravelhoDasAreias/EscaravelhoDasAreias",128,116,16,None,None),
 ("MaeDasMares","NPCs/Chefes/MaeDasMares/MaeDasMares",128,128,16,None,None),
 ("Lanterneira","NPCs/Chefes/Lanterneira/Lanterneira",117,128,17,None,None),
 ("SineiroAfogado","NPCs/Chefes/SineiroAfogado/SineiroAfogado",119,119,17,None,None),
 ("MatriarcaDaGeada","NPCs/Chefes/MatriarcaDaGeada/MatriarcaDaGeada",128,118,16,None,None),
 ("LeviataDeCordas","NPCs/Chefes/LeviataDeCordas/LeviataDeCordas",152,146,13,None,None),
 ("CavaleiroDoLimiar","NPCs/Chefes/CavaleiroDoLimiar/CavaleiroDoLimiar",128,114,16,None,None),
 ("RainhaEspelho","NPCs/Chefes/RainhaEspelho/RainhaEspelho",125,124,16,None,None),
 ("CarcereiroDoVeu","NPCs/Chefes/CarcereiroDoVeu/CarcereiroDoVeu",127,128,16,None,None),
 ("HidraDeFuligem","NPCs/Chefes/HidraDeFuligem/HidraDeFuligem",152,139,13,None,None),
 ("FerreiroCego","NPCs/Chefes/FerreiroCego/FerreiroCego",160,147,12,None,None),
 ("ChagaBifronte","NPCs/Chefes/ChagaBifronte/ChagaBifronte",128,128,16,None,None),
 ("RainhaMicelia","NPCs/Chefes/RainhaMicelia/RainhaMicelia",127,122,16,None,None),
 ("ArautoDaCicatriz","NPCs/Chefes/ArautoDaCicatriz/ArautoDaCicatriz",146,160,14,None,None),
 ("EclipseVivo","NPCs/Chefes/EclipseVivo/EclipseVivo",121,117,16,None,None),
 ("SerpenteDeVidro","NPCs/Chefes/SerpenteDeVidro/SerpenteDeVidro",64,64,32,(0,9),(27,9)),
 ("ColossoPetrificado","NPCs/Chefes/ColossoPetrificado/ColossoPetrificado",160,160,12,None,None),
 ("AlmiranteAfogado","NPCs/Chefes/AlmiranteAfogado/AlmiranteAfogado",159,159,12,None,None),
 ("EngrenagemPrimeva","NPCs/Chefes/EngrenagemPrimeva/EngrenagemPrimeva",160,159,12,None,None),
 ("EstrelaDevoradora","NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradora",154,150,13,(0,6),(6,17)),
 ("SenhorDaLuaRestaurado","NPCs/Chefes/LuaRestaurada/SenhorDaLuaRestaurado",256,255,8,(0,9),(9,9)),
 ("Fiandeiros","NPCs/Chefes/Fiandeiros/Fiandeiros",128,122,16,(0,9),(9,17)),
 ("JuizSemFio","NPCs/Chefes/JuizSemFio/JuizSemFio",160,146,12,(0,9),(9,17)),
 ("TeceloaSemRosto","NPCs/Chefes/TeceloaSemRosto/TeceloaSemRosto",152,150,13,None,None),
 ("PrimeiroFio","NPCs/Chefes/PrimeiroFio/PrimeiroFio",96,96,17,None,None),
]
# Ícones dos cajados dos chefes, desenhados em código: haste diagonal com faixas, um berço na ponta segurando a
# cabeça do chefe (o ícone do mapa dele, reduzido), contorno escuro e brilhos da cor do chefe.
import sys, math
from PIL import Image, ImageDraw, ImageFilter
base = sys.argv[2] if len(sys.argv) > 2 else 'src/Ruptura/Content/'
saida = sys.argv[1]
W = 44
# cor do tema (mesma ordem dos chefes) e estilo da haste: madeira, cristal, osso, metal, torcida
TEMA = {
 'Ferromandibula': ((214,120,60),'metal'), 'MariposaDaVelaMorta': ((255,190,100),'madeira'), 'CoroDeQuartzo': ((255,150,210),'cristal'),
 'EscaravelhoDasAreias': ((235,205,130),'osso'), 'MaeDasMares': ((140,230,240),'torcida'), 'Lanterneira': ((255,170,80),'madeira'),
 'SineiroAfogado': ((120,220,230),'metal'), 'MatriarcaDaGeada': ((170,230,255),'cristal'), 'LeviataDeCordas': ((190,130,255),'torcida'),
 'CavaleiroDoLimiar': ((255,210,120),'metal'), 'RainhaEspelho': ((220,230,255),'cristal'), 'CarcereiroDoVeu': ((140,220,255),'metal'),
 'HidraDeFuligem': ((255,120,60),'osso'), 'FerreiroCego': ((255,150,60),'metal'), 'ChagaBifronte': ((200,90,200),'osso'),
 'RainhaMicelia': ((110,200,255),'madeira'), 'ArautoDaCicatriz': ((120,190,255),'torcida'), 'EclipseVivo': ((255,110,60),'metal'),
 'SerpenteDeVidro': ((200,240,255),'cristal'), 'ColossoPetrificado': ((240,180,80),'osso'), 'AlmiranteAfogado': ((110,255,190),'madeira'),
 'EngrenagemPrimeva': ((235,185,90),'metal'), 'EstrelaDevoradora': ((170,140,255),'cristal'), 'SenhorDaLuaRestaurado': ((120,255,210),'torcida'),
 'Fiandeiros': ((200,170,255),'torcida'), 'JuizSemFio': ((130,115,225),'madeira'), 'TeceloaSemRosto': ((235,235,255),'osso'),
 'PrimeiroFio': ((255,235,170),'metal'),
}
def mix(a, b, k): return tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3))
def escuro(c, k): return mix(c, (12, 10, 20), k)
def claro(c, k): return mix(c, (255, 255, 255), k)

HASTE = {  # base, luz, sombra, faixa
 'madeira': lambda t: ((120, 78, 48), (168, 116, 70), (70, 42, 28), mix(t, (230, 190, 90), 0.5)),
 'cristal': lambda t: (mix(t, (200, 200, 230), 0.3), claro(t, 0.65), escuro(t, 0.45), claro(t, 0.85)),
 'osso':    lambda t: ((206, 196, 170), (240, 234, 214), (130, 118, 100), escuro(t, 0.2)),
 'metal':   lambda t: ((120, 124, 138), (196, 200, 214), (60, 62, 76), mix(t, (255, 210, 120), 0.4)),
 'torcida': lambda t: (escuro(t, 0.35), claro(t, 0.35), escuro(t, 0.7), claro(t, 0.7)),
}

def cabeca(path, lado):
    im = Image.open(base + path + '_Head_Boss.png').convert('RGBA')
    im = im.crop(im.getbbox())
    k = lado / max(im.size)
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 110 else (0, 0, 0, 0)
    return im

def contorno(im, cor):
    a = im.split()[3].point(lambda v: 255 if v > 0 else 0)
    d = a.filter(ImageFilter.MaxFilter(3))
    fundo = Image.new('RGBA', im.size, cor + (255,))
    out = Image.new('RGBA', im.size, (0, 0, 0, 0))
    out.paste(fundo, (0, 0), d)
    out.alpha_composite(im)
    return out

def icone(n, nome, path):
    tema, estilo = TEMA[nome]
    cb, cl, cs, cf = HASTE[estilo](tema)
    im = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    a0, a1 = (3, 41), (24, 20)          # haste
    dr.line([a0, a1], fill=cs + (255,), width=4)
    dr.line([a0, a1], fill=cb + (255,), width=3)
    dr.line([(a0[0] - 1, a0[1] - 1), (a1[0] - 1, a1[1] - 1)], fill=cl + (255,), width=1)
    if estilo == 'torcida':
        for i in range(2, 21, 3):
            x, y = a0[0] + i, a0[1] - i
            dr.point([(x, y), (x + 1, y)], fill=cl + (255,))
    if estilo == 'cristal':
        for i in range(3, 21, 5):
            x, y = a0[0] + i, a0[1] - i
            dr.point([(x - 1, y - 1)], fill=(255, 255, 255, 255))
    for i in (5, 12):
        x, y = a0[0] + i, a0[1] - i
        dr.line([(x - 2, y - 2), (x + 2, y + 2)], fill=cf + (255,), width=1)
        dr.point([(x - 1, y - 1)], fill=claro(cf, 0.5) + (255,))
    dr.rectangle([a0[0] - 1, a0[1] - 1, a0[0] + 1, a0[1] + 1], fill=cf + (255,))
    # pescoço e berço em meia-lua (garras abertas para cima e para a direita)
    cx, cy, R = 30, 14, 12
    dr.line([(a1[0] - 2, a1[1] + 2), (a1[0] + 2, a1[1] - 2)], fill=claro(cf, 0.2) + (255,), width=2)
    dr.arc([cx - R, cy - R, cx + R, cy + R], 35, 235, fill=escuro(cf, 0.45) + (255,), width=3)
    dr.arc([cx - R, cy - R, cx + R, cy + R], 40, 230, fill=cf + (255,), width=1)
    for ang in (35, 235):
        x = cx + R * math.cos(math.radians(ang)); y = cy + R * math.sin(math.radians(ang))
        dr.point([(round(x), round(y))], fill=claro(cf, 0.6) + (255,))
    glow = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for r, al in ((11, 40), (9, 70), (7, 95)):
        gd.ellipse([cx - r, cy - r, cx + r, cy + r], fill=claro(tema, 0.25) + (al,))
    im.alpha_composite(glow)
    hd = cabeca(path, 23)
    # cabeças muito escuras ganham luz, e um aro claro da cor do chefe só na silhueta de fora
    px = [p for p in hd.getdata() if p[3] > 0]
    lum = sum(0.3 * p[0] + 0.59 * p[1] + 0.11 * p[2] for p in px) / max(1, len(px))
    if lum < 80:
        from PIL import ImageEnhance
        rgb = ImageEnhance.Brightness(hd.convert('RGB')).enhance(min(2.3, 92 / max(1, lum)))
        rgb.putalpha(hd.split()[3]); hd = rgb
    pad = Image.new('RGBA', (hd.width + 4, hd.height + 4), (0, 0, 0, 0)); pad.paste(hd, (2, 2)); hd = pad
    m = hd.split()[3].point(lambda v: 255 if v > 0 else 0)
    fech = m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    aro = fech.filter(ImageFilter.MaxFilter(3))
    camada = Image.new('RGBA', hd.size, (0, 0, 0, 0))
    camada.paste(Image.new('RGBA', hd.size, claro(tema, 0.2) + (255,)), (0, 0), aro)
    camada.paste(Image.new('RGBA', hd.size, escuro(tema, 0.8) + (255,)), (0, 0), fech)
    camada.alpha_composite(hd)
    hd = camada
    im.alpha_composite(hd, (cx - hd.width // 2, cy - hd.height // 2))
    im = contorno(im, (16, 12, 24))
    # brilhos
    dr = ImageDraw.Draw(im)
    for (x, y) in ((42, 2), (15, 6), (42, 27)):
        c = claro(tema, 0.6) + (255,)
        dr.point([(x, y)], fill=(255, 255, 255, 255))
        dr.point([(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)], fill=c)
    im.save(f'{saida}/CJ{n + 1:02d}.png')
    return im

prev = Image.new('RGBA', (14 * 48, 2 * 48), (40, 40, 60, 255))
for n, (nome, path, *_r) in enumerate(F):
    im = icone(n, nome, path)
    prev.alpha_composite(im, (n % 14 * 48 + 2, n // 14 * 48 + 2))
prev = prev.resize((prev.width * 3, prev.height * 3), Image.NEAREST)
prev.save(saida + '/_previa.png')
print('ok')
