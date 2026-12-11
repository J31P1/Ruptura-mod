# Aplica os sprites da PixelLab no código do Ruptura: recorta, amplia 2x (escala do Terraria) e monta a folha do chefe.
from PIL import Image
R = '/mnt/project-files/ruptura/src/Ruptura'
P = '/tmp/pl'
def crop(im):
    b = im.getbbox(); return im.crop(b) if b else im
def x2(im): return im.resize((im.width*2, im.height*2), Image.NEAREST)
def item(src, dst):
    im = x2(crop(Image.open(f'{P}/{src}').convert('RGBA'))); im.save(f'{R}/{dst}'); return im.size
print('faca', item('p_faca_13.png', 'Content/Items/Weapons/FacaDeFerrugem.png'))
print('proj', item('p_faca_13.png', 'Content/Projectiles/FacaDeFerrugemProj.png'))
print('isca', item('p_isca_05.png', 'Content/Items/Consumables/IscaDeSucata.png'))
print('chave', item('p_chave_02.png', 'Content/Items/Tools/ChaveDoPoco.png'))
print('sucata', item('p_sucata_01.png', 'Content/Items/Materials/SucataViva.png'))
print('parafuso', item('parafuso.png', 'Content/Projectiles/ParafusoHostil.png'))
frames = [Image.open(f'{P}/anim_{i:02d}.png').convert('RGBA') for i in range(1,5)] + [Image.open(f'{P}/fase2_{i:02d}.png').convert('RGBA') for i in range(4)]
# Recorte comum a todos os quadros, para os pés ficarem na base do quadro.
bx = [f.getbbox() for f in frames]
box = (min(b[0] for b in bx), min(b[1] for b in bx), max(b[2] for b in bx), max(b[3] for b in bx))
frames = [x2(f.crop(box)) for f in frames]
w, h = frames[0].size
sheet = Image.new('RGBA', (w, h*len(frames)), (0,0,0,0))
for i, f in enumerate(frames): sheet.paste(f, (0, h*i))
sheet.save(f'{R}/Content/NPCs/Ferromandibula/Ferromandibula.png')
print('boss frame', w, h, 'sheet', sheet.size)
# Ícone do chefe no mapa: a cabeça, recortada do primeiro quadro.
f0 = Image.open(f'{P}/anim_01.png').convert('RGBA').crop(box)
head = crop(f0.crop((int(f0.width*0.55), 0, f0.width, int(f0.height*0.75))))
head.thumbnail((32, 32), Image.NEAREST)
head.save(f'{R}/Content/NPCs/Ferromandibula/Ferromandibula_Head_Boss.png')
print('head', head.size)
