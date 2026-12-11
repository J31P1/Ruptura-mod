# Nomes e descrições dos itens feitos à mão que entraram depois do catálogo (materiais de chefe, etc.).
# Gera Localization/Extras/{pt-BR,en-US}_Mods.Ruptura.Items.hjson. Uso: python3 extras_textos.py
import os
DEST = '/mnt/project-files/ruptura/src/Ruptura/Localization/Extras'

# id: (nome pt, nome en, linhas pt, linhas en, chefe pt, chefe en)
T = {
    'D0401': ('Cera de Vela Morta', 'Dead Candle Wax', ['Ainda morna. A chama que a derreteu não era deste mundo'], ['Still warm. The flame that melted it was not of this world'], 'Mariposa da Vela Morta', 'Moth of the Dead Candle'),
    'D0402': ('Fio de Areia', 'Sand Thread', ['Areia fiada tão fina que não se desfaz'], ['Sand spun so fine it no longer falls apart'], 'Escaravelho das Areias Tecidas', 'Scarab of Woven Sands'),
    'D0403': ('Presa da Geada', 'Frost Fang', ['Fria o bastante para calar o som em volta'], ['Cold enough to hush the sound around it'], 'Matriarca da Geada Muda', 'Mute Frost Matriarch'),
    'D0404': ('Corda de Titereiro', "Puppeteer's Cord", ['Puxa de leve, como se ainda houvesse alguém na outra ponta'], ['It tugs gently, as if someone still held the other end'], 'Leviatã de Cordas', 'String Leviathan'),
    'D0405': ('Caco de Espelho Verdadeiro', 'True Mirror Shard', ['O reflexo nele chega um instante antes de você'], ['Its reflection arrives a moment before you do'], 'Rainha Espelho', 'The Mirror Queen'),
    'D0406': ('Elo de Luz', 'Link of Light', ['Um elo da corrente que prendia o Véu. Ainda fecha sozinho'], ['A link of the chain that held the Veil. It still closes by itself'], 'Carcereiro do Véu', 'The Veil Jailer'),
    'D0407': ('Sutura Viva', 'Living Suture', ['Duas carnes que se odeiam, costuradas. O ponto continua apertando'], ['Two fleshes that hate each other, stitched. The seam keeps tightening'], 'A Chaga Bifronte', 'The Two-Faced Wound'),
    'D0408': ('Escama de Vidro', 'Glass Scale', ['Corta a luz em sete antes de cortar o dedo'], ['It cuts light into seven before it cuts your finger'], 'A Serpente de Vidro', 'The Glass Serpent'),
    'D0409': ('Dobrão Afogado', 'Drowned Doubloon', ['Paga da tripulação que nunca chegou ao porto'], ['Wages of a crew that never reached port'], 'O Almirante Afogado', 'The Drowned Admiral'),
}


# itens com descrição livre: id: (nome pt, nome en, [linhas pt], [linhas en])
LIVRES = {
    'AgulhaPartida': ('Agulha Partida', 'Broken Needle',
        ['Liga ou desliga o Modo Ruptura neste mundo (não se gasta)',
         'Modo Ruptura: chefes do mod com 3x de vida e ataques mais rápidos, inimigos e chefes do jogo mais fortes',
         'Apanhar sem morrer enche a barra de Tensão: cheia, dá 8 s de +18% de dano e +12 de defesa',
         'Itens míticos caem com 60% de chance',
         'Só em mundo Expert ou Mestre, e sem chefe vivo',
         "[c/c8b48c:'Partiu no último ponto. O Véu nunca foi fechado.']"],
        ['Turns Ruptura Mode on or off in this world (not consumed)',
         'Ruptura Mode: mod bosses have 3x life and faster attacks, enemies and vanilla bosses are stronger',
         'Taking hits without dying fills the Tension bar: when full, 8 s of +18% damage and +12 defense',
         'Mythic items drop with a 60% chance',
         'Expert or Master worlds only, and with no boss alive',
         "[c/c8b48c:'It broke on the last stitch. The Veil was never closed.']"]),
    'AgulhaDoJuramento': ('Agulha do Juramento', 'Oath Needle',
        ['Liga o Modo Impossível neste mundo. [c/ff5050:Não tem volta]',
         'Só funciona num mundo Expert ou Mestre em que nenhum chefe caiu',
         'Modo Impossível: chefes do mod com 4x de vida, inimigos com muito mais vida e dano',
         'Elites aparecem: Veloz, Explosivo, Vampírico e Blindado',
         'O enjoo de poção dura 25% mais; a barra de Tensão continua valendo',
         'Itens míticos caem sempre',
         "[c/c8b48c:'Quem costura com ela promete terminar.']"],
        ['Turns Impossible Mode on in this world. [c/ff5050:There is no way back]',
         'Only works in an Expert or Master world where no boss has fallen',
         'Impossible Mode: mod bosses have 4x life, enemies have far more life and damage',
         'Elites appear: Swift, Volatile, Vampiric and Armored',
         'Potion sickness lasts 25% longer; the Tension bar still applies',
         'Mythic items always drop',
         "[c/c8b48c:'Whoever sews with it promises to finish.']"]),
}


def esc(s):
    return s.replace('\\', '\\\\').replace('"', '\\"')


def gerar(lingua):
    pt = lingua == 'pt-BR'
    out = []
    for id_, (npt, nen, lpt, len_, cpt, cen) in T.items():
        nome = npt if pt else nen
        linhas = [f"[c/c8b48c:'{l}']" for l in (lpt if pt else len_)]
        linhas.append(f"[c/9a9aa8:{'De' if pt else 'From'}: {cpt if pt else cen}]")
        out.append(f'{id_}: {{\n\tDisplayName: "{esc(nome)}"\n\tTooltip: "{(chr(92) + "n").join(esc(l) for l in linhas)}"\n}}')
    for id_, (npt, nen, lpt, len_) in LIVRES.items():
        linhas = lpt if pt else len_
        out.append(f'{id_}: {{\n\tDisplayName: "{esc(npt if pt else nen)}"\n\tTooltip: "{(chr(92) + "n").join(esc(l) for l in linhas)}"\n}}')
    return '\n'.join(out) + '\n'


if __name__ == '__main__':
    os.makedirs(DEST, exist_ok=True)
    for lingua in ('pt-BR', 'en-US'):
        with open(f'{DEST}/{lingua}_Mods.Ruptura.Items.hjson', 'w', encoding='utf-8') as f:
            f.write(gerar(lingua))
    print(len(T) + len(LIVRES), 'itens')
