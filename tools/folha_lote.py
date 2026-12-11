# Folha numerada de um lote de ícones (8x8, ampliado 2x) para revisar e classificar.
# Uso: folha_lote.py L001 [L002 ...] -> /tmp/folhas/<lote>.png
import sys
from PIL import Image, ImageDraw
R = '/mnt/project-files/ruptura/arte/bruto/itens/'
for lote in sys.argv[1:]:
    C = 84
    f = Image.new('RGBA', (8 * C, 8 * C), (52, 52, 64, 255))
    d = ImageDraw.Draw(f)
    for i in range(64):
        try:
            im = Image.open(f'{R}{lote}/{i:02d}.png').convert('RGBA')
        except FileNotFoundError:
            continue
        b = im.getbbox()
        if b: im = im.crop(b)
        s = min(64 / im.width, 64 / im.height, 2)
        im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.NEAREST)
        x, y = i % 8 * C, i // 8 * C
        f.alpha_composite(im, (x + (C - im.width) // 2, y + 14 + (70 - im.height) // 2))
        d.text((x + 3, y + 1), str(i), fill=(255, 230, 120, 255))
    f.save(f'/tmp/folhas/{lote}.png')
    print(lote)
