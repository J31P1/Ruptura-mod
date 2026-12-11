# Gera os textos dos cajados dos chefes (Localization/Cajados). Uso: python3 cajados_textos.py <pasta src/Ruptura>
import sys, os
CHEFE_PT = ["Ferromandíbula", "Mariposa da Vela Morta", "Coro de Quartzo", "Escaravelho das Areias Tecidas", "Mãe das Marés Paradas",
    "Lanterneira", "Sineiro Afogado", "Matriarca da Geada Muda", "Leviatã de Cordas", "Cavaleiro do Limiar", "Rainha Espelho",
    "Carcereiro do Véu", "Hidra de Fuligem", "O Ferreiro Cego", "Chaga Bifronte", "Rainha Micélia", "Arauto da Cicatriz", "O Eclipse Vivo",
    "Serpente de Vidro", "Colosso Petrificado", "Almirante Afogado", "A Engrenagem Primeva", "A Estrela Devoradora",
    "Senhor da Lua Restaurado", "Os Fiandeiros", "O Juiz Sem Fio", "A Tecelã Sem Rosto", "O Primeiro Fio"]
CHEFE_EN = ["Ironjaw", "Moth of the Dead Candle", "Quartz Choir", "Scarab of Woven Sands", "Mother of Still Tides", "Lanternkeeper",
    "Drowned Bellringer", "Mute Frost Matriarch", "String Leviathan", "Threshold Knight", "The Mirror Queen", "The Veil Jailer", "Soot Hydra",
    "The Blind Smith", "The Two-Faced Wound", "Mycelium Queen", "Herald of the Scar", "The Living Eclipse", "The Glass Serpent",
    "Petrified Colossus", "The Drowned Admiral", "The Primeval Gear", "The Devouring Star", "Restored Moon Lord", "The Spinners",
    "The Threadless Judge", "The Faceless Weaver", "The First Thread"]
