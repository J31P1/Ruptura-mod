# Monta o catálogo de lotes de sprites dos 7.000 itens: origem x família de classes x categoria.
# Cada lote é um pedido Pro de 32 px (64 variantes, 10 gerações); a meta é aproveitar até 58 por lote.
import csv, math, json
POR_LOTE = 58
ORIGENS = [  # (versão, nome, tema em inglês para o prompt, peso)
 (1, 'Ferromandibula', 'living rusted scrap metal, bolts and jaws, orange rust', 1.0),
 (1, 'Coro de Quartzo', 'singing pink and white quartz crystals, sound waves, musical', 1.0),
 (1, 'Mae das Mares Paradas', 'frozen still tide water, pearl, pale teal, suspended droplets', 1.0),
 (1, 'Pantano de Ferrugem', 'rust swamp, acid green water, corroded iron ore called rustite, scrap', 1.4),
 (1, 'Geodo Uivante', 'howling geode caves, living violet quartz, glass bats, wind gusts', 1.4),
 (1, 'Sonho Afogado', 'drowned dream city of weavers, dreamsilver, upward rain, bells, deep blue', 1.4),
 (2, 'Lanterneira', 'haunted lanterns in darkness, candle flame, black iron, horror', 1.0),
 (2, 'Sineiro Afogado', 'gothic drowned bell ringer, bronze bells, seaweed, gravity inversion', 1.0),
 (2, 'Cavaleiro do Limiar', 'threshold knight, dark steel armor, gate and keys, duelist', 1.0),
 (2, 'Masmorra e Sonho (pre-hardmode tardio)', 'drowned dream city dreamsilver gear, bells and anchor lanterns', 1.2),
 (3, 'Hidra de Fuligem', 'soot hydra, three elements fire ice lightning, black smoke scales', 1.0),
 (3, 'Ferreiro Cego', 'blind giant blacksmith, glowing hot forged steel, anvils, sparks', 1.0),
 (3, 'Cicatriz Celeste', 'cracked sky islands, shattered celestite, starlight shards, low gravity', 1.4),
 (3, 'Forja Sem Sol', 'sunless foundry, molten metal rivers, sunless steel, steam, sentinel machines', 1.4),
 (4, 'Rainha Micelia', 'fungal hive queen, glowing mushrooms, spores, mycelium', 1.0),
 (4, 'Arauto da Cicatriz', 'colossal bird made of cracked sky, rift feathers, void cracks', 1.0),
 (4, 'Eclipse Vivo', 'living eclipse, black sun corona, devoured light, crimson rim', 1.0),
 (4, 'Colosso Petrificado', 'petrified stone colossus, runes, moss, ancient carved stone', 1.0),
 (4, 'Floresta Petrificada', 'petrified forest, stone trees, fossil amber, moving statues', 1.4),
 (5, 'Engrenagem Primeva', 'primeval brass gear heart, clockwork, glowing core', 1.0),
 (5, 'Fiandeiros', 'twin spinners, silk threads, needles and webs, silver and violet', 1.0),
 (5, 'Teceloa Sem Rosto', 'faceless weaver, veil of threads, porcelain mask, cosmic loom', 1.0),
 (5, 'Primeiro Fio', 'the first thread of creation, radiant golden-white thread, divine', 1.0),
 (5, 'Tear Vazio', 'void loom in the high sky, thread platforms, veil thread ore, dark cosmos', 1.4),
]
VERSAO_TOTAL = {1: 800, 2: 1000, 3: 1400, 4: 1800, 5: 2000}
GRUPOS = {  # total, (armas, armaduras, acessórios, cosméticos)
 'Ladino': (1000, (450, 200, 200, 150)), 'Necromante': (1000, (450, 200, 200, 150)),
 'Paladino': (1000, (450, 200, 200, 150)), 'Bruxo': (1000, (450, 200, 200, 150)),
 'Guerreiro': (500, (250, 100, 100, 50)), 'Ioios': (150, (100, 0, 40, 10)),
 'Arqueiro': (500, (250, 100, 100, 50)), 'Mago': (450, (220, 90, 90, 50)),
 'Invocador': (400, (200, 80, 80, 40)), 'Gerais': (1000, None),
}
ARMAS = {
 'Ladino': 'throwing weapons: throwing knives, chakrams, alchemical flasks, javelins, shuriken',
 'Necromante': 'necromancer weapons: bone staves, scythes, bone grimoires with soul flames',
 'Paladino': 'paladin weapons: heavy warhammers, greatswords, tower shields with holy glow',
 'Bruxo': 'warlock weapons: cursed spell tomes, voodoo totems, hex talismans, bone wands',
 'Guerreiro': 'melee weapons: broadswords, spears, axes, flails',
 'Ioios': 'yoyos with strings and counterweights',
 'Arqueiro': 'ranged weapons: bows, crossbows, guns, launchers',
 'Mago': 'magic weapons: magic staves, wands, spell books, orbs',
 'Invocador': 'summoner weapons: summoning staves and whips',
}
GERAIS = [  # categoria, total, prompt
 ('Minerios e materiais', 150, 'crafting materials: ores, bars, gems, monster parts, essences', 16),
 ('Pocoes e consumiveis', 150, 'potions, flasks, food and consumables', 24),
 ('Ferramentas montarias mascotes ganchos', 150, 'tools: pickaxes, drills, grappling hooks, mount summons and pet summon items', 32),
 ('Itens de chefe', 100, 'boss trophies, relics, treasure bags, masks and lore scrolls', 32),
 ('Blocos e moveis (icones)', 450, 'furniture and building block item icons: chairs, tables, lamps, doors, bricks', 24),
]
CAT = ['Armas', 'Armaduras (icones)', 'Acessorios', 'Cosmeticos']
CAT_PROMPT = {
 'Armaduras (icones)': 'armor pieces item icons: helmets, breastplates, greaves',
 'Acessorios': 'accessories: amulets, rings, emblems, charms, wings, boots',
 'Cosmeticos': 'vanity cosmetic items: hats, masks, costumes, dyes',
}
def distrib(total, pesos):
    s = sum(pesos); raw = [total * p / s for p in pesos]; out = [int(r) for r in raw]
    for i in sorted(range(len(raw)), key=lambda i: raw[i] - out[i], reverse=True)[:total - sum(out)]: out[i] += 1
    return out
