# Gera os textos das relíquias (0.7.1) em pt-BR e en-US.
# Uso: python3 reliquias_textos.py <src/Ruptura>
import sys, os

R = [
 ("Passo do Véu", "Veil Step", "Carcereiro do Véu", "The Veil Jailer",
  ["Ao levar dano, você some e reaparece atrás do inimigo mais perto", "Ele fica preso nas correntes por quase 1 s e você fica intocável por um instante", "Recarga: 8 s"],
  ["When hurt, you vanish and reappear behind the nearest enemy", "It is held in chains for almost 1 s and you are briefly untouchable", "Recharge: 8 s"]),
 ("Ampulheta da Maré Parada", "Hourglass of the Still Tide", "Mãe das Marés Paradas", "Mother of Still Tides",
  ["Um campo de maré parada gira em volta de você", "Inimigos dentro dele andam quase pela metade da velocidade, e os chefes um pouco mais devagar", "Projéteis inimigos comuns atravessam o campo em câmera lenta"],
  ["A field of still tide circles around you", "Enemies inside move at about half speed, bosses a little slower", "Common enemy projectiles crawl through the field in slow motion"]),
 ("Égide do Limiar", "Threshold Aegis", "Cavaleiro do Limiar", "Threshold Knight",
  ["A cada 15 s, um escudo dourado se forma em volta de você", "Ele bloqueia um golpe inteiro e devolve o impacto, ferindo e empurrando quem estiver perto"],
  ["Every 15 s, a golden shield forms around you", "It blocks one whole hit and throws the impact back, hurting and shoving nearby enemies"]),
 ("Asas da Cicatriz", "Scarred Wings", "Arauto da Cicatriz", "Herald of the Scar",
  ["Você não leva dano de queda", "Segure para baixo no ar para mergulhar muito mais rápido", "Pousar de uma queda forte solta uma onda de choque que fere e joga os inimigos para cima"],
  ["You take no fall damage", "Hold down in midair to dive much faster", "Landing from a hard fall releases a shockwave that hurts enemies and throws them up"]),
 ("Coração Bifronte", "Two-Faced Heart", "Chaga Bifronte", "The Two-Faced Wound",
  ["A cada 2/3 de segundo, suga a vida dos inimigos perto de você", "Cada um ferido devolve vida, até 6 por pulso"],
  ["Every 2/3 of a second, drains the life of enemies near you", "Each one drained heals you, up to 6 per pulse"]),
 ("Coroa de Espelhos", "Crown of Mirrors", "Rainha Espelho", "The Mirror Queen",
  ["Três espelhos giram em volta de você e cortam os inimigos que tocam", "Um espelho que encosta num projétil inimigo comum o estilhaça e fica baço por 1 s"],
  ["Three mirrors orbit you and cut the enemies they touch", "A mirror that touches a common enemy projectile shatters it and dims for 1 s"]),
 ("Olho do Eclipse", "Eye of the Eclipse", "O Eclipse Vivo", "The Living Eclipse",
  ["A cada 5 s, uma coluna de sol negro cai sobre o inimigo mais perto do cursor", "Ela fere várias vezes e aplica Fogo do Inferno"],
  ["Every 5 s, a column of black sun falls on the enemy nearest the cursor", "It hits several times and inflicts Hellfire"]),
 ("Carretel do Primeiro Fio", "Spool of the First Thread", "O Primeiro Fio", "The First Thread",
  ["Quando a vida cai abaixo de 30%, o fio para o tempo por 3 s", "Os inimigos e os projéteis inimigos comuns congelam, e você recupera 1/4 da vida", "Se um golpe fosse matar você, o fio te segura e faz o mesmo", "Recarga: 90 s"],
  ["When your life drops below 30%, the thread stops time for 3 s", "Enemies and common enemy projectiles freeze, and you recover 1/4 of your life", "If a hit would kill you, the thread holds you up and does the same", "Recharge: 90 s"]),
]

def esc(s): return s.replace('\\', '\\\\').replace('"', '\\"')

def gerar(lang):
    pt = lang == 'pt-BR'
    linhas = ['// Gerado por tools/reliquias_textos.py. Não editar à mão.']
    for i, (npt, nen, cpt, cen, lpt, len_) in enumerate(R):
        topo = "[c/ffb0e0:Relíquia]" if pt else "[c/ffb0e0:Relic]"
        pe = f"[c/9a9aa8:Do tema: {cpt}]" if pt else f"[c/9a9aa8:Theme: {cen}]"
        corpo = "\\n".join(esc(x) for x in [topo] + (lpt if pt else len_) + [pe])
        linhas.append(f'RL{i + 1:02}: {{')
        linhas.append(f'\tDisplayName: "{esc(npt if pt else nen)}"')
        linhas.append(f'\tTooltip: "{corpo}"')
        linhas.append('}')
    return "\n".join(linhas) + "\n"

if __name__ == '__main__':
    raiz = sys.argv[1]
    pasta = os.path.join(raiz, 'Localization', 'Reliquias')
    os.makedirs(pasta, exist_ok=True)
    for lang in ('pt-BR', 'en-US'):
        with open(os.path.join(pasta, f'{lang}_Mods.Ruptura.Items.hjson'), 'w', encoding='utf-8') as f:
            f.write(gerar(lang))
    print('feito')
