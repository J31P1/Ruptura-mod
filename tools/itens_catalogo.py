# Gera catalogo/itens.csv: uma linha por item (7.000), com nível e a combinação gatilho+efeito própria.
# Regra: dentro de cada origem nenhuma combinação gatilho+efeito se repete; entre origens o tema muda o efeito.
import csv, random, itertools, collections
R = '/mnt/project-files/ruptura/'
random.seed(7)
GATILHOS = ['ao acertar','ao matar','no critico','a cada 5 golpes','ao tomar dano','ao aparar ou esquivar','segurando para carregar',
 'parado','correndo','no ar','na agua','a noite','com vida baixa','com a barra da classe cheia','perto do alvo','longe do alvo',
 'no primeiro golpe no inimigo','ao trocar de arma','ao usar pocao','ao pular duas vezes','contra chefes','com 3+ inimigos perto',
 'a cada 10 s','ao coletar item','durante chuva ou evento']
EFEITOS = ['ricochete','perfurar','dividir em 3','explosao pequena','corrente eletrica','marcar o alvo','fenda que puxa','parar o tempo na area',
 'inverter gravidade do projetil','apagar a luz','acender a area','eco no compasso','infectar o chao','transformar inimigo fraco',
 'plantar ou colher','construir bloco temporario','orbita protetora','servo temporario','roubo de vida','escudo curto','troca de lugar',
 'lentidao','veneno do tema','queimadura do tema','congelar','empurrao forte','puxao','chuva de estilhacos','clone que repete o golpe',
 'aumento de velocidade','reduz recarga','dano em area no chao','lamina que volta','rastro que fere','marca que explode depois',
 'cura aliados','rouba buff do inimigo','atravessa paredes','bumerangue','tiro carregado extra']
SEM_EFEITO_ATIVO = {'Blocos e moveis (icones)', 'Minerios e materiais', 'Cosmeticos'}
lotes = list(csv.DictReader(open(R + 'catalogo/lotes.csv')))
rows = []; usados = collections.defaultdict(set); n = 0
combos = list(itertools.product(GATILHOS, EFEITOS))
for l in lotes:
    det = [d.split('=') for d in l['detalhe'].split('; ')]
    # o lote pode ter sido cortado em vários: distribui pela proporção
    irmaos = [x for x in lotes if x['origem'] == l['origem'] and x['categoria'] == l['categoria'] and x['versao'] == l['versao']]
    frac = int(l['itens']) / sum(int(x['itens']) for x in irmaos)
    pedacos = []
    for gc, q in det:
        g, c = gc.split('/', 1); pedacos.append((g, c, int(q) * frac))
    alvo = int(l['itens']); base = [int(p[2]) for p in pedacos]
    for i in sorted(range(len(pedacos)), key=lambda i: pedacos[i][2] - base[i], reverse=True)[:alvo - sum(base)]: base[i] += 1
    for (g, c, _), q in zip(pedacos, base):
        for k in range(q):
            n += 1
            r = random.random()
            nivel = 'Assinatura' if r < 0.072 else 'Raro' if r < 0.286 else 'Comum'
            if l['categoria'] == 'Gerais' and nivel == 'Assinatura': nivel = 'Raro'
            gat = efe = ''
            if c not in SEM_EFEITO_ATIVO and not (g == 'Gerais' and c != 'Ferramentas montarias mascotes ganchos' and c != 'Itens de chefe'):
                livres = [cb for cb in combos if cb not in usados[l['origem']]]
                gat, efe = random.choice(livres); usados[l['origem']].add((gat, efe))
            rows.append(dict(item=f'I{n:04d}', lote=l['lote'], versao=l['versao'], origem=l['origem'], grupo=g, categoria=c,
                             nivel=nivel, gatilho=gat, efeito=efe, sinergia='', nome='', status='rascunho'))
# ~200 sinergias: pares de itens raros/assinatura de classes diferentes da mesma versão
cand = [r for r in rows if r['nivel'] != 'Comum' and r['gatilho']]
random.shuffle(cand); s = 0; vistos = set()
for a in cand:
    if s >= 200: break
    if a['item'] in vistos: continue
    b = next((x for x in cand if x['item'] not in vistos and x['item'] != a['item'] and x['versao'] == a['versao'] and x['grupo'] != a['grupo']), None)
    if not b: continue
    s += 1; tag = f'S{s:03d}'
    a['sinergia'] = b['sinergia'] = tag; vistos |= {a['item'], b['item']}
with open(R + 'catalogo/itens.csv', 'w', newline='') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)
c = collections.Counter(r['nivel'] for r in rows)
print(len(rows), dict(c), 'com efeito', sum(1 for r in rows if r['gatilho']), 'sinergias', s)
dup = collections.Counter((r['origem'], r['gatilho'], r['efeito']) for r in rows if r['gatilho'])
print('combos repetidos', sum(1 for v in dup.values() if v > 1))