lotes = []
# itens de classe: cada grupo é dividido pelas versões na proporção dos totais e depois pelas origens da versão
vers = sorted(VERSAO_TOTAL)
classe_total = sum(g[0] for k, g in GRUPOS.items() if k != 'Gerais')
for grupo, (tot, cats) in GRUPOS.items():
    if cats is None: continue
    for ci, cnt in enumerate(cats):
        if cnt == 0: continue
        por_versao = distrib(cnt, [VERSAO_TOTAL[v] for v in vers])
        for v, nv in zip(vers, por_versao):
            orig = [o for o in ORIGENS if o[0] == v]
            for o, n in zip(orig, distrib(nv, [o[3] for o in orig])):
                if n == 0: continue
                cat = CAT[ci]
                base = ARMAS[grupo] if cat == 'Armas' else f"{CAT_PROMPT[cat]} for a {grupo.lower()} class"
                prompt = f"terraria style item icon, {base}, themed: {o[2]}, varied designs, single item centered"
                lotes.append(dict(versao=v, origem=o[1], grupo=grupo, categoria=cat, itens=n, tamanho=32, prompt=prompt))
for cat, tot, pr, tam in GERAIS:
    por_versao = distrib(tot, [VERSAO_TOTAL[v] for v in vers])
    for v, nv in zip(vers, por_versao):
        orig = [o for o in ORIGENS if o[0] == v]
        for o, n in zip(orig, distrib(nv, [o[3] for o in orig])):
            if n: lotes.append(dict(versao=v, origem=o[1], grupo='Gerais', categoria=cat, itens=n, tamanho=tam,
                                    prompt=f"terraria style item icon, {pr}, themed: {o[2]}, varied designs, single item centered"))
