# Gera os textos das espadas mágicas (0.7.1) em pt-BR e en-US.
# Uso: python3 espadas_textos.py <src/Ruptura>
import sys, os

E = [
 ("Aurora de Quartzo", "Quartz Aurora", "Coro de Quartzo", "Quartz Choir",
  ["O terceiro golpe do combo solta 3 espadas de cristal que perseguem os inimigos", "Os acertos dos poderes confundem"],
  ["The third swing of the combo releases 3 homing crystal swords", "Power hits confuse enemies"]),
 ("Lâmina das Marés Paradas", "Stilled Tide Blade", "Mãe das Marés Paradas", "Mother of Still Tides",
  ["Cada golpe que acerta guarda uma carga de maré, até 6", "O terceiro golpe gasta as cargas e abre um redemoinho no cursor que puxa os inimigos", "Mais cargas, redemoinho maior e mais forte"],
  ["Each swing that hits stores a tide charge, up to 6", "The third swing spends them to open a whirlpool at the cursor that pulls enemies in", "More charges make it bigger and stronger"]),
 ("Juramento do Limiar", "Threshold Oath", "Cavaleiro do Limiar", "Threshold Knight",
  ["Cada golpe que acerta jura uma espada que gira em volta de você, até 5", "As espadas juradas ferem quem passa na frente", "O terceiro golpe lança todas no cursor"],
  ["Each swing that hits swears in a sword that circles you, up to 5", "Sworn swords cut whatever they pass in front of", "The third swing launches them all at the cursor"]),
 ("Sol Negro", "Black Sun", "O Eclipse Vivo", "The Living Eclipse",
  ["O terceiro golpe chama uma coluna de fogo negro do céu sobre o inimigo mais perto do cursor", "Os acertos dos poderes aplicam Fogo do Inferno"],
  ["The third swing calls a column of black fire down on the enemy nearest the cursor", "Power hits inflict Hellfire"]),
 ("Prisma de Vidro", "Glass Prism", "Serpente de Vidro", "The Glass Serpent",
  ["Todo golpe dispara uma lâmina de vidro", "Ao acertar, ela se parte em 3 cacos de cor que atravessam", "Os acertos dos poderes confundem"],
  ["Every swing fires a glass blade", "On hit it shatters into 3 piercing shards of colour", "Power hits confuse enemies"]),
 ("Espadão do Colosso", "Colossus Greatsword", "Colosso Petrificado", "Petrified Colossus",
  ["Lento e pesado, com muito recuo", "O terceiro golpe derruba uma espada gigante de pedra no cursor, que racha o chão e treme a tela", "Os acertos dos poderes deixam lento"],
  ["Slow and heavy, with strong knockback", "The third swing drops a giant stone sword at the cursor that cracks the ground and shakes the screen", "Power hits slow enemies"]),
 ("Tesoura dos Fiandeiros", "Spinners' Shears", "Os Fiandeiros", "The Spinners",
  ["Todo golpe solta duas lâminas que fazem curva e se cruzam no cursor, como uma tesoura", "Os acertos dos poderes deixam lento"],
  ["Every swing releases two blades that curve and cross at the cursor like shears", "Power hits slow enemies"]),
 ("Lâmina do Primeiro Fio", "First Thread Blade", "O Primeiro Fio", "The First Thread",
  ["Cada acerto corre por um fio até 2 inimigos perto", "O terceiro golpe abre uma fenda dourada à sua frente, que corta tudo ao longo dela", "Os acertos dos poderes aplicam Fogo do Inferno"],
  ["Each hit runs along a thread to 2 nearby enemies", "The third swing tears open a golden rift ahead of you that cuts everything along it", "Power hits inflict Hellfire"]),
]

def esc(s): return s.replace('\\', '\\\\').replace('"', '\\"')

def gerar(lang):
    pt = lang == 'pt-BR'
    linhas = ['// Gerado por tools/espadas_textos.py. Não editar à mão.']
    for i, (npt, nen, cpt, cen, lpt, len_) in enumerate(E):
        topo = "[c/ffd9a0:Espada mágica]" if pt else "[c/ffd9a0:Magic sword]"
        combo = "Corta num combo de três golpes" if pt else "Slashes in a three-swing combo"
        pe = f"[c/9a9aa8:Do tema: {cpt}]" if pt else f"[c/9a9aa8:Theme: {cen}]"
        corpo = "\\n".join(esc(x) for x in [topo, combo] + (lpt if pt else len_) + [pe])
        linhas.append(f'ES{i + 1:02}: {{')
        linhas.append(f'\tDisplayName: "{esc(npt if pt else nen)}"')
        linhas.append(f'\tTooltip: "{corpo}"')
        linhas.append('}')
    return "\n".join(linhas) + "\n"

if __name__ == '__main__':
    raiz = sys.argv[1]
    pasta = os.path.join(raiz, 'Localization', 'Espadas')
    os.makedirs(pasta, exist_ok=True)
    for lang in ('pt-BR', 'en-US'):
        with open(os.path.join(pasta, f'{lang}_Mods.Ruptura.Items.hjson'), 'w', encoding='utf-8') as f:
            f.write(gerar(lang))
    print('feito')