# (nome pt, nome en, linhas pt, linhas en)
C = [
 ("Cetro de Sucata da Ferromandíbula", "Ironjaw Scrap Scepter",
  ["Invoca uma Ferromandíbula pequena", "Ela toma distância e investe com a broca, atravessando tudo no caminho", "Os acertos aplicam Icor"],
  ["Summons a tiny Ironjaw", "It backs off and charges drill-first, plowing through everything in its path", "Hits inflict Ichor"]),
 ("Pavio da Mariposa Morta", "Dead Moth Wick",
  ["Invoca uma Mariposa da Vela Morta pequena", "Voa em volta do alvo soltando fagulhas que perseguem", "Deixa nuvens de pó em brasa que queimam por 2 s"],
  ["Summons a tiny Moth of the Dead Candle", "Flutters around the target releasing homing embers", "Leaves clouds of smoldering dust that burn for 2 s"]),
 ("Batuta de Quartzo", "Quartz Baton",
  ["Invoca um Coro de Quartzo pequeno", "Cada acorde abre um anel de som em volta dele e solta 3 notas que perseguem", "Confunde os inimigos"],
  ["Summons a tiny Quartz Choir", "Each chord opens a ring of sound around it and releases 3 homing notes", "Confuses enemies"]),
 ("Cetro das Areias Tecidas", "Woven Sands Scepter",
  ["Invoca um Escaravelho das Areias pequeno", "Joga bolas de areia em arco", "A cada quatro ataques, cava e irrompe debaixo do alvo, jogando os fracos para cima"],
  ["Summons a tiny Scarab of Woven Sands", "Lobs balls of sand in an arc", "Every fourth attack, it burrows and erupts under the target, tossing weak enemies upward"]),
 ("Cajado da Maré Parada", "Still Tide Staff",
  ["Invoca uma Mãe das Marés pequena", "Faz chover gotas sobre o alvo", "De tempos em tempos prende o alvo numa bolha por 1,5 s, que estoura com dano alto", "Os fracos ficam parados dentro da bolha"],
  ["Summons a tiny Mother of Still Tides", "Rains droplets on the target", "Every so often it traps the target in a bubble for 1.5 s that bursts for heavy damage", "Weak enemies are held still inside the bubble"]),
 ("Vara da Lanterneira", "Lanternkeeper's Pole",
  ["Invoca uma Lanterneira pequena que fica perto de você", "Ilumina tudo em volta, com três lanternas girando", "Solta chamas de alma que perseguem e atravessam", "Aplica Chama das Sombras"],
  ["Summons a tiny Lanternkeeper that stays near you", "Lights up the area with three orbiting lanterns", "Releases homing soul flames that pierce", "Inflicts Shadowflame"]),
 ("Corda do Sino Afogado", "Drowned Bell Rope",
  ["Invoca um Sineiro Afogado pequeno", "Martela o sino sobre o alvo: a onda fere em área e derruba os fracos", "O som ecoa uma segunda vez logo depois e confunde"],
  ["Summons a tiny Drowned Bellringer", "Hammers its bell above the target: the wave hits an area and slams weak enemies down", "The toll echoes a second time right after and confuses"]),
 ("Cajado da Geada Muda", "Mute Frost Staff",
  ["Invoca uma Matriarca da Geada pequena", "Salta em arco sobre o alvo e, na queda, abre 5 espinhos de gelo", "Aplica Queimadura de Gelo"],
  ["Summons a tiny Mute Frost Matriarch", "Pounces on the target in an arc and bursts into 5 ice spikes on landing", "Inflicts Frostburn"]),
 ("Cruzeta do Leviatã", "Leviathan's Crossbar",
  ["Invoca um Leviatã de Cordas pequeno", "Nada em ondas em volta do alvo e prende até 3 inimigos em cordas", "As cordas ferem e puxam os presos na direção dele"],
  ["Summons a tiny String Leviathan", "Swims in waves around the target and ties up to 3 enemies with strings", "The strings hurt and pull the bound enemies toward it"]),
 ("Estandarte do Limiar", "Threshold Banner",
  ["Invoca um Cavaleiro do Limiar pequeno que fica na sua frente", "Apara tiros inimigos que chegam perto de você", "Avança e corta num combo de três golpes", "Depois de aparar, o combo dá o dobro de dano"],
  ["Summons a tiny Threshold Knight that stands guard in front of you", "Parries enemy shots that come close to you", "Charges in and cuts with a three-hit combo", "After a parry, the combo deals double damage"]),
 ("Cetro do Espelho Verdadeiro", "True Mirror Scepter",
  ["Invoca uma Rainha Espelho pequena", "Abre dois reflexos em volta do alvo, e os três atiram cacos juntos", "Confunde os inimigos"],
  ["Summons a tiny Mirror Queen", "Opens two reflections around the target, and all three fire shards together", "Confuses enemies"]),
 ("Chaveiro do Véu", "Veil Keyring",
  ["Invoca um Carcereiro do Véu pequeno", "Três chaves giram em volta dele e ferem quem encostar", "A corrente prende o alvo por quase 2 s; os chefes só ficam mais lentos"],
  ["Summons a tiny Veil Jailer", "Three keys orbit it and hurt whatever they touch", "Its chain holds the target for almost 2 s; bosses are only slowed"]),
 ("Tocha das Três Goelas", "Three-Maw Torch",
  ["Invoca uma Hidra de Fuligem pequena", "Cospe três bolas de fogo em leque", "A cada terceiro ataque, as cabeças sopram um cone de fogo e fuligem", "Aplica Fogo do Inferno"],
  ["Summons a tiny Soot Hydra", "Spits three fireballs in a fan", "Every third attack, its heads breathe a cone of fire and soot", "Inflicts Hellfire"]),
 ("Tenaz do Ferreiro Cego", "Blind Smith's Tongs",
  ["Invoca um Ferreiro Cego pequeno que fica perto de você", "Martela e faz uma bigorna em brasa cair do céu sobre o alvo", "A queda fere em área e treme o chão"],
  ["Summons a tiny Blind Smith that stays near you", "Hammers away and drops a red-hot anvil from the sky onto the target", "The impact hits an area and shakes the ground"]),
 ("Bastão da Chaga Dupla", "Twin Wound Rod",
  ["Invoca uma Chaga Bifronte pequena", "As duas metades se separam, cercam o alvo e se fecham sobre ele", "O fechamento aplica Icor e Fogo Amaldiçoado"],
  ["Summons a tiny Two-Faced Wound", "Its two halves split apart, flank the target and snap shut on it", "The snap inflicts Ichor and Cursed Inferno"]),
 ("Cajado de Micélio", "Mycelium Staff",
  ["Invoca uma Rainha Micélia pequena", "Solta esporos lentos que perseguem", "Deixa uma nuvem de esporos em volta do alvo que envenena por 2,5 s"],
  ["Summons a tiny Mycelium Queen", "Releases slow homing spores", "Leaves a spore cloud around the target that poisons for 2.5 s"]),
 ("Pena-Guia do Arauto", "Herald's Guiding Quill",
  ["Invoca um Arauto da Cicatriz pequeno", "Sobe acima do alvo fazendo chover penas", "De tempos em tempos mergulha atravessando tudo"],
  ["Summons a tiny Herald of the Scar", "Climbs above the target raining feathers", "Every so often it dives through everything"]),
 ("Cetro do Sol Negro", "Black Sun Scepter",
  ["Invoca um Eclipse Vivo pequeno que orbita o alvo", "Chama uma coluna de luz negra do céu que queima tudo na linha por meio segundo", "Aplica Fogo do Inferno"],
  ["Summons a tiny Living Eclipse that orbits the target", "Calls down a column of black light that burns everything in line for half a second", "Inflicts Hellfire"]),
 ("Prisma da Serpente", "Serpent Prism",
  ["Invoca uma Serpente de Vidro pequena de seis gomos", "O corpo inteiro corta quem tocar", "A cabeça solta 5 cacos de prisma em leque", "Confunde os inimigos"],
  ["Summons a tiny six-segment Glass Serpent", "Its whole body cuts whatever it touches", "Its head fires 5 prism shards in a fan", "Confuses enemies"]),
 ("Pilar do Colosso", "Colossus Pillar",
  ["Invoca um Colosso Petrificado pequeno", "Soca de longe com punhos de pedra", "A cada três socos, faz o chão tremer debaixo do alvo"],
  ["Summons a tiny Petrified Colossus", "Punches from afar with stone fists", "Every third punch, it shakes the ground beneath the target"]),
 ("Mastro do Almirante", "Admiral's Mast",
  ["Invoca o navio do Almirante Afogado em miniatura", "Dá bordadas de 4 balas de canhão em arco", "Deixa fogo fantasma onde as balas caem por 2 s"],
  ["Summons the Drowned Admiral's ship in miniature", "Fires broadsides of 4 arcing cannonballs", "Leaves ghost fire where the shots land for 2 s"]),
 ("Manivela Primeva", "Primeval Crank",
  ["Invoca uma Engrenagem Primeva pequena", "Gira como serra e mói o alvo encostado", "Recua jogando duas engrenagens que voltam"],
  ["Summons a tiny Primeval Gear", "Spins like a saw and grinds the target up close", "Backs off throwing two gears that come back"]),
 ("Cetro do Horizonte", "Event Horizon Scepter",
  ["Invoca uma Estrela Devoradora pequena", "Vira um poço que puxa os inimigos fracos por 1 s", "Fecha a boca numa mordida enorme"],
  ["Summons a tiny Devouring Star", "Becomes a well that drags weak enemies in for 1 s", "Then snaps its maw shut in a huge bite"]),
 ("Cetro do Olho Verdadeiro", "True Eye Scepter",
  ["Invoca um Senhor da Lua Restaurado pequeno que paira acima de você", "O olho do peito mira, carrega e varre um laser", "Entre os lasers, solta olhos fantasmas que perseguem", "Aplica queimadura de gelo forte"],
  ["Summons a tiny Restored Moon Lord that hovers above you", "Its chest eye aims, charges and sweeps a laser", "Between lasers, it releases homing phantom eyes", "Inflicts severe frost burn"]),
 ("Roca dos Fiandeiros", "Spinners' Distaff",
  ["Invoca os Fiandeiros pequenos", "Os irmãos giram em lados opostos do alvo com um fio esticado entre eles", "O fio corta todo inimigo que cruzar"],
  ["Summons the tiny Spinners", "The siblings circle opposite sides of the target with a thread stretched between them", "The thread cuts every enemy it crosses"]),
 ("Cetro da Sentença", "Sentence Scepter",
  ["Invoca um Juiz Sem Fio pequeno", "Marca o alvo com a sentença; 1 s depois, o martelo bate e um raio cai", "Abaixo de 30% de vida, o raio dá quase o dobro de dano", "Aplica Chama das Sombras"],
  ["Summons a tiny Threadless Judge", "Marks the target with a sentence; 1 s later the gavel falls and lightning strikes", "Below 30% life, the strike deals almost double damage", "Inflicts Shadowflame"]),
 ("Bastidor da Tecelã", "Weaver's Hoop",
  ["Invoca uma Tecelã Sem Rosto pequena", "Tece uma teia entre até 5 inimigos por quase 3 s", "Todos na teia levam dano juntos, mais quanto mais presos, e os fracos ficam lentos"],
  ["Summons a tiny Faceless Weaver", "Weaves a web between up to 5 enemies for almost 3 s", "Everything in the web takes damage together, more the more are caught, and weak enemies slow down"]),
 ("Fuso do Primeiro Fio", "First Thread Spindle",
  ["Invoca o Primeiro Fio em miniatura", "Chicoteia em cadeia, de inimigo em inimigo, até 6 por vez", "Cada elo da cadeia aplica Fogo do Inferno"],
  ["Summons the First Thread in miniature", "Lashes in a chain, enemy to enemy, up to 6 at a time", "Every link of the chain inflicts Hellfire"]),
]
assert len(C) == 28
def esc(t): return t.replace('\\', '\\\\').replace('"', '\\"')
def escrever(caminho, lingua):
    l = ['// Gerado por tools/cajados_textos.py. Não editar à mão.']
    for i, (npt, nen, lpt, len_) in enumerate(C):
        pt = lingua == 'pt'
        tag = '[c/b4e4ff:Cajado do chefe]' if pt else '[c/b4e4ff:Boss staff]'
        de = ('De: ' + CHEFE_PT[i]) if pt else ('From: ' + CHEFE_EN[i])
        linhas = [tag] + (lpt if pt else len_) + ['[c/9a9aa8:' + de + ']']
        l.append(f'CJ{i + 1:02d}: {{')
        l.append(f'\tDisplayName: "{esc(npt if pt else nen)}"')
        l.append('\tTooltip: "' + esc('\\n'.join(linhas)).replace('\\\\n', '\\n') + '"')
        l.append('}')
    open(caminho, 'w', encoding='utf-8').write('\n'.join(l) + '\n')
src = sys.argv[1]
pasta = os.path.join(src, 'Localization', 'Cajados')
os.makedirs(pasta, exist_ok=True)
escrever(os.path.join(pasta, 'pt-BR_Mods.Ruptura.Items.hjson'), 'pt')
escrever(os.path.join(pasta, 'en-US_Mods.Ruptura.Items.hjson'), 'en')
print('ok')