# v2: junta por (versão, origem, superfamília) e corta em lotes de até POR_LOTE itens úteis.
# superfamílias: armas das classes novas, armas das classes do jogo base, equipamento (armadura+acessório+cosmético), gerais.
NOVAS = {'Ladino', 'Necromante', 'Paladino', 'Bruxo'}
SUPER_PROMPT = {
 'Armas (classes novas)': 'weapons of four new classes: ' + '; '.join(ARMAS[g] for g in ['Ladino','Necromante','Paladino','Bruxo']),
 'Armas (classes base)': 'weapons: ' + '; '.join(ARMAS[g] for g in ['Guerreiro','Ioios','Arqueiro','Mago','Invocador']),
 'Equipamento': 'armor pieces (helmets, breastplates, greaves), accessories (amulets, rings, emblems, charms, wings, boots) and vanity items',
 'Gerais': 'ores, bars, gems, monster materials, potions, food, pickaxes, grappling hooks, mount and pet summons, boss trophies, treasure bags, furniture and block icons',
}
def superf(l):
    if l['grupo'] == 'Gerais': return 'Gerais'
    if l['categoria'] == 'Armas': return 'Armas (classes novas)' if l['grupo'] in NOVAS else 'Armas (classes base)'
    return 'Equipamento'
TEMA = {o[1]: o[2] for o in ORIGENS}
pedidos = {}
for l in lotes:
    k = (l['versao'], l['origem'], superf(l))
    pedidos.setdefault(k, []).append(l)
# quando as armas de classes novas e base de uma origem cabem num lote só, viram um lote 'Armas'
SUPER_PROMPT['Armas'] = 'weapons of many classes: throwing knives, chakrams, bone staves, scythes, warhammers, cursed tomes, voodoo totems, swords, spears, yoyos, bows, guns, magic staves, summoning whips'
for (v, orig) in {(k[0], k[1]) for k in pedidos}:
    a, b = (v, orig, 'Armas (classes novas)'), (v, orig, 'Armas (classes base)')
    if a in pedidos and b in pedidos and sum(l['itens'] for l in pedidos[a] + pedidos[b]) <= POR_LOTE:
        pedidos[(v, orig, 'Armas')] = pedidos.pop(a) + pedidos.pop(b)
final = []
for (v, orig, sf), ls in pedidos.items():
    n = sum(l['itens'] for l in ls)
    reps = math.ceil(n / POR_LOTE)
    grupos = '+'.join(sorted({l['grupo'] for l in ls}))
    det = '; '.join(f"{l['grupo']}/{l['categoria']}={l['itens']}" for l in ls)
    for r, q in enumerate(distrib(n, [1] * reps)):
        final.append(dict(versao=v, origem=orig, categoria=sf, grupos=grupos, itens=q, tamanho=32, detalhe=det,
                          prompt=f"terraria style item icon, {SUPER_PROMPT[sf]}, themed: {TEMA[orig]}, varied designs, single item centered"))
final.sort(key=lambda l: (l['versao'], l['origem'], l['categoria'], l['grupos']))
for i, l in enumerate(final): l['lote'] = f"L{i+1:03d}"; l['status'] = 'pendente'
campos = ['lote', 'versao', 'origem', 'categoria', 'grupos', 'itens', 'tamanho', 'status', 'detalhe', 'prompt']
with open('/mnt/project-files/ruptura/catalogo/lotes.csv', 'w', newline='') as f:
    w = csv.DictWriter(f, fieldnames=campos, extrasaction='ignore'); w.writeheader(); w.writerows(final)
tot_itens = sum(l['itens'] for l in final)
print('lotes', len(final), 'itens', tot_itens, 'geracoes', len(final) * 10)
for v in vers:
    lv = [l for l in final if l['versao'] == v]
    print('V%d' % v, len(lv), 'lotes', sum(l['itens'] for l in lv), 'itens')
