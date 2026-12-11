# Esboço das camadas de cada dimensão (só retângulos, a partir das constantes do código), para conferir a borda
from PIL import Image, ImageDraw
def desenhar(nome, W, H, itens):
    esc = 0.5
    im = Image.new('RGB', (int(W*esc), int(H*esc)), (20, 20, 28))
    d = ImageDraw.Draw(im)
    # borda que o jogador não alcança: 41 de cada lado e 42 embaixo
    d.rectangle([0, 0, W*esc, 41*esc], fill=(70, 20, 20)); d.rectangle([0, (H-42)*esc, W*esc, H*esc], fill=(70, 20, 20))
    d.rectangle([0, 0, 41*esc, H*esc], fill=(70, 20, 20)); d.rectangle([(W-43)*esc, 0, W*esc, H*esc], fill=(70, 20, 20))
    for (x, y, w, h, cor, rot) in itens:
        d.rectangle([x*esc, y*esc, (x+w)*esc, (y+h)*esc], outline=cor, width=2)
        d.text((x*esc+3, y*esc+2), rot, fill=cor)
    im.save(f'/tmp/esboco_{nome}.png')
    # conferência: algum item invade a borda?
    for (x, y, w, h, cor, rot) in itens:
        if x < 41 or y < 41 or x + w > W - 43 or y + h > H - 42:
            print(nome, 'NA BORDA:', rot, (x, y, x + w, y + h))
W=1400; H=600
desenhar('sonho', W, H, [
    (250, 196, 900, 60, (90,140,255), 'lago (nível 196)'),
    (45, 206, W-90, 300-214, (150,150,150), 'cavernas rasas'),
    (45, 300, W-90, 122, (200,120,255), 'Leito dos Pesadelos'),
    (0+45, 428, W-90, 5, (170,190,245), 'Selo do Hardmode 428-433'),
    (45, 440, W-90, 112, (90,200,255), 'Raízes do Sono'),
    (1156, 210, 190, 80, (255,220,120), 'Dormitórios'),
])
W=1600; H=700
base=[120,182,244,308]; alt=[40,32,32,34]
itens=[(30, base[k]-alt[k], W-60, alt[k], (255,150,80), f'andar {k}') for k in range(4)]
itens += [(50, 48, W-210-100, 26, (150,150,150), 'cavernas de cima'),
          (W-210, 120-70, 160, 70, (255,90,60), 'câmara do Ferreiro'),
          (50, 330, W-100, 100, (200,200,200), 'Minas do Ferro Cego'),
          (50, 435, W-100, 5, (230,120,90), 'Selo dos Mecânicos 435-440'),
          (50, 446, W-100, 84, (255,110,40), 'Fundo da Escória'),
          (50, 535, W-100, 5, (120,220,130), 'Selo da Plantera 535-540'),
          (W//2-96-5, 552-5, 192+10, 88+10, (255,230,90), 'Câmara da Engrenagem (com casca)')]
desenhar('forja', W, H, itens)
W=1400; H=800
desenhar('tear', W, H, [
    (190-50, 112-16, 1040, 32, (200,160,255), 'faixa de ilhas 1'),
    (190-50, 204-16, 1040, 32, (200,160,255), 'faixa 2: Tribunal (700) e Oficina (1050)'),
    (190-50, 296-16, 1040, 32, (200,160,255), 'faixa 3'),
    (110, 396, 20, 752-396, (220,220,240), 'poste'),
    (1271, 396, 20, 752-396, (220,220,240), 'poste'),
    (130, 480, 1141, 10, (255,120,140), 'tecido 480-489'),
    (135, 445, 465, 35, (90,200,90), 'mundo tecido'),
    (600, 400, 200, 80, (255,230,140), 'arena da Tecelã'),
    (858, 445, 406, 35, (200,90,120), 'armação de fios'),
    (130, 490, 1141, 246, (140,110,200), 'Avesso'),
    (970, 490, 220, 258, (255,140,60), 'Ninho do Avesso'),
    (130, 736, 1141, 16, (180,180,200), 'fundo do quadro 736-752'),
])
