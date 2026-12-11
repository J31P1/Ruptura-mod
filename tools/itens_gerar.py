#!/usr/bin/env python3
"""Motor de itens do Ruptura: liga cada item do catálogo a um ícone, dá nome (pt-BR e en-US),
atributos pela fase da progressão e escreve os dados que o código lê.

Entrada: catalogo/itens.csv + catalogo/icones/<lote>.txt (família de cada ícone, vista nas folhas).
Saída:
  src/Ruptura/Content/Gerados/Dados<V>.cs                 tabela de itens (uma linha por item)
  src/Ruptura/Content/Gerados/Icones/<id>.png             ícone recortado e ampliado 2x
  src/Ruptura/Content/Gerados/Icones/<id>_Head.png        capacetes e máscaras: folha de 20 quadros
  src/Ruptura/Content/Gerados/Projeteis/P<nn>.png         projéteis da versão
  src/Ruptura/Localization/Gerados/<lang>_Mods.Ruptura.Items.hjson
  catalogo/itens_v<V>.csv                                 o que saiu, para revisar

Uso: itens_gerar.py 1
"""
import csv, os, re, sys, json, zlib, hashlib, collections
from PIL import Image

R = '/mnt/project-files/ruptura/'
SRC = R + 'src/Ruptura/'
V = int(sys.argv[1]) if len(sys.argv) > 1 else 1

# ---------------------------------------------------------------- tabelas fixas (a ordem vira enum no C#)
ORIGENS = ['Ferromandibula', 'Coro de Quartzo', 'Mae das Mares Paradas', 'Pantano de Ferrugem', 'Geodo Uivante', 'Sonho Afogado',
           'Mariposa da Vela Morta', 'Escaravelho das Areias', 'Senhor da Lua Restaurado',   # só itens feitos à mão (DadosChefes.cs)
           'Cavaleiro do Limiar', 'Lanterneira', 'Masmorra e Sonho (pre-hardmode tardio)', 'Sineiro Afogado',   # V2
           'Matriarca da Geada', 'Leviata de Cordas',   # V2, só itens feitos à mão
           'Hidra de Fuligem', 'Ferreiro Cego', 'Cicatriz Celeste', 'Forja Sem Sol',   # V3
           'Rainha Espelho', 'Carcereiro do Veu',   # V3, só itens feitos à mão
           'Rainha Micelia',   # V4 (o chefe chegou na V3)
           'Arauto da Cicatriz', 'Eclipse Vivo', 'Colosso Petrificado', 'Floresta Petrificada',   # V4
           'Chaga Bifronte', 'Serpente de Vidro', 'Almirante Afogado',   # V4, só itens feitos à mão
           'Engrenagem Primeva', 'Fiandeiros', 'Tear Vazio', 'Teceloa Sem Rosto', 'Primeiro Fio']   # V5
ESTAGIO = {'Ferromandibula': 1, 'Pantano de Ferrugem': 1, 'Coro de Quartzo': 2, 'Geodo Uivante': 2,
           'Mae das Mares Paradas': 3, 'Sonho Afogado': 3,
           'Lanterneira': 4, 'Masmorra e Sonho (pre-hardmode tardio)': 4, 'Sineiro Afogado': 4, 'Cavaleiro do Limiar': 5,
           'Cicatriz Celeste': 6, 'Hidra de Fuligem': 6, 'Forja Sem Sol': 7, 'Ferreiro Cego': 7,
           'Rainha Micelia': 8, 'Arauto da Cicatriz': 8, 'Eclipse Vivo': 8, 'Floresta Petrificada': 8, 'Colosso Petrificado': 9,
           'Engrenagem Primeva': 10, 'Fiandeiros': 13, 'Tear Vazio': 13, 'Teceloa Sem Rosto': 14, 'Primeiro Fio': 15}
GRUPOS = ['Ladino', 'Necromante', 'Paladino', 'Bruxo', 'Guerreiro', 'Ioios', 'Arqueiro', 'Mago', 'Invocador', 'Gerais']
TIPOS = ['Arma', 'Capacete', 'Peitoral', 'Grevas', 'Acessorio', 'Cosmetico', 'Mascara', 'Minerio', 'Barra', 'Material',
         'Pocao', 'Comida', 'Picareta', 'Machado', 'Martelo', 'Broca', 'Gancho', 'Mascote', 'Varinha', 'Lore',
         'Bolsa', 'Trofeu', 'Reliquia', 'Invocacao', 'Bloco', 'Movel']
ADIADOS = {'Bolsa', 'Trofeu', 'Reliquia', 'Invocacao', 'Bloco', 'Movel'}   # entram com móveis e chefes
FAMILIAS = ['nenhuma', 'faca', 'shuriken', 'chakram', 'frasco', 'lanca_arremesso', 'foice_arremesso', 'espada', 'espada_pesada',
            'machado', 'martelo', 'mangual', 'lanca', 'foice', 'escudo', 'ioio', 'arco', 'arma_fogo', 'cajado_magico', 'tomo_magico',
            'orbe', 'instrumento', 'cajado_osso', 'grimorio_osso', 'tomo_maldito', 'totem', 'talisma', 'cajado_invocacao', 'chicote',
            'amuleto', 'anel', 'emblema', 'botas', 'asas', 'escudo_acc', 'berloque', 'capa', 'cosmetico']
GATILHOS = ['ao acertar', 'ao matar', 'no critico', 'a cada 5 golpes', 'ao tomar dano', 'ao aparar ou esquivar', 'segurando para carregar',
            'parado', 'correndo', 'no ar', 'na agua', 'a noite', 'com vida baixa', 'com a barra da classe cheia', 'perto do alvo', 'longe do alvo',
            'no primeiro golpe no inimigo', 'ao trocar de arma', 'ao usar pocao', 'ao pular duas vezes', 'contra chefes', 'com 3+ inimigos perto',
            'a cada 10 s', 'ao coletar item', 'durante chuva ou evento']
EFEITOS = ['ricochete', 'perfurar', 'dividir em 3', 'explosao pequena', 'corrente eletrica', 'marcar o alvo', 'fenda que puxa', 'parar o tempo na area',
           'inverter gravidade do projetil', 'apagar a luz', 'acender a area', 'eco no compasso', 'infectar o chao', 'transformar inimigo fraco',
           'plantar ou colher', 'construir bloco temporario', 'orbita protetora', 'servo temporario', 'roubo de vida', 'escudo curto', 'troca de lugar',
           'lentidao', 'veneno do tema', 'queimadura do tema', 'congelar', 'empurrao forte', 'puxao', 'chuva de estilhacos', 'clone que repete o golpe',
           'aumento de velocidade', 'reduz recarga', 'dano em area no chao', 'lamina que volta', 'rastro que fere', 'marca que explode depois',
           'cura aliados', 'rouba buff do inimigo', 'atravessa paredes', 'bumerangue', 'tiro carregado extra']

# famílias de arma que cada grupo usa (a primeira lista é a preferida; a segunda serve se faltar ícone)
ARMAS_GRUPO = {
    'Ladino': (['faca', 'shuriken', 'chakram', 'frasco', 'lanca_arremesso', 'foice_arremesso'], ['mangual', 'lanca']),
    'Necromante': (['foice', 'cajado_osso', 'grimorio_osso'], ['foice_arremesso', 'cajado_magico', 'tomo_maldito', 'cajado_invocacao']),
    'Paladino': (['martelo', 'espada_pesada', 'escudo'], ['machado', 'espada', 'mangual']),
    'Bruxo': (['tomo_maldito', 'totem', 'talisma'], ['cajado_magico', 'orbe', 'cajado_osso', 'cajado_invocacao', 'tomo_magico']),
    'Guerreiro': (['espada', 'lanca', 'machado', 'mangual'], ['espada_pesada', 'martelo', 'foice']),
    'Ioios': (['ioio'], ['chakram', 'orbe']),
    'Arqueiro': (['arco', 'arma_fogo'], []),
    'Mago': (['cajado_magico', 'tomo_magico', 'orbe', 'instrumento'], ['cajado_invocacao', 'talisma', 'cajado_osso']),
    'Invocador': (['cajado_invocacao', 'chicote'], ['cajado_magico', 'instrumento', 'orbe']),
}
# família padrão (comportamento) quando o ícone é de outra família
ARMA_PADRAO = {'Ladino': 'faca', 'Necromante': 'cajado_osso', 'Paladino': 'martelo', 'Bruxo': 'tomo_maldito', 'Guerreiro': 'espada',
               'Ioios': 'ioio', 'Arqueiro': 'arco', 'Mago': 'cajado_magico', 'Invocador': 'cajado_invocacao'}
ACESSORIOS = ['amuleto', 'anel', 'emblema', 'botas', 'asas', 'escudo_acc', 'berloque']
COSMETICOS = ['capa', 'mascara', 'cosmetico']
GERAIS = {  # categoria -> tipos possíveis (tipo do item = família do ícone)
    'Minerios e materiais': ['minerio', 'barra', 'material'],
    'Pocoes e consumiveis': ['pocao', 'comida'],
    'Ferramentas montarias mascotes ganchos': ['picareta', 'mascote', 'gancho', 'machado_ferr', 'varinha', 'martelo_ferr', 'broca'],
    'Itens de chefe': ['mascara', 'lore', 'bolsa', 'trofeu', 'reliquia', 'invocacao'],
    'Blocos e moveis (icones)': ['bloco', 'movel'],
}
TIPO_DE_GERAL = {'minerio': 'Minerio', 'barra': 'Barra', 'material': 'Material', 'pocao': 'Pocao', 'comida': 'Comida', 'picareta': 'Picareta',
                 'machado_ferr': 'Machado', 'martelo_ferr': 'Martelo', 'broca': 'Broca', 'gancho': 'Gancho', 'mascote': 'Mascote',
                 'varinha': 'Varinha', 'mascara': 'Mascara', 'lore': 'Lore', 'bolsa': 'Bolsa', 'trofeu': 'Trofeu', 'reliquia': 'Reliquia',
                 'invocacao': 'Invocacao', 'bloco': 'Bloco', 'movel': 'Movel'}

# ---------------------------------------------------------------- atributos
#            dano  uso  kb   vel   custo(mana ou vida)
FAM_ARMA = {
    'faca': (0.80, 15, 2.0, 12, 0), 'shuriken': (0.70, 13, 1.5, 13, 0), 'chakram': (1.00, 20, 4.0, 11, 0),
    'frasco': (1.30, 28, 3.0, 9, 0), 'lanca_arremesso': (1.25, 26, 5.0, 13, 0), 'foice_arremesso': (1.10, 22, 4.0, 11, 0),
    'espada': (1.10, 22, 5.0, 0, 0), 'espada_pesada': (1.50, 32, 7.0, 0, 0), 'machado': (1.35, 28, 6.5, 0, 0),
    'martelo': (1.60, 36, 8.0, 0, 0), 'mangual': (1.30, 34, 7.0, 12, 0), 'lanca': (1.15, 24, 5.0, 0, 0),
    'foice': (1.30, 28, 5.5, 0, 0), 'escudo': (1.00, 24, 9.0, 0, 0), 'ioio': (0.90, 25, 3.0, 16, 0),
    'arco': (0.90, 24, 2.0, 9, 0), 'arma_fogo': (0.85, 22, 2.0, 10, 0), 'cajado_magico': (1.00, 26, 3.0, 10, 6),
    'tomo_magico': (0.80, 18, 2.0, 11, 5), 'orbe': (1.20, 32, 4.0, 8, 9), 'instrumento': (0.90, 22, 3.0, 10, 6),
    'cajado_osso': (0.95, 26, 3.0, 9, 0), 'grimorio_osso': (0.80, 20, 2.0, 10, 0), 'tomo_maldito': (1.05, 24, 3.0, 10, 4),
    'totem': (1.25, 34, 4.0, 7, 7), 'talisma': (0.90, 20, 3.0, 11, 3), 'cajado_invocacao': (0.85, 30, 3.0, 10, 10),
    'chicote': (0.90, 30, 2.0, 4, 0),
}
DPS = {1: 34, 2: 44, 3: 54, 4: 64, 5: 74, 6: 108, 7: 138, 8: 172, 9: 208, 10: 260, 11: 330, 12: 420, 13: 820, 14: 1000, 15: 1250}   # dano por segundo de referência em cada fase
DPS_FAM = {'faca': 1.0, 'shuriken': 0.9, 'chakram': 1.0, 'frasco': 1.1, 'lanca_arremesso': 1.05, 'foice_arremesso': 1.0,
           'espada': 1.05, 'espada_pesada': 1.1, 'machado': 1.05, 'martelo': 1.1, 'mangual': 1.0, 'lanca': 1.0, 'foice': 1.05,
           'escudo': 0.9, 'ioio': 0.9, 'arco': 0.7, 'arma_fogo': 0.65, 'cajado_magico': 0.95, 'tomo_magico': 0.9, 'orbe': 1.0,
           'instrumento': 0.9, 'cajado_osso': 0.95, 'grimorio_osso': 0.9, 'tomo_maldito': 1.05, 'totem': 1.1, 'talisma': 1.0,
           'cajado_invocacao': 1.0, 'chicote': 0.75}
NIVEL_MULT = {'Comum': 1.0, 'Raro': 1.12, 'Assinatura': 1.25}
RARIDADE = {1: 1, 2: 2, 3: 3, 4: 3, 5: 3, 6: 4, 7: 5, 8: 7, 9: 8, 10: 8, 11: 9, 12: 10, 13: 10, 14: 10, 15: 11}
VALOR = {1: 3000, 2: 6000, 3: 12000, 4: 18000, 5: 24000, 6: 40000, 7: 60000, 8: 80000, 9: 100000, 10: 120000, 11: 160000, 12: 220000, 13: 300000, 14: 400000, 15: 500000}   # em cobre


def h(*a):
    return int(hashlib.md5('|'.join(map(str, a)).encode()).hexdigest()[:8], 16)


# ---------------------------------------------------------------- nomes
F, M, FP, MP = 'f', 'm', 'fp', 'mp'
NOMES = {  # família -> [(pt, gênero, en)]
    'faca': [('Faca', F, 'Knife'), ('Adaga', F, 'Dagger'), ('Punhal', M, 'Dirk'), ('Lâmina', F, 'Blade'), ('Estilete', M, 'Stiletto')],
    'shuriken': [('Estrela de Arremesso', F, 'Throwing Star'), ('Shuriken', F, 'Shuriken'), ('Cravo de Arremesso', M, 'Throwing Spike')],
    'chakram': [('Chakram', M, 'Chakram'), ('Disco', M, 'Disc'), ('Aro', M, 'Hoop'), ('Serra', F, 'Saw')],
    'frasco': [('Frasco', M, 'Flask'), ('Ampola', F, 'Vial'), ('Garrafa', F, 'Bottle')],
    'lanca_arremesso': [('Dardo', M, 'Dart'), ('Azagaia', F, 'Javelin'), ('Pilo', M, 'Pilum')],
    'foice_arremesso': [('Foicinha', F, 'Sickle'), ('Gadanho', M, 'Hookblade')],
    'espada': [('Espada', F, 'Sword'), ('Sabre', M, 'Saber'), ('Gládio', M, 'Gladius'), ('Cutelo', M, 'Cleaver'), ('Rapieira', F, 'Rapier')],
    'espada_pesada': [('Montante', M, 'Greatsword'), ('Espadão', M, 'Claymore'), ('Lâmina Pesada', F, 'Heavy Blade'), ('Talhador', M, 'Hewer')],
    'machado': [('Machado', M, 'Axe'), ('Machadinha', F, 'Hatchet'), ('Alabarda', F, 'Halberd'), ('Bardiche', M, 'Bardiche')],
    'martelo': [('Martelo', M, 'Hammer'), ('Malho', M, 'Maul'), ('Marreta', F, 'Sledge'), ('Clava', F, 'Club')],
    'mangual': [('Mangual', M, 'Flail'), ('Maça de Corrente', F, 'Chain Mace'), ('Estrela da Manhã', F, 'Morning Star')],
    'lanca': [('Lança', F, 'Spear'), ('Tridente', M, 'Trident'), ('Pique', M, 'Pike'), ('Glaive', F, 'Glaive')],
    'foice': [('Foice', F, 'Scythe'), ('Gadanha', F, 'Reaper'), ('Ceifadora', F, 'Harvester')],
    'escudo': [('Escudo', M, 'Shield'), ('Broquel', M, 'Buckler'), ('Pavês', M, 'Pavise')],
    'ioio': [('Ioiô', M, 'Yoyo'), ('Pião', M, 'Spinner'), ('Carretel', M, 'Reel')],
    'arco': [('Arco', M, 'Bow'), ('Besta', F, 'Crossbow'), ('Arco Longo', M, 'Longbow')],
    'arma_fogo': [('Bacamarte', M, 'Blunderbuss'), ('Pistola', F, 'Pistol'), ('Mosquete', M, 'Musket'), ('Canhão de Mão', M, 'Hand Cannon')],
    'cajado_magico': [('Cajado', M, 'Staff'), ('Varinha', F, 'Wand'), ('Cetro', M, 'Scepter'), ('Vara', F, 'Rod')],
    'tomo_magico': [('Tomo', M, 'Tome'), ('Livro de Feitiços', M, 'Spellbook'), ('Pergaminho', M, 'Scroll')],
    'orbe': [('Orbe', M, 'Orb'), ('Esfera', F, 'Sphere'), ('Globo', M, 'Globe')],
    'instrumento': [('Lira', F, 'Lyre'), ('Harpa', F, 'Harp'), ('Flauta', F, 'Flute')],
    'cajado_osso': [('Cajado de Osso', M, 'Bone Staff'), ('Báculo', M, 'Crozier'), ('Vara Sepulcral', F, 'Grave Rod')],
    'grimorio_osso': [('Grimório', M, 'Grimoire'), ('Códice', M, 'Codex'), ('Necronomicon', M, 'Necronomicon')],
    'tomo_maldito': [('Tomo Maldito', M, 'Cursed Tome'), ('Livro Proibido', M, 'Forbidden Book'), ('Pacto Escrito', M, 'Written Pact')],
    'totem': [('Totem', M, 'Totem'), ('Boneco', M, 'Effigy'), ('Fetiche', M, 'Fetish')],
    'talisma': [('Talismã', M, 'Talisman'), ('Sigilo', M, 'Sigil'), ('Pingente Maldito', M, 'Hex Pendant')],
    'cajado_invocacao': [('Cajado de Invocação', M, 'Summoning Staff'), ('Batuta', F, 'Baton'), ('Cetro de Chamado', M, 'Calling Scepter')],
    'chicote': [('Chicote', M, 'Whip'), ('Açoite', M, 'Lash'), ('Relho', M, 'Quirt')],
    'amuleto': [('Amuleto', M, 'Amulet'), ('Colar', M, 'Necklace'), ('Pingente', M, 'Pendant')],
    'anel': [('Anel', M, 'Ring'), ('Aliança', F, 'Band'), ('Sinete', M, 'Signet')],
    'emblema': [('Emblema', M, 'Emblem'), ('Insígnia', F, 'Insignia'), ('Brasão', M, 'Crest')],
    'botas': [('Botas', FP, 'Boots'), ('Sandálias', FP, 'Sandals'), ('Passos', MP, 'Treads')],
    'asas': [('Asinhas', FP, 'Winglets'), ('Plumas', FP, 'Plumes'), ('Penas', FP, 'Feathers')],
    'escudo_acc': [('Égide', F, 'Aegis'), ('Escudete', M, 'Targe'), ('Rodela', F, 'Roundel')],
    'berloque': [('Berloque', M, 'Trinket'), ('Relicário', M, 'Locket'), ('Bugiganga', F, 'Gadget'), ('Engenhoca', F, 'Contraption'), ('Lembrança', F, 'Keepsake')],
    'capa': [('Capa', F, 'Cape'), ('Manto', M, 'Cloak'), ('Xale', M, 'Shawl')],
    'mascara': [('Máscara', F, 'Mask'), ('Disfarce', M, 'Disguise'), ('Rosto', M, 'Visage')],
    'cosmetico': [('Adorno', M, 'Ornament'), ('Enfeite', M, 'Bauble'), ('Penduricalho', M, 'Dangle')],
}
NOMES_ARMADURA = {  # (peça, estilo) -> nomes
    ('Capacete', 'pesado'): [('Elmo', M, 'Helm'), ('Capacete', M, 'Helmet'), ('Viseira', F, 'Visor')],
    ('Capacete', 'leve'): [('Capuz', M, 'Hood'), ('Máscara', F, 'Mask'), ('Bandana', F, 'Bandana')],
    ('Capacete', 'arcano'): [('Chapéu', M, 'Hat'), ('Tiara', F, 'Circlet'), ('Coroa', F, 'Crown')],
    ('Peitoral', 'pesado'): [('Peitoral', M, 'Breastplate'), ('Couraça', F, 'Cuirass'), ('Cota', F, 'Mail')],
    ('Peitoral', 'leve'): [('Colete', M, 'Vest'), ('Jaqueta', F, 'Jacket'), ('Gibão', M, 'Doublet')],
    ('Peitoral', 'arcano'): [('Túnica', F, 'Tunic'), ('Manto', M, 'Mantle'), ('Veste', F, 'Vestment')],
    ('Grevas', 'pesado'): [('Grevas', FP, 'Greaves'), ('Perneiras', FP, 'Legplates'), ('Coxotes', MP, 'Cuisses')],
    ('Grevas', 'leve'): [('Calças', FP, 'Pants'), ('Botas', FP, 'Boots'), ('Polainas', FP, 'Gaiters')],
    ('Grevas', 'arcano'): [('Saia', F, 'Skirt'), ('Calças', FP, 'Trousers'), ('Sandálias', FP, 'Sandals')],
}
ESTILO_ARMADURA = {'Ladino': 'leve', 'Necromante': 'arcano', 'Paladino': 'pesado', 'Bruxo': 'arcano', 'Guerreiro': 'pesado',
                   'Ioios': 'leve', 'Arqueiro': 'leve', 'Mago': 'arcano', 'Invocador': 'arcano'}
# descritores de cada origem: (masc, fem, inglês). fem None = invariável.
DESC = {
    'Ferromandibula': [('Enferrujado', 'Enferrujada', 'Rusted'), ('da Mandíbula', None, 'Jawbone'), ('de Sucata', None, 'Scrap'),
                       ('Rangente', None, 'Grinding'), ('Dentado', 'Dentada', 'Toothed'), ('Ferroso', 'Ferrosa', 'Ferrous'),
                       ('da Carcaça', None, 'Carcass'), ('Mordaz', None, 'Biting'), ('Rebitado', 'Rebitada', 'Riveted'),
                       ('da Fera de Ferro', None, 'Iron Beast'), ('Mastigado', 'Mastigada', 'Chewed'), ('de Parafuso', None, 'Bolted')],
    'Pantano de Ferrugem': [('Corroído', 'Corroída', 'Corroded'), ('do Pântano', None, 'Swamp'), ('Ácido', 'Ácida', 'Acidic'),
                            ('de Ferrugita', None, 'Rustite'), ('Lodoso', 'Lodosa', 'Sludgy'), ('Oxidado', 'Oxidada', 'Oxidized'),
                            ('do Charco', None, 'Bog'), ('de Verdete', None, 'Verdigris'), ('Pútrido', 'Pútrida', 'Putrid'),
                            ('do Lodo', None, 'Mire'), ('Encharcado', 'Encharcada', 'Soaked'), ('da Névoa Verde', None, 'Greenmist')],
    'Coro de Quartzo': [('Cantante', None, 'Singing'), ('Ressonante', None, 'Resonant'), ('do Coro', None, 'Choir'),
                        ('Afinado', 'Afinada', 'Tuned'), ('Harmônico', 'Harmônica', 'Harmonic'), ('de Quartzo', None, 'Quartz'),
                        ('do Compasso', None, 'Tempo'), ('Melódico', 'Melódica', 'Melodic'), ('Sonoro', 'Sonora', 'Sonorous'),
                        ('Rosado', 'Rosada', 'Rosy'), ('do Refrão', None, 'Refrain'), ('Vibrante', None, 'Vibrant')],
    'Geodo Uivante': [('Uivante', None, 'Howling'), ('do Geodo', None, 'Geode'), ('de Quartzo Vivo', None, 'Livequartz'),
                      ('Ventoso', 'Ventosa', 'Gusty'), ('de Ametista', None, 'Amethyst'), ('Cristalino', 'Cristalina', 'Crystalline'),
                      ('da Caverna', None, 'Cavern'), ('Vítreo', 'Vítrea', 'Vitreous'), ('do Vendaval', None, 'Gale'),
                      ('Facetado', 'Facetada', 'Faceted'), ('Sibilante', None, 'Whistling'), ('do Eco', None, 'Echo')],
    'Mae das Mares Paradas': [('da Maré Parada', None, 'Stilltide'), ('Gélido', 'Gélida', 'Frigid'), ('Perolado', 'Perolada', 'Pearled'),
                              ('Imóvel', None, 'Unmoving'), ('da Mãe', None, "Mother's"), ('Suspenso', 'Suspensa', 'Suspended'),
                              ('Salino', 'Salina', 'Saline'), ('da Calmaria', None, 'Becalmed'), ('Abissal', None, 'Abyssal'),
                              ('Congelado', 'Congelada', 'Frozen'), ('da Gota Parada', None, 'Stilldrop'), ('Sereno', 'Serena', 'Serene')],
    'Sonho Afogado': [('Onírico', 'Onírica', 'Dreaming'), ('Afogado', 'Afogada', 'Drowned'), ('de Prata Onírica', None, 'Dreamsilver'),
                      ('do Sino', None, 'Bell'), ('Submerso', 'Submersa', 'Sunken'), ('dos Tecelões', None, "Weavers'"),
                      ('Sonâmbulo', 'Sonâmbula', 'Sleepwalker'), ('da Chuva Ascendente', None, 'Risingrain'), ('Profundo', 'Profunda', 'Deep'),
                      ('da Âncora', None, 'Anchor'), ('Adormecido', 'Adormecida', 'Slumbering'), ('da Lanterna', None, 'Lantern')],
    'Cavaleiro do Limiar': [('do Limiar', None, 'Threshold'), ('Juramentado', 'Juramentada', 'Sworn'), ('da Chave', None, 'Key'),
                            ('Cavaleiresco', 'Cavaleiresca', 'Knightly'), ('da Porta Fechada', None, 'Shut Door'), ('Dourado', 'Dourada', 'Gilded'),
                            ('do Duelo', None, 'Duel'), ('Leal', None, 'Loyal'), ('da Fechadura', None, 'Lock'),
                            ('Vigilante', None, 'Vigilant'), ('da Vigília', None, 'Vigil'), ('Aparador', 'Aparadora', 'Parrying')],
    'Lanterneira': [('da Lanterna', None, 'Lantern'), ('Fantasmagórico', 'Fantasmagórica', 'Ghostly'), ('de Pavio', None, 'Wick'),
                    ('Sombrio', 'Sombria', 'Shadowed'), ('da Chama Fria', None, 'Coldflame'), ('Bruxuleante', None, 'Flickering'),
                    ('do Breu', None, 'Pitch'), ('Esfumaçado', 'Esfumaçada', 'Smoky'), ('da Cripta', None, 'Crypt'),
                    ('Assombrado', 'Assombrada', 'Haunted'), ('de Cera Negra', None, 'Blackwax'), ('Errante', None, 'Wandering')],
    'Masmorra e Sonho (pre-hardmode tardio)': [('da Masmorra', None, 'Dungeon'), ('Onírico', 'Onírica', 'Dreamt'), ('Encharcado', 'Encharcada', 'Waterlogged'),
                    ('da Maré Baixa', None, 'Lowtide'), ('Ancorado', 'Ancorada', 'Anchored'), ('Salobro', 'Salobra', 'Brackish'),
                    ('do Abismo Raso', None, 'Shallows'), ('Coralino', 'Coralina', 'Coral'), ('da Correnteza', None, 'Current'),
                    ('Musgoso', 'Musgosa', 'Mossy'), ('das Profundezas', None, 'Depths'), ('Sonolento', 'Sonolenta', 'Drowsy')],
    'Sineiro Afogado': [('do Sineiro', None, "Bellringer's"), ('Badalante', None, 'Tolling'), ('de Bronze Afogado', None, 'Drownbronze'),
                        ('Ecoante', None, 'Echoing'), ('do Campanário', None, 'Belfry'), ('Enlodado', 'Enlodada', 'Silted'),
                        ('do Dobre', None, 'Knell'), ('Retumbante', None, 'Booming'), ('de Alga', None, 'Kelp'),
                        ('Submerso', 'Submersa', 'Submerged'), ('da Torre Afundada', None, 'Sunken Tower'), ('Ressoante', None, 'Ringing')],
    'Cicatriz Celeste': [('da Cicatriz', None, 'Scar'), ('de Celestita', None, 'Celestite'), ('Estelar', None, 'Stellar'),
                         ('Partido', 'Partida', 'Sundered'), ('do Céu Rachado', None, 'Cracked Sky'), ('Flutuante', None, 'Floating'),
                         ('Leve', None, 'Weightless'), ('da Fenda', None, 'Rift'), ('Estilhaçado', 'Estilhaçada', 'Shattered'),
                         ('do Firmamento', None, 'Firmament'), ('Celeste', None, 'Celestial'), ('da Ilha Partida', None, 'Broken Isle')],
    'Hidra de Fuligem': [('de Fuligem', None, 'Soot'), ('da Hidra', None, 'Hydra'), ('Tricéfalo', 'Tricéfala', 'Three-Headed'),
                         ('Fumegante', None, 'Smoldering'), ('de Escama Negra', None, 'Blackscale'), ('Tempestuoso', 'Tempestuosa', 'Stormy'),
                         ('da Brasa Fria', None, 'Coldember'), ('Fulminante', None, 'Thundering'), ('de Fumaça', None, 'Smoke'),
                         ('Trovejante', None, 'Stormcall'), ('do Hálito Triplo', None, 'Triple Breath'), ('Chamuscado', 'Chamuscada', 'Scorched')],
    'Ferreiro Cego': [('do Ferreiro', None, "Smith's"), ('Forjado às Cegas', 'Forjada às Cegas', 'Blindforged'), ('Incandescente', None, 'Incandescent'),
                      ('da Bigorna', None, 'Anvil'), ('Temperado', 'Temperada', 'Tempered'), ('de Faísca', None, 'Spark'),
                      ('Martelado', 'Martelada', 'Hammered'), ('Rubro', 'Rubra', 'Redhot'), ('do Fole', None, 'Bellows'),
                      ('Malhado', 'Malhada', 'Wrought'), ('da Fornalha', None, 'Furnace'), ('em Brasa', None, 'Glowing')],
    'Forja Sem Sol': [('Sem Sol', None, 'Sunless'), ('de Aço Sem Sol', None, 'Sunless Steel'), ('Fundido', 'Fundida', 'Molten'),
                      ('da Forja', None, 'Forge'), ('a Vapor', None, 'Steam'), ('da Sentinela', None, 'Sentinel'),
                      ('de Escória', None, 'Slag'), ('Caldeado', 'Caldeada', 'Welded'), ('da Esteira', None, 'Conveyor'),
                      ('do Cadinho', None, 'Crucible'), ('Fuliginoso', 'Fuliginosa', 'Sooty'), ('da Fundição', None, 'Foundry')],
    'Rainha Micelia': [('Micelial', None, 'Mycelial'), ('da Rainha Micélia', None, "Mycelia Queen's"), ('de Esporos', None, 'Spore'),
                       ('Fúngico', 'Fúngica', 'Fungal'), ('Luminescente', None, 'Glowing'), ('da Colmeia Fúngica', None, 'Fungal Hive'),
                       ('Bolorento', 'Bolorenta', 'Moldy'), ('de Hifas', None, 'Hyphae'), ('Germinado', 'Germinada', 'Sprouted'),
                       ('do Chapéu Azul', None, 'Bluecap'), ('Enraizado', 'Enraizada', 'Rooted'), ('Esporulado', 'Esporulada', 'Sporing')],
    'Arauto da Cicatriz': [('do Arauto', None, "Herald's"), ('de Pena de Fenda', None, 'Riftfeather'), ('Profético', 'Profética', 'Prophetic'),
                           ('do Céu Trincado', None, 'Fractured Sky'), ('Rasgado', 'Rasgada', 'Torn'), ('do Vazio', None, 'Void'),
                           ('Alado', 'Alada', 'Winged'), ('da Envergadura', None, 'Wingspan'), ('Trincado', 'Trincada', 'Cracked'),
                           ('do Presságio', None, 'Omen'), ('Planante', None, 'Gliding'), ('de Bico Partido', None, 'Splitbeak')],
    'Eclipse Vivo': [('do Eclipse', None, 'Eclipse'), ('da Coroa Solar', None, 'Corona'), ('Eclipsado', 'Eclipsada', 'Eclipsed'),
                     ('de Sol Negro', None, 'Black Sun'), ('Umbroso', 'Umbrosa', 'Umbral'), ('da Penumbra', None, 'Penumbra'),
                     ('Ofuscante', None, 'Blinding'), ('da Totalidade', None, 'Totality'), ('de Crepúsculo', None, 'Twilight'),
                     ('do Meio-Dia Escuro', None, 'Dark Noon'), ('do Sol Parado', None, 'Stillsun'), ('Sombreado', 'Sombreada', 'Shaded')],
    'Colosso Petrificado': [('do Colosso', None, "Colossus'"), ('Petrificado', 'Petrificada', 'Petrified'), ('Rúnico', 'Rúnica', 'Runic'),
                            ('de Pedra Antiga', None, 'Ancient Stone'), ('Entalhado', 'Entalhada', 'Carved'), ('Monolítico', 'Monolítica', 'Monolithic'),
                            ('de Âmbar Velho', None, 'Old Amber'), ('Titânico', 'Titânica', 'Titanic'), ('do Monólito', None, 'Monolith'),
                            ('Ancestral', None, 'Ancestral'), ('de Granito Vivo', None, 'Living Granite'), ('do Passo Pesado', None, 'Heavystep')],
    'Floresta Petrificada': [('da Floresta Petrificada', None, 'Petrified Forest'), ('de Madeira-Pedra', None, 'Stonewood'),
                             ('Fossilizado', 'Fossilizada', 'Fossilized'), ('de Âmbar', None, 'Amber'), ('Resinoso', 'Resinosa', 'Resinous'),
                             ('do Bosque Imóvel', None, 'Still Grove'), ('Lenhoso', 'Lenhosa', 'Woody'), ('de Seiva Dura', None, 'Hardsap'),
                             ('Calcificado', 'Calcificada', 'Calcified'), ('da Copa de Pedra', None, 'Stone Canopy'), ('Silvestre', None, 'Sylvan'),
                             ('de Raiz Antiga', None, 'Oldroot')],
    'Engrenagem Primeva': [('da Engrenagem', None, 'Gearwork'), ('de Latão Primevo', None, 'Primeval Brass'), ('Mecânico', 'Mecânica', 'Clockwork'),
                           ('do Núcleo', None, 'Core'), ('de Corda', None, 'Windup'), ('Sincronizado', 'Sincronizada', 'Synchronized'),
                           ('do Pêndulo', None, 'Pendulum'), ('Primevo', 'Primeva', 'Primeval'), ('de Mola Mestra', None, 'Mainspring'),
                           ('Giratório', 'Giratória', 'Rotary'), ('do Relojoeiro', None, "Clockmaker's"), ('do Primeiro Giro', None, 'First Turn')],
    'Fiandeiros': [('dos Fiandeiros', None, "Spinners'"), ('de Seda Viva', None, 'Living Silk'), ('Fiado', 'Fiada', 'Spun'),
                   ('de Agulha', None, 'Needle'), ('Gêmeo', 'Gêmea', 'Twin'), ('de Teia Prateada', None, 'Silverweb'),
                   ('Violeta', None, 'Violet'), ('do Fuso', None, 'Spindle'), ('Trançado', 'Trançada', 'Braided'),
                   ('da Roca', None, 'Distaff'), ('Entrelaçado', 'Entrelaçada', 'Interwoven'), ('de Fio Duplo', None, 'Doublethread')],
    'Tear Vazio': [('do Tear Vazio', None, 'Void Loom'), ('de Fio do Véu', None, 'Veilthread'), ('Cósmico', 'Cósmica', 'Cosmic'),
                   ('do Vácuo', None, 'Vacuum'), ('Suspenso', 'Suspensa', 'Suspended'), ('de Trama Escura', None, 'Darkweave'),
                   ('Sideral', None, 'Sidereal'), ('da Urdidura', None, 'Warp'), ('Desfiado', 'Desfiada', 'Unraveled'),
                   ('do Céu Alto', None, 'High Sky'), ('Tecido', 'Tecida', 'Woven'), ('de Lançadeira', None, 'Shuttle')],
    'Teceloa Sem Rosto': [('da Tecelã', None, "Weaver's"), ('da Sem Rosto', None, 'Faceless'), ('de Porcelana', None, 'Porcelain'),
                          ('do Véu de Fios', None, 'Threadveil'), ('Velado', 'Velada', 'Veiled'), ('de Máscara Branca', None, 'Whitemask'),
                          ('Bordado', 'Bordada', 'Embroidered'), ('do Último Ponto', None, 'Last Stitch'), ('Silencioso', 'Silenciosa', 'Silent'),
                          ('da Trama Final', None, 'Final Weave'), ('Imaculado', 'Imaculada', 'Immaculate'), ('de Mil Fios', None, 'Thousandthread')],
    'Primeiro Fio': [('do Primeiro Fio', None, 'First Thread'), ('da Criação', None, 'Creation'), ('Radiante', None, 'Radiant'),
                     ('de Fio Dourado', None, 'Goldthread'), ('Primordial', None, 'Primordial'), ('do Começo', None, 'Beginning'),
                     ('Divino', 'Divina', 'Divine'), ('de Luz Fiada', None, 'Spunlight'), ('Eterno', 'Eterna', 'Eternal'),
                     ('da Origem', None, 'Origin'), ('Inquebrável', None, 'Unbreakable'), ('do Véu Eterno', None, 'Eternal Veil')],
}
# nomes próprios dos gerais de cada origem
MATERIAIS = {
    'Ferromandibula': {'minerio': ('Sucata Bruta', 'Raw Scrap'), 'barra': ('Lingote de Sucata', 'Scrap Ingot'),
                       'material': [('Dente de Ferro', 'Iron Tooth'), ('Engrenagem Mordida', 'Bitten Gear'), ('Parafuso Vivo', 'Living Bolt'),
                                    ('Placa da Carcaça', 'Carcass Plate'), ('Mola Rangente', 'Grinding Spring'), ('Óleo Escuro', 'Dark Oil')]},
    'Pantano de Ferrugem': {'minerio': ('Ferrugita', 'Rustite Ore'), 'barra': ('Barra de Ferrugita', 'Rustite Bar'),
                            'material': [('Lodo Ácido', 'Acid Sludge'), ('Escama de Sapo', 'Toad Scale'), ('Engrenagem Corroída', 'Corroded Gear'),
                                         ('Musgo de Ferro', 'Iron Moss'), ('Glândula Ácida', 'Acid Gland'), ('Cabo Podre', 'Rotten Cable'),
                                         ('Semente do Charco', 'Bog Seed'), ('Osso Enferrujado', 'Rusted Bone')]},
    'Coro de Quartzo': {'minerio': ('Cristal Cantante', 'Singing Crystal'), 'barra': ('Barra de Quartzo Afinado', 'Tuned Quartz Bar'),
                        'material': [('Nota Cristalizada', 'Crystallized Note'), ('Lasca Ressonante', 'Resonant Shard'),
                                     ('Pena do Coro', 'Choir Feather'), ('Pó de Compasso', 'Tempo Dust'), ('Corda Vibrante', 'Vibrant String')]},
    'Geodo Uivante': {'minerio': ('Quartzo Vivo', 'Livequartz'), 'barra': ('Barra de Quartzo Vivo', 'Livequartz Bar'),
                      'material': [('Asa de Vidro', 'Glass Wing'), ('Ametista Uivante', 'Howling Amethyst'), ('Núcleo do Geodo', 'Geode Core'),
                                   ('Sopro Engarrafado', 'Bottled Gust'), ('Presa de Cristal', 'Crystal Fang'), ('Coração de Geodo', 'Geode Heart'),
                                   ('Casca de Ovo Vítreo', 'Glassy Eggshell'), ('Pluma do Vendaval', 'Gale Plume')]},
    'Mae das Mares Paradas': {'minerio': ('Pérola Parada', 'Still Pearl'), 'barra': ('Barra de Maré', 'Tide Bar'),
                              'material': [('Gota Suspensa', 'Suspended Drop'), ('Escama da Mãe', "Mother's Scale"), ('Sal Imóvel', 'Unmoving Salt'),
                                           ('Tentáculo Parado', 'Still Tentacle'), ('Coração de Maré', 'Tide Heart'), ('Pena Salgada', 'Salted Feather')]},
    'Sonho Afogado': {'minerio': ('Prata Onírica', 'Dreamsilver Ore'), 'barra': ('Barra de Prata Onírica', 'Dreamsilver Bar'),
                      'material': [('Seda Afogada', 'Drowned Silk'), ('Água-Viva Sonhadora', 'Dreaming Jelly'), ('Concha do Sino', 'Bell Shell'),
                                   ('Fio do Sonho', 'Dream Thread'), ('Coral Escuro', 'Dark Coral'), ('Escama Submersa', 'Sunken Scale'),
                                   ('Tentáculo Onírico', 'Dreaming Tentacle'), ('Pérola de Sono', 'Sleep Pearl')]},
    'Cavaleiro do Limiar': {'minerio': ('Minério do Limiar', 'Threshold Ore'), 'barra': ('Barra do Limiar', 'Threshold Bar'),
                            'material': [('Fragmento de Juramento', 'Oath Shard'), ('Chave Partida', 'Broken Key'), ('Elo de Cota', 'Mail Link'),
                                         ('Brasão Rachado', 'Cracked Crest'), ('Pena de Elmo', 'Helm Plume'), ('Óleo de Lâmina', 'Blade Oil')]},
    'Lanterneira': {'minerio': ('Cera Fóssil', 'Fossil Wax'), 'barra': ('Barra de Ferro Fumê', 'Smokeiron Bar'),
                    'material': [('Pavio Eterno', 'Everlasting Wick'), ('Chama Engarrafada', 'Bottled Flame'), ('Cinza Fria', 'Cold Ash'),
                                 ('Vidro Fumê', 'Smoked Glass'), ('Ectoplasma de Vela', 'Candle Ectoplasm'), ('Fuligem da Cripta', 'Crypt Soot'),
                                 ('Alma Bruxuleante', 'Flickering Soul'), ('Gancho de Lanterna', 'Lantern Hook')]},
    'Masmorra e Sonho (pre-hardmode tardio)': {'minerio': ('Prata Salobra', 'Brackish Silver'), 'barra': ('Barra de Prata Salobra', 'Brackish Silver Bar'),
                    'material': [('Coral Sonhador', 'Dreaming Coral'), ('Pérola Turva', 'Murky Pearl'), ('Escama de Abismo', 'Abyss Scale'),
                                 ('Tinta de Lula', 'Squid Ink'), ('Alga Onírica', 'Dream Kelp'), ('Osso Encharcado', 'Soaked Bone')]},
    'Sineiro Afogado': {'minerio': ('Bronze Afogado', 'Drowned Bronze'), 'barra': ('Barra de Bronze Afogado', 'Drowned Bronze Bar'),
                        'material': [('Badalo Rachado', 'Cracked Clapper'), ('Corda de Sino', 'Bell Rope'), ('Lodo do Campanário', 'Belfry Silt'),
                                     ('Eco Cristalizado', 'Crystallized Echo'), ('Alga de Torre', 'Tower Kelp'), ('Concha Ressoante', 'Ringing Shell')]},
    'Cicatriz Celeste': {'minerio': ('Celestita Partida', 'Shattered Celestite'), 'barra': ('Barra de Celestita', 'Celestite Bar'),
                         'material': [('Estilhaço de Céu', 'Sky Shard'), ('Pena Estelar', 'Star Feather'), ('Poeira da Fenda', 'Rift Dust'),
                                      ('Íris de Celestita', 'Celestite Iris'), ('Lasca de Nuvem', 'Cloud Splinter'), ('Garra de Rocha Celeste', 'Skyrock Claw'),
                                      ('Véu Rasgado', 'Torn Veil'), ('Núcleo Flutuante', 'Floating Core')]},
    'Hidra de Fuligem': {'minerio': ('Carvão da Hidra', 'Hydra Coal'), 'barra': ('Barra de Fuligem', 'Soot Bar'),
                         'material': [('Escama de Fuligem', 'Soot Scale'), ('Presa Tricéfala', 'Three-Headed Fang'), ('Glândula de Raio', 'Lightning Gland'),
                                      ('Glândula de Gelo', 'Frost Gland'), ('Glândula de Fogo', 'Fire Gland'), ('Fumaça Engarrafada', 'Bottled Smoke')]},
    'Ferreiro Cego': {'minerio': ('Ferro Cego', 'Blind Iron'), 'barra': ('Barra do Ferreiro', "Smith's Bar"),
                      'material': [('Faísca Viva', 'Living Spark'), ('Lasca de Bigorna', 'Anvil Chip'), ('Cabo de Martelo', 'Hammer Haft'),
                                   ('Escória Morna', 'Warm Slag'), ('Venda do Ferreiro', "Smith's Blindfold"), ('Brasa de Fole', 'Bellows Ember')]},
    'Forja Sem Sol': {'minerio': ('Minério de Aço Sem Sol', 'Sunless Steel Ore'), 'barra': ('Barra de Aço Sem Sol', 'Sunless Steel Bar'),
                      'material': [('Engrenagem de Sentinela', 'Sentinel Gear'), ('Válvula de Vapor', 'Steam Valve'), ('Gota de Metal Vivo', 'Living Metal Drop'),
                                   ('Placa de Esteira', 'Conveyor Plate'), ('Agulha Inacabada', 'Unfinished Needle'), ('Carvão Sem Sol', 'Sunless Coal'),
                                   ('Olho de Torreta', 'Turret Eye'), ('Broca Gasta', 'Worn Drill Bit')]},
    'Rainha Micelia': {'minerio': ('Micélio Cristalizado', 'Crystallized Mycelium'), 'barra': ('Barra de Micélio', 'Mycelium Bar'),
                       'material': [('Esporo Real', 'Royal Spore'), ('Chapéu Luminoso', 'Glowing Cap'), ('Hifa Trançada', 'Braided Hypha'),
                                    ('Geleia da Rainha', "Queen's Jelly"), ('Lamela Azul', 'Blue Gill'), ('Raiz de Colmeia', 'Hive Root'),
                                    ('Bolor Vivo', 'Living Mold')]},
    'Arauto da Cicatriz': {'minerio': ('Minério de Céu Trincado', 'Fractured Sky Ore'), 'barra': ('Barra de Céu Trincado', 'Fractured Sky Bar'),
                           'material': [('Pena de Fenda', 'Rift Feather'), ('Garra do Arauto', "Herald's Talon"), ('Lasca de Vazio', 'Void Splinter'),
                                        ('Bico Partido', 'Split Beak'), ('Pluma do Presságio', 'Omen Plume'), ('Estilhaço de Horizonte', 'Horizon Shard')]},
    'Eclipse Vivo': {'minerio': ('Heliolita Eclipsada', 'Eclipsed Heliolite'), 'barra': ('Barra de Heliolita', 'Heliolite Bar'),
                     'material': [('Fragmento de Coroa', 'Corona Fragment'), ('Sombra Condensada', 'Condensed Shadow'),
                                  ('Lágrima do Sol Negro', 'Black Sun Tear'), ('Disco de Penumbra', 'Penumbra Disc'),
                                  ('Brasa da Totalidade', 'Totality Ember'), ('Lente Queimada', 'Burnt Lens')]},
    'Colosso Petrificado': {'minerio': ('Rocha Rúnica', 'Runic Rock'), 'barra': ('Barra de Pedra Rúnica', 'Runestone Bar'),
                            'material': [('Coração de Âmbar', 'Amber Heart'), ('Lasca do Colosso', 'Colossus Chip'), ('Runa Apagada', 'Faded Rune'),
                                         ('Musgo Ancestral', 'Ancestral Moss'), ('Junta de Pedra', 'Stone Joint'), ('Pó de Monólito', 'Monolith Dust')]},
    'Floresta Petrificada': {'minerio': ('Minério de Âmbar Fóssil', 'Fossil Amber Ore'), 'barra': ('Barra de Âmbar Fóssil', 'Fossil Amber Bar'),
                             'material': [('Madeira-Pedra', 'Stonewood'), ('Seiva Endurecida', 'Hardened Sap'), ('Folha de Pedra', 'Stone Leaf'),
                                          ('Inseto no Âmbar', 'Amber-Trapped Bug'), ('Casca Calcificada', 'Calcified Bark'),
                                          ('Semente Fóssil', 'Fossil Seed'), ('Raiz Petrificada', 'Petrified Root'), ('Anel de Tronco', 'Trunk Ring')]},
    'Engrenagem Primeva': {'minerio': ('Latão Primevo Bruto', 'Raw Primeval Brass'), 'barra': ('Barra de Latão Primevo', 'Primeval Brass Bar'),
                           'material': [('Dente de Engrenagem', 'Gear Tooth'), ('Mola Mestra', 'Mainspring'), ('Núcleo Pulsante', 'Pulsing Core'),
                                        ('Eixo Primevo', 'Primeval Axle'), ('Rubi de Relógio', 'Clock Ruby'), ('Óleo Antigo', 'Ancient Oil')]},
    'Fiandeiros': {'minerio': ('Prata de Fuso', 'Spindle Silver'), 'barra': ('Barra de Prata de Fuso', 'Spindle Silver Bar'),
                   'material': [('Seda Viva', 'Living Silk'), ('Agulha Gêmea', 'Twin Needle'), ('Novelo Violeta', 'Violet Skein'),
                                ('Teia Prateada', 'Silver Web'), ('Fuso Partido', 'Broken Spindle'), ('Nó Perfeito', 'Perfect Knot')]},
    'Tear Vazio': {'minerio': ('Minério de Fio do Véu', 'Veilthread Ore'), 'barra': ('Barra de Fio do Véu', 'Veilthread Bar'),
                   'material': [('Fiapo de Vácuo', 'Vacuum Lint'), ('Lançadeira Perdida', 'Lost Shuttle'), ('Retalho de Cosmos', 'Cosmos Patch'),
                                ('Nó de Estrela', 'Star Knot'), ('Pente do Tear', 'Loom Comb'), ('Fio Solto', 'Loose Thread'),
                                ('Poeira de Urdidura', 'Warp Dust'), ('Carretel Vazio', 'Empty Spool'), ('Trama Escura', 'Dark Weave'),
                                ('Pedal Partido', 'Broken Treadle')]},
    'Teceloa Sem Rosto': {'minerio': ('Porcelana do Véu', 'Veil Porcelain'), 'barra': ('Barra de Porcelana do Véu', 'Veil Porcelain Bar'),
                          'material': [('Caco de Máscara', 'Mask Shard'), ('Fio da Tecelã', "Weaver's Thread"), ('Véu Inteiro', 'Whole Veil'),
                                       ('Dedal de Prata', 'Silver Thimble'), ('Ponto Final', 'Final Stitch'), ('Lágrima Sem Rosto', 'Faceless Tear')]},
    'Primeiro Fio': {'minerio': ('Fio Bruto da Criação', 'Raw Thread of Creation'), 'barra': ('Barra de Fio Dourado', 'Goldthread Bar'),
                     'material': [('Fibra Primordial', 'Primordial Fiber'), ('Centelha do Começo', 'Spark of Beginning'), ('Nó da Origem', 'Origin Knot'),
                                  ('Luz Fiada', 'Spun Light'), ('Ponta do Primeiro Fio', 'First Thread Tip'), ('Eco da Criação', 'Echo of Creation')]},
}
POCOES = [  # (pt, en, buffs vanilla, duração s) — temas por índice
    ('Poção da Pele de Ferro', 'Ironhide Potion', ['Ironskin', 'Endurance'], 300),
    ('Poção do Fôlego Fundo', 'Deep Breath Potion', ['Gills', 'Flipper'], 480),
    ('Poção do Passo Leve', 'Lightstep Potion', ['Swiftness', 'Featherfall'], 300),
    ('Poção da Fúria Contida', 'Pent Fury Potion', ['Wrath', 'Rage'], 240),
    ('Poção do Olho no Escuro', 'Darksight Potion', ['NightOwl', 'Hunter'], 480),
    ('Poção da Regeneração Lenta', 'Slow Mending Potion', ['Regeneration', 'Lifeforce'], 300),
    ('Poção do Mineiro Teimoso', 'Stubborn Miner Potion', ['Mining', 'Spelunker'], 480),
    ('Poção do Arcano Calmo', 'Calm Arcana Potion', ['MagicPower', 'ManaRegeneration'], 300),
    ('Poção da Mira Firme', 'Steady Aim Potion', ['Archery', 'AmmoReservation'], 300),
    ('Poção dos Espinhos', 'Thorn Potion', ['Thorns', 'Ironskin'], 300),
    ('Poção do Brilho', 'Glow Potion', ['Shine', 'Dangersense'], 480),
    ('Poção da Calma', 'Calm Potion', ['Calm', 'Heartreach'], 480),
]
COMIDAS = {
    'Ferromandibula': [('Ensopado de Sucata', 'Scrap Stew'), ('Pão de Ferro', 'Iron Bread')],
    'Pantano de Ferrugem': [('Cogumelo do Charco', 'Bog Mushroom'), ('Frutas Ácidas', 'Sour Berries'), ('Lata de Conserva', 'Tin Can'),
                            ('Peixe Enferrujado', 'Rusty Fish'), ('Raiz do Pântano', 'Swamp Root'), ('Feijão Corroído', 'Corroded Beans'),
                            ('Ensopado de Sapo', 'Toad Stew'), ('Peixe Frito do Charco', 'Fried Bogfish')],
    'Coro de Quartzo': [('Fruta Cantante', 'Singing Fruit'), ('Chá Afinado', 'Tuned Tea'), ('Mel de Compasso', 'Tempo Honey'),
                        ('Pão de Cristal', 'Crystal Bread')],
    'Geodo Uivante': [('Musgo Violeta', 'Violet Moss'), ('Cogumelo de Caverna', 'Cave Mushroom'), ('Bala de Ametista', 'Amethyst Candy'),
                      ('Sopa Uivante', 'Howling Soup')],
    'Mae das Mares Paradas': [('Alga Parada', 'Still Kelp'), ('Sopa Gelada', 'Cold Soup')],
    'Sonho Afogado': [('Fruta do Sonho', 'Dream Fruit'), ('Sopa Afogada', 'Drowned Soup'), ('Caldo de Sino', 'Bell Broth'),
                      ('Peixe Sonâmbulo', 'Sleepwalker Fish')],
    'Cavaleiro do Limiar': [('Ração de Cavaleiro', 'Knight Ration'), ('Torta da Vigília', 'Vigil Pie')],
    'Lanterneira': [('Sopa de Cinzas', 'Ash Soup'), ('Doce de Cera', 'Wax Candy')],
    'Masmorra e Sonho (pre-hardmode tardio)': [('Ensopado Salobro', 'Brackish Stew'), ('Rolinho de Alga', 'Kelp Roll'), ('Fruta Afogada', 'Drowned Fruit'),
                                               ('Caldo da Masmorra', 'Dungeon Broth')],
    'Sineiro Afogado': [('Pão do Campanário', 'Belfry Bread'), ('Sopa de Alga', 'Kelp Soup')],
    'Cicatriz Celeste': [('Fruta de Nuvem', 'Cloud Fruit'), ('Algodão Estelar', 'Star Floss'), ('Néctar da Fenda', 'Rift Nectar'),
                         ('Pão Flutuante', 'Floating Bread'), ('Geleia de Celestita', 'Celestite Jelly')],
    'Hidra de Fuligem': [('Carne Defumada', 'Smoked Meat'), ('Ovo Chamuscado', 'Scorched Egg'), ('Espeto Triplo', 'Triple Skewer')],
    'Ferreiro Cego': [('Pão de Bigorna', 'Anvil Bread'), ('Assado na Brasa', 'Ember Roast'), ('Caldo do Ferreiro', "Smith's Broth")],
    'Forja Sem Sol': [('Ração da Fundição', 'Foundry Ration'), ('Batata de Fornalha', 'Furnace Potato'), ('Chá a Vapor', 'Steam Tea'),
                      ('Cogumelo de Escória', 'Slag Mushroom'), ('Ensopado Fundido', 'Molten Stew')],
    'Rainha Micelia': [('Cogumelo Recheado', 'Stuffed Mushroom'), ('Sopa de Esporos', 'Spore Soup'), ('Espetinho Fúngico', 'Fungal Skewer'),
                       ('Chá de Micélio', 'Mycelium Tea')],
    'Arauto da Cicatriz': [('Ovo do Arauto', "Herald's Egg"), ('Asa Assada', 'Roast Wing'), ('Néctar do Vazio', 'Void Nectar'),
                           ('Biscoito de Nuvem', 'Cloud Biscuit')],
    'Eclipse Vivo': [('Torta do Meio-Dia Escuro', 'Dark Noon Pie'), ('Fruta da Penumbra', 'Penumbra Fruit'), ('Chá de Sombra', 'Shadow Tea'),
                     ('Biscoito Solar', 'Solar Cookie')],
    'Colosso Petrificado': [('Pão de Pedra', 'Stone Bread'), ('Mel de Âmbar', 'Amber Honey'), ('Raiz Assada', 'Roast Root'),
                            ('Sopa de Musgo', 'Moss Soup')],
    'Floresta Petrificada': [('Fruta de Âmbar', 'Amber Fruit'), ('Castanha de Pedra', 'Stone Chestnut'), ('Xarope de Seiva', 'Sap Syrup'),
                             ('Cogumelo de Tronco', 'Trunk Mushroom'), ('Ensopado da Floresta', 'Forest Stew')],
    'Engrenagem Primeva': [('Biscoito de Engrenagem', 'Gear Biscuit'), ('Chá do Relojoeiro', "Clockmaker's Tea"), ('Rosca de Latão', 'Brass Twist'),
                           ('Caldo de Corda', 'Windup Broth')],
    'Fiandeiros': [('Algodão Doce de Seda', 'Silk Cotton Candy'), ('Rosquinha Trançada', 'Braided Pretzel'), ('Chá Violeta', 'Violet Tea'),
                   ('Macarrão de Fio', 'Thread Noodles')],
    'Tear Vazio': [('Fruta do Vácuo', 'Vacuum Fruit'), ('Pão de Trama', 'Weave Bread'), ('Geleia Sideral', 'Sidereal Jelly'),
                   ('Chá de Fiapo', 'Lint Tea'), ('Bolo de Urdidura', 'Warp Cake'), ('Néctar do Céu Alto', 'High Sky Nectar')],
    'Teceloa Sem Rosto': [('Chá de Porcelana', 'Porcelain Tea'), ('Bolinho Velado', 'Veiled Dumpling'), ('Doce de Mil Fios', 'Thousandthread Sweet'),
                          ('Sopa Silenciosa', 'Silent Soup')],
    'Primeiro Fio': [('Pão da Criação', 'Bread of Creation'), ('Mel Radiante', 'Radiant Honey'), ('Fruta do Começo', 'Fruit of Beginning'),
                     ('Néctar Dourado', 'Golden Nectar')],
}
FERRAMENTAS = {'picareta': ('Picareta', F, 'Pickaxe'), 'machado_ferr': ('Machado de Corte', M, 'Woodaxe'),
               'martelo_ferr': ('Martelo de Obra', M, 'Work Hammer'), 'broca': ('Broca', F, 'Drill'),
               'gancho': ('Gancho', M, 'Hook'), 'varinha': ('Espelho', M, 'Mirror')}
MASCOTES = {
    'Ferromandibula': [('Aranha de Sucata', 'Scrap Spider'), ('Olho Mecânico', 'Mechanical Eye')],
    'Pantano de Ferrugem': [('Larva Ácida', 'Acid Grub')],
    'Coro de Quartzo': [('Clave Viva', 'Living Clef'), ('Orbe Cantante', 'Singing Orb')],
    'Geodo Uivante': [('Lanterna de Ametista', 'Amethyst Lantern'), ('Morceguinho de Vidro', 'Glass Batling')],
    'Mae das Mares Paradas': [('Pérola Flutuante', 'Floating Pearl'), ('Filhote Parado', 'Still Hatchling')],
    'Sonho Afogado': [('Sininho Afogado', 'Drowned Bellkin'), ('Polvo Sonhador', 'Dreaming Octopus'), ('Lanterna-Âncora de Bolso', 'Pocket Anchor Lantern'),
                      ('Medusa de Sono', 'Sleep Jelly'), ('Caracol Onírico', 'Dream Snail')],
    'Cavaleiro do Limiar': [('Escudeirinho', 'Little Squire')],
    'Lanterneira': [('Lanterninha Fantasma', 'Ghost Lanternling'), ('Velinha Viva', 'Living Candle')],
    'Masmorra e Sonho (pre-hardmode tardio)': [('Água-Viva de Bolso', 'Pocket Jelly'), ('Cavalo-Marinho Sonhador', 'Dreaming Seahorse'),
                                               ('Caranguejo Ancorado', 'Anchored Crab')],
    'Sineiro Afogado': [('Fantasminha do Sino', 'Bell Ghostling'), ('Bonequinha Afogada', 'Drowned Dolly')],
    'Cicatriz Celeste': [('Filhote de Ave Estelar', 'Star Bird Chick'), ('Olhinho de Celestita', 'Celestite Eyelet'), ('Pedrinha Flutuante', 'Floating Pebble'),
                         ('Estrelinha Rachada', 'Cracked Starlet')],
    'Hidra de Fuligem': [('Hidrinha de Fuligem', 'Soot Hydraling'), ('Fumacinha Viva', 'Living Puff')],
    'Ferreiro Cego': [('Martelinho Vivo', 'Living Hammerling'), ('Bigorninha', 'Anvilkin')],
    'Forja Sem Sol': [('Sentinela de Bolso', 'Pocket Sentinel'), ('Gotinha Derretida', 'Molten Droplet'), ('Diabrete Manso', 'Tame Imp'),
                      ('Engrenagem Viva', 'Living Gear')],
    'Rainha Micelia': [('Cogumelinho Real', 'Royal Shroomling'), ('Esporinho', 'Sporeling'), ('Larva de Micélio', 'Mycelium Grub')],
    'Arauto da Cicatriz': [('Filhote do Arauto', 'Herald Chick'), ('Peninha Errante', 'Wandering Featherling'), ('Fendinha', 'Riftling')],
    'Eclipse Vivo': [('Eclipsinho', 'Little Eclipse'), ('Solzinho Negro', 'Black Sunlet'), ('Sombrinha Viva', 'Living Shadeling')],
    'Colosso Petrificado': [('Colossinho', 'Little Colossus'), ('Pedrinha Rúnica', 'Runic Pebble'), ('Musguinho', 'Mosskin')],
    'Floresta Petrificada': [('Besourinho de Âmbar', 'Amber Beetling'), ('Brotinho de Pedra', 'Stone Sprout'), ('Corujinha Fóssil', 'Fossil Owlet'),
                             ('Esquilinho Petrificado', 'Petrified Squirrelkin')],
    'Engrenagem Primeva': [('Engrenaginha', 'Little Gear'), ('Relojinho Andante', 'Walking Clocklet'), ('Autômato de Bolso', 'Pocket Automaton')],
    'Fiandeiros': [('Aranhinha Fiandeira', 'Spinner Spiderling'), ('Novelinho Vivo', 'Living Yarnball'), ('Agulhinha Dançante', 'Dancing Needlet')],
    'Tear Vazio': [('Lançadeirinha', 'Little Shuttle'), ('Traça Cósmica', 'Cosmic Moth'), ('Fiapinho Errante', 'Wandering Lintling'),
                   ('Estrelinha Costurada', 'Stitched Starlet')],
    'Teceloa Sem Rosto': [('Mascarinha Flutuante', 'Floating Masklet'), ('Bonequinha de Pano', 'Little Rag Doll'), ('Dedalzinho Vivo', 'Living Thimble')],
    'Primeiro Fio': [('Fiozinho Dourado', 'Little Gold Thread'), ('Centelhinha', 'Sparklet'), ('Novelo da Origem', 'Origin Yarnball')],
}
LORE = {
    'Coro de Quartzo': [('Partitura do Coro', 'Choir Score', 'Os Tecelões afinavam o Véu cantando. O geodo ainda lembra a melodia.',
                         'The Weavers tuned the Veil by singing. The geode still remembers the melody.'),
                        ('Cântico Rachado', 'Cracked Canticle', 'Uma nota errada e o cristal parte. Uma nota certa e ele responde.',
                         'One wrong note and the crystal breaks. One right note and it answers.')],
    'Sonho Afogado': [('Diário do Sineiro', "Bellringer's Diary", 'Toquei os sinos para acordar a cidade. Ela continuou sonhando, e eu afundei junto.',
                       'I rang the bells to wake the city. It kept dreaming, and I sank with it.'),
                      ('Planta da Cidade Submersa', 'Sunken City Plan', 'Cada rua leva a uma Lanterna-Âncora. Longe delas, a Maré do Sonho sobe.',
                       'Every street leads to an Anchor Lantern. Away from them, the Dream Tide rises.')],
    'Cicatriz Celeste': [('Carta do Observatório', 'Observatory Letter', 'Vimos o rasgo crescer noite após noite. Quando a carne caiu, o céu partiu junto.',
                          'We watched the tear grow night after night. When the flesh fell, the sky broke with it.'),
                         ('Mapa das Ilhas Partidas', 'Broken Isles Chart', 'As ilhas não caem porque o Véu ainda as segura por um fio.',
                          'The islands do not fall because the Veil still holds them by a thread.')],
    'Hidra de Fuligem': [('Registro da Hidra', 'Hydra Record', 'Cortamos uma cabeça. As outras duas aprenderam o que ela sabia.',
                          'We cut one head. The other two learned what it knew.')],
    'Ferreiro Cego': [('Ordem de Serviço', 'Work Order', 'Ele não precisa de olhos. Escuta o metal esfriar e sabe onde bater.',
                       'He needs no eyes. He hears the metal cool and knows where to strike.')],
    'Forja Sem Sol': [('Manual da Fundição', 'Foundry Manual', 'Agulhas do Véu: aço sem sol, temperado em vapor, nunca em água.',
                       'Veil needles: sunless steel, tempered in steam, never in water.'),
                      ('Turno Sem Fim', 'Endless Shift', 'As máquinas não sabem que os Tecelões foram embora. Ninguém mandou parar.',
                       'The machines do not know the Weavers left. Nobody told them to stop.')],
    'Rainha Micelia': [('Diário do Micologista', "Mycologist's Diary", 'A colmeia não tem rainha. A rainha é a colmeia, e cada cogumelo é um ouvido.',
                        'The hive has no queen. The queen is the hive, and every mushroom is an ear.'),
                       ('Nota Embolorada', 'Moldy Note', 'Onde o Véu afinou, o micélio cresceu para costurar o buraco. Costurou errado.',
                        'Where the Veil thinned, the mycelium grew to stitch the hole. It stitched it wrong.')],
    'Arauto da Cicatriz': [('Aviso do Arauto', "Herald's Warning", 'Ele não ataca o que voa. Ataca o que finge que o céu ainda está inteiro.',
                            'It does not attack what flies. It attacks what pretends the sky is still whole.'),
                           ('Pena Anotada', 'Annotated Feather', 'Cada pena é um pedaço de céu que desistiu de ficar no lugar.',
                            'Each feather is a piece of sky that gave up staying in place.')],
    'Eclipse Vivo': [('Almanaque Queimado', 'Burnt Almanac', 'O eclipse deveria durar minutos. Este abriu um olho e decidiu ficar.',
                      'The eclipse should have lasted minutes. This one opened an eye and decided to stay.'),
                     ('Relógio de Sol Parado', 'Stopped Sundial', 'A sombra não se mexe mais. Algo lá em cima está segurando o sol.',
                      'The shadow no longer moves. Something up there is holding the sun.')],
    'Colosso Petrificado': [('Inscrição do Colosso', 'Colossus Inscription', 'Ele foi posto de guarda antes da floresta virar pedra. Ninguém voltou para rendê-lo.',
                             'It was set on watch before the forest turned to stone. No one came back to relieve it.'),
                            ('Tábua Rúnica', 'Runic Tablet', 'As runas não são feitiço. São a lista do que ele prometeu proteger.',
                             'The runes are not a spell. They are the list of what it swore to protect.')],
    'Floresta Petrificada': [('Caderno do Lenhador', "Woodcutter's Notebook", 'O machado quebrou na primeira árvore. Na segunda, percebi que ela ainda respirava.',
                              'The axe broke on the first tree. At the second, I noticed it was still breathing.'),
                             ('Folha Gravada', 'Etched Leaf', 'A floresta não morreu. Parou no meio de um suspiro, esperando o Véu fechar.',
                              'The forest did not die. It stopped mid-breath, waiting for the Veil to close.')],
    'Engrenagem Primeva': [('Projeto da Engrenagem', 'Gear Blueprint', 'A primeira máquina não foi feita para forjar. Foi feita para contar quanto fio ainda restava.',
                            'The first machine was not built to forge. It was built to count how much thread was left.'),
                           ('Nota do Relojoeiro', "Clockmaker's Note", 'Ela nunca atrasou. Quem atrasou fomos nós.', 'It was never late. We were.')],
    'Fiandeiros': [('Carta dos Gêmeos', "Twins' Letter", 'Um fia, o outro corta. Nenhum dos dois lembra quem mandou começar.',
                    'One spins, the other cuts. Neither remembers who told them to begin.'),
                   ('Padrão Inacabado', 'Unfinished Pattern', 'O bordado mostra o mundo inteiro, menos o lugar onde eles estão.',
                    'The embroidery shows the whole world, except the place where they stand.')],
    'Tear Vazio': [('Página do Tear', 'Loom Page', 'O Tear não está vazio. Está esperando alguém que saiba o que tecer.',
                    'The Loom is not empty. It is waiting for someone who knows what to weave.'),
                   ('Mapa das Plataformas', 'Platform Chart', 'Cada plataforma é um ponto do bordado. Vistas de cima, formam um rosto sem feições.',
                    'Each platform is a stitch in the embroidery. Seen from above, they form a face with no features.'),
                   ('Aviso da Urdidura', 'Warp Warning', 'Não puxe o fio solto. Foi assim que o céu rachou.',
                    'Do not pull the loose thread. That is how the sky cracked.')],
    'Teceloa Sem Rosto': [('Última Página do Tear', 'Last Loom Page', 'Ela tirou o próprio rosto para não ver o que estava costurando.',
                           'She removed her own face so she would not see what she was sewing.'),
                          ('Bilhete Sem Assinatura', 'Unsigned Note', 'Se você está lendo isto, o Véu aguentou mais um dia. Agradeça a ela, mesmo assim.',
                           'If you are reading this, the Veil held one more day. Thank her, even so.')],
    'Primeiro Fio': [('O Primeiro Ponto', 'The First Stitch', 'Antes do Véu havia um fio só. Tudo o que existe é o que ele conseguiu amarrar.',
                      'Before the Veil there was a single thread. Everything that exists is what it managed to tie.'),
                     ('Promessa do Fio', "Thread's Promise", 'Enquanto alguém segurar a ponta, o mundo não se desfaz.',
                      'As long as someone holds the end, the world does not unravel.')],
}
# corpo e pernas: peças do jogo base com cor parecida (até o recolorido no código)
CORPO = {  # (origem, estilo) -> (corpo, pernas) por ItemID
    ('Ferromandibula', 'pesado'): ('IronChainmail', 'IronGreaves'), ('Ferromandibula', 'leve'): ('CopperChainmail', 'CopperGreaves'),
    ('Ferromandibula', 'arcano'): ('LeadChainmail', 'LeadGreaves'),
    ('Pantano de Ferrugem', 'pesado'): ('CopperChainmail', 'CopperGreaves'), ('Pantano de Ferrugem', 'leve'): ('JungleShirt', 'JunglePants'),
    ('Pantano de Ferrugem', 'arcano'): ('NecroBreastplate', 'NecroGreaves'),
    ('Coro de Quartzo', 'pesado'): ('PlatinumChainmail', 'PlatinumGreaves'), ('Coro de Quartzo', 'leve'): ('PinkEskimoCoat', 'PinkEskimoPants'),
    ('Coro de Quartzo', 'arcano'): ('CrimsonScalemail', 'CrimsonGreaves'),
    ('Geodo Uivante', 'pesado'): ('ShadowScalemail', 'ShadowGreaves'), ('Geodo Uivante', 'leve'): ('NinjaShirt', 'NinjaPants'),
    ('Geodo Uivante', 'arcano'): ('AncientShadowScalemail', 'AncientShadowGreaves'),
    ('Mae das Mares Paradas', 'pesado'): ('SilverChainmail', 'SilverGreaves'), ('Mae das Mares Paradas', 'leve'): ('EskimoCoat', 'EskimoPants'),
    ('Mae das Mares Paradas', 'arcano'): ('TungstenChainmail', 'TungstenGreaves'),
    ('Sonho Afogado', 'pesado'): ('CobaltBreastplate', 'CobaltLeggings'), ('Sonho Afogado', 'leve'): ('ObsidianShirt', 'ObsidianPants'),
    ('Sonho Afogado', 'arcano'): ('MeteorSuit', 'MeteorLeggings'),
    ('Cavaleiro do Limiar', 'pesado'): ('GoldChainmail', 'GoldGreaves'), ('Cavaleiro do Limiar', 'leve'): ('FossilShirt', 'FossilPants'),
    ('Cavaleiro do Limiar', 'arcano'): ('MoltenBreastplate', 'MoltenGreaves'),
    ('Lanterneira', 'pesado'): ('NecroBreastplate', 'NecroGreaves'), ('Lanterneira', 'leve'): ('NinjaShirt', 'NinjaPants'),
    ('Lanterneira', 'arcano'): ('ShadowScalemail', 'ShadowGreaves'),
    ('Masmorra e Sonho (pre-hardmode tardio)', 'pesado'): ('CobaltBreastplate', 'CobaltLeggings'),
    ('Masmorra e Sonho (pre-hardmode tardio)', 'leve'): ('EskimoCoat', 'EskimoPants'),
    ('Masmorra e Sonho (pre-hardmode tardio)', 'arcano'): ('JungleShirt', 'JunglePants'),
    ('Sineiro Afogado', 'pesado'): ('TungstenChainmail', 'TungstenGreaves'), ('Sineiro Afogado', 'leve'): ('BeeBreastplate', 'BeeGreaves'),
    ('Sineiro Afogado', 'arcano'): ('CrimsonScalemail', 'CrimsonGreaves'),
    ('Cicatriz Celeste', 'pesado'): ('FrostBreastplate', 'FrostLeggings'), ('Cicatriz Celeste', 'leve'): ('MythrilChainmail', 'MythrilGreaves'),
    ('Cicatriz Celeste', 'arcano'): ('SpectreRobe', 'SpectrePants'),
    ('Hidra de Fuligem', 'pesado'): ('SpookyBreastplate', 'SpookyLeggings'), ('Hidra de Fuligem', 'leve'): ('ObsidianShirt', 'ObsidianPants'),
    ('Hidra de Fuligem', 'arcano'): ('ShadowScalemail', 'ShadowGreaves'),
    ('Ferreiro Cego', 'pesado'): ('AdamantiteBreastplate', 'AdamantiteLeggings'), ('Ferreiro Cego', 'leve'): ('MoltenBreastplate', 'MoltenGreaves'),
    ('Ferreiro Cego', 'arcano'): ('PalladiumBreastplate', 'PalladiumLeggings'),
    ('Forja Sem Sol', 'pesado'): ('TitaniumBreastplate', 'TitaniumLeggings'), ('Forja Sem Sol', 'leve'): ('LeadChainmail', 'LeadGreaves'),
    ('Forja Sem Sol', 'arcano'): ('MeteorSuit', 'MeteorLeggings'),
    ('Rainha Micelia', 'pesado'): ('ShroomiteBreastplate', 'ShroomiteLeggings'), ('Rainha Micelia', 'leve'): ('CobaltBreastplate', 'CobaltLeggings'),
    ('Rainha Micelia', 'arcano'): ('SpectreRobe', 'SpectrePants'),
    ('Arauto da Cicatriz', 'pesado'): ('HallowedPlateMail', 'HallowedGreaves'), ('Arauto da Cicatriz', 'leve'): ('FrostBreastplate', 'FrostLeggings'),
    ('Arauto da Cicatriz', 'arcano'): ('SpectreRobe', 'SpectrePants'),
    ('Eclipse Vivo', 'pesado'): ('MoltenBreastplate', 'MoltenGreaves'), ('Eclipse Vivo', 'leve'): ('ObsidianShirt', 'ObsidianPants'),
    ('Eclipse Vivo', 'arcano'): ('ShadowScalemail', 'ShadowGreaves'),
    ('Colosso Petrificado', 'pesado'): ('TurtleScaleMail', 'TurtleLeggings'), ('Colosso Petrificado', 'leve'): ('FossilShirt', 'FossilPants'),
    ('Colosso Petrificado', 'arcano'): ('TikiShirt', 'TikiPants'),
    ('Floresta Petrificada', 'pesado'): ('ChlorophytePlateMail', 'ChlorophyteGreaves'), ('Floresta Petrificada', 'leve'): ('JungleShirt', 'JunglePants'),
    ('Floresta Petrificada', 'arcano'): ('TikiShirt', 'TikiPants'),
    ('Engrenagem Primeva', 'pesado'): ('GoldChainmail', 'GoldGreaves'), ('Engrenagem Primeva', 'leve'): ('CopperChainmail', 'CopperGreaves'),
    ('Engrenagem Primeva', 'arcano'): ('PalladiumBreastplate', 'PalladiumLeggings'),
    ('Fiandeiros', 'pesado'): ('SilverChainmail', 'SilverGreaves'), ('Fiandeiros', 'leve'): ('NinjaShirt', 'NinjaPants'),
    ('Fiandeiros', 'arcano'): ('SpectreRobe', 'SpectrePants'),
    ('Tear Vazio', 'pesado'): ('VortexBreastplate', 'VortexLeggings'), ('Tear Vazio', 'leve'): ('ShadowScalemail', 'ShadowGreaves'),
    ('Tear Vazio', 'arcano'): ('NebulaBreastplate', 'NebulaLeggings'),
    ('Teceloa Sem Rosto', 'pesado'): ('StardustBreastplate', 'StardustLeggings'), ('Teceloa Sem Rosto', 'leve'): ('FrostBreastplate', 'FrostLeggings'),
    ('Teceloa Sem Rosto', 'arcano'): ('SpectreRobe', 'SpectrePants'),
    ('Primeiro Fio', 'pesado'): ('SolarFlareBreastplate', 'SolarFlareLeggings'), ('Primeiro Fio', 'leve'): ('HallowedPlateMail', 'HallowedGreaves'),
    ('Primeiro Fio', 'arcano'): ('StardustBreastplate', 'StardustLeggings'),
}

TXT_GATILHO = {  # pt, en
    'ao acertar': ('Ao acertar', 'On hit'), 'ao matar': ('Ao matar', 'On kill'), 'no critico': ('No acerto crítico', 'On critical hit'),
    'a cada 5 golpes': ('A cada 5 golpes', 'Every 5 hits'), 'ao tomar dano': ('Ao tomar dano', 'When hurt'),
    'ao aparar ou esquivar': ('Ao aparar (ou em metade das vezes que tomar dano)', 'On parry (or half the times you are hurt)'), 'segurando para carregar': ('Com o uso contínuo', 'While held in use'),
    'parado': ('Parado', 'Standing still'), 'correndo': ('Correndo', 'While running'), 'no ar': ('No ar', 'In midair'),
    'na agua': ('Na água', 'In water'), 'a noite': ('À noite', 'At night'), 'com vida baixa': ('Com pouca vida', 'At low life'),
    'com a barra da classe cheia': ('Com a barra da classe cheia', 'With the class bar full'), 'perto do alvo': ('Perto do alvo', 'Near the target'),
    'longe do alvo': ('Longe do alvo', 'Far from the target'), 'no primeiro golpe no inimigo': ('No primeiro golpe em cada inimigo', 'On the first hit on each enemy'),
    'ao trocar de arma': ('Logo depois de trocar de arma', 'Right after switching weapons'), 'ao usar pocao': ('Depois de beber uma poção', 'After drinking a potion'),
    'ao pular duas vezes': ('Depois de um pulo duplo', 'After a double jump'), 'contra chefes': ('Contra chefes', 'Against bosses'),
    'com 3+ inimigos perto': ('Com 3 ou mais inimigos por perto', 'With 3 or more enemies nearby'), 'a cada 10 s': ('Uma vez a cada 10 s', 'Once every 10 s'),
    'ao coletar item': ('Depois de pegar um item', 'After picking up an item'), 'durante chuva ou evento': ('Na chuva ou num evento', 'In rain or during an event'),
}
TXT_EFEITO = {
    'ricochete': ('o golpe ricocheteia num inimigo próximo', 'the hit ricochets to a nearby enemy'),
    'perfurar': ('o golpe ignora parte da defesa', 'the hit ignores some defense'),
    'dividir em 3': ('o golpe se divide em 3 estilhaços', 'the hit splits into 3 shards'),
    'explosao pequena': ('causa uma pequena explosão', 'causes a small explosion'),
    'corrente eletrica': ('uma corrente salta para até 3 inimigos', 'a current jumps to up to 3 enemies'),
    'marcar o alvo': ('marca o alvo, que leva mais dano', 'marks the target to take more damage'),
    'fenda que puxa': ('abre uma fenda que puxa os inimigos', 'opens a rift that pulls enemies in'),
    'parar o tempo na area': ('para o tempo dos inimigos em volta', 'stops time for nearby enemies'),
    'inverter gravidade do projetil': ('um projétil sobe do chão até o alvo', 'a projectile rises from the ground to the target'),
    'apagar a luz': ('o alvo fica cego e confuso', 'the target is blinded and confused'),
    'acender a area': ('acende a área e revela os inimigos', 'lights up the area and reveals enemies'),
    'eco no compasso': ('o golpe ecoa meio segundo depois', 'the hit echoes half a second later'),
    'infectar o chao': ('o chão em volta fere os inimigos', 'the ground around hurts enemies'),
    'transformar inimigo fraco': ('pode transformar um inimigo fraco em bicho', 'may turn a weak enemy into a critter'),
    'plantar ou colher': ('pode fazer brotar ervas', 'may sprout herbs'),
    'construir bloco temporario': ('ergue uma barreira que fere', 'raises a barrier that hurts'),
    'orbita protetora': ('cria um estilhaço que orbita e protege', 'creates an orbiting guard shard'),
    'servo temporario': ('chama um servo por alguns segundos', 'calls a servant for a few seconds'),
    'roubo de vida': ('rouba um pouco de vida', 'steals a little life'),
    'escudo curto': ('dá defesa extra por pouco tempo', 'grants extra defense briefly'),
    'troca de lugar': ('troca de lugar com o alvo', 'swaps places with the target'),
    'lentidao': ('deixa o alvo lento', 'slows the target'),
    'veneno do tema': ('envenena o alvo', 'poisons the target'),
    'queimadura do tema': ('queima o alvo', 'burns the target'),
    'congelar': ('congela o alvo', 'freezes the target'),
    'empurrao forte': ('empurra o alvo com força', 'knocks the target back hard'),
    'puxao': ('puxa o alvo para perto', 'pulls the target closer'),
    'chuva de estilhacos': ('faz chover estilhaços', 'makes shards rain down'),
    'clone que repete o golpe': ('um clone repete o golpe', 'a clone repeats the hit'),
    'aumento de velocidade': ('você fica mais rápido', 'you move faster'),
    'reduz recarga': ('você ataca mais rápido', 'you attack faster'),
    'dano em area no chao': ('solta uma onda de choque no chão', 'releases a shockwave on the ground'),
    'lamina que volta': ('solta uma lâmina que volta', 'releases a returning blade'),
    'rastro que fere': ('deixa um rastro que fere', 'leaves a harmful trail'),
    'marca que explode depois': ('deixa uma marca que explode depois', 'leaves a mark that explodes later'),
    'cura aliados': ('cura você e os aliados próximos', 'heals you and nearby allies'),
    'rouba buff do inimigo': ('tira as melhorias do alvo e te fortalece', "strips the target's buffs and empowers you"),
    'atravessa paredes': ('um projétil atravessa paredes até o alvo', 'a projectile passes through walls to the target'),
    'bumerangue': ('solta um bumerangue', 'throws a boomerang'),
    'tiro carregado extra': ('solta um tiro carregado extra', 'fires an extra charged shot'),
}
ORIGEM_PT = {'Ferromandibula': 'Ferromandíbula', 'Coro de Quartzo': 'Coro de Quartzo', 'Mae das Mares Paradas': 'Mãe das Marés Paradas',
             'Pantano de Ferrugem': 'Pântano de Ferrugem', 'Geodo Uivante': 'Geodo Uivante', 'Sonho Afogado': 'Sonho Afogado',
             'Cavaleiro do Limiar': 'Cavaleiro do Limiar', 'Lanterneira': 'Lanterneira',
             'Masmorra e Sonho (pre-hardmode tardio)': 'Masmorra e Sonho', 'Sineiro Afogado': 'Sineiro Afogado',
             'Cicatriz Celeste': 'Cicatriz Celeste', 'Hidra de Fuligem': 'Hidra de Fuligem', 'Ferreiro Cego': 'O Ferreiro Cego',
             'Forja Sem Sol': 'Forja Sem Sol', 'Rainha Micelia': 'Rainha Micélia', 'Arauto da Cicatriz': 'Arauto da Cicatriz',
             'Eclipse Vivo': 'O Eclipse Vivo', 'Colosso Petrificado': 'Colosso Petrificado', 'Floresta Petrificada': 'Floresta Petrificada',
             'Engrenagem Primeva': 'A Engrenagem Primeva', 'Fiandeiros': 'Os Fiandeiros', 'Tear Vazio': 'Tear Vazio',
             'Teceloa Sem Rosto': 'A Tecelã Sem Rosto', 'Primeiro Fio': 'O Primeiro Fio'}
ORIGEM_EN = {'Ferromandibula': 'Ironjaw', 'Coro de Quartzo': 'Quartz Choir', 'Mae das Mares Paradas': 'Mother of Still Tides',
             'Pantano de Ferrugem': 'Rust Swamp', 'Geodo Uivante': 'Howling Geode', 'Sonho Afogado': 'Drowned Dream',
             'Cavaleiro do Limiar': 'Threshold Knight', 'Lanterneira': 'Lanternkeeper',
             'Masmorra e Sonho (pre-hardmode tardio)': 'Dungeon and Dream', 'Sineiro Afogado': 'Drowned Bellringer',
             'Cicatriz Celeste': 'Celestial Scar', 'Hidra de Fuligem': 'Soot Hydra', 'Ferreiro Cego': 'The Blind Smith',
             'Forja Sem Sol': 'Sunless Forge', 'Rainha Micelia': 'Mycelia Queen', 'Arauto da Cicatriz': 'Herald of the Scar',
             'Eclipse Vivo': 'The Living Eclipse', 'Colosso Petrificado': 'Petrified Colossus', 'Floresta Petrificada': 'Petrified Forest',
             'Engrenagem Primeva': 'The Primeval Gear', 'Fiandeiros': 'The Spinners', 'Tear Vazio': 'Void Loom',
             'Teceloa Sem Rosto': 'The Faceless Weaver', 'Primeiro Fio': 'The First Thread'}


def plural(w):
    if w.endswith('al'): return w[:-2] + 'ais'
    if w.endswith('el'): return w[:-2] + 'eis'
    if w.endswith('z'): return w + 'es'
    return w + 's'


def adj(d, gen):
    m, f, _ = d
    if f is None:
        if m.startswith(('de ', 'da ', 'do ', 'dos ', 'das ')):
            return m
        return plural(m) if gen in (FP, MP) else m
    base = f if gen in (F, FP) else m
    return plural(base) if gen in (FP, MP) else base


def ler_tags(lote):
    p = R + f'catalogo/icones/{lote}.txt'
    if not os.path.exists(p):
        return {}
    tags = {}
    for linha in open(p):
        linha = linha.strip()
        if not linha or linha.startswith('#'):
            continue
        faixas, fam = linha.rsplit(' ', 1)
        for parte in faixas.split(','):
            if '-' in parte:
                a, b = map(int, parte.split('-'))
                for i in range(a, b + 1): tags[i] = fam
            else:
                tags[int(parte)] = fam
    return tags


# ---------------------------------------------------------------- distribuição dos ícones
itens = [r for r in csv.DictReader(open(R + 'catalogo/itens.csv')) if int(r['versao']) == V]
por_lote = collections.defaultdict(list)
for r in itens:
    por_lote[r['lote']].append(r)

saida = []
for lote, rows in sorted(por_lote.items()):
    tags = ler_tags(lote)
    livres = {i: f for i, f in tags.items() if f != 'sobra'}
    usados = set()
    uso_fam = collections.Counter()

    def pega(familias, grupo=''):
        """Primeiro ícone livre da família menos usada (por grupo) dentre as dadas."""
        cand = [f for f in familias if any(ff == f and i not in usados for i, ff in livres.items())]
        if not cand:
            return None, None
        f = min(cand, key=lambda f: (uso_fam[(grupo, f)], familias.index(f)))
        i = min(i for i, ff in livres.items() if ff == f and i not in usados)
        usados.add(i); uso_fam[(grupo, f)] += 1
        return i, f

    pecas = collections.Counter()
    pendentes = []
    PRIORIDADE = {'Armas': 0, 'Armaduras (icones)': 1, 'Acessorios': 2, 'Cosmeticos': 3}
    TROCA = {'capacete': ['capacete', 'mascara'], 'peitoral': ['peitoral', 'capa'], 'grevas': ['grevas', 'botas']}
    TIPO_PECA = {'capacete': 'Capacete', 'mascara': 'Capacete', 'peitoral': 'Peitoral', 'capa': 'Peitoral', 'grevas': 'Grevas', 'botas': 'Grevas'}
    for r in sorted(rows, key=lambda r: PRIORIDADE.get(r['categoria'], 9)):
        g, c = r['grupo'], r['categoria']
        if c == 'Armas':
            pref, sec = ARMAS_GRUPO[g]
            i, f = pega(pref, g)
            if i is None: i, f = pega(sec, g)
            r['_tipo'] = 'Arma'
        elif c == 'Armaduras (icones)':
            ordem = ['capacete', 'peitoral', 'grevas']
            alvo = ordem[pecas[g] % 3]; pecas[g] += 1
            i, f = pega(TROCA[alvo], g)
            r['_tipo'] = TIPO_PECA.get(f, TIPO_PECA[alvo])
            if f is not None: f = alvo
        elif c == 'Acessorios':
            i, f = pega(ACESSORIOS, g)
            r['_tipo'] = 'Acessorio'
        elif c == 'Cosmeticos':
            i, f = pega(COSMETICOS, g)
            if i is None: i, f = pega(ACESSORIOS, g)
            r['_tipo'] = 'Mascara' if f == 'mascara' else 'Cosmetico'
        else:
            i, f = pega(GERAIS.get(c, []), 'g')
            if i is None:
                i, f = pega([x for x in TIPO_DE_GERAL if TIPO_DE_GERAL[x] not in ADIADOS], 'g')
            r['_tipo'] = TIPO_DE_GERAL.get(f, 'Material')
        r['_icone'], r['_familia'] = i, f
        if i is None:
            pendentes.append(r)
    # sem ícone da categoria: usa qualquer ícone livre que não seja sobra
    for r in pendentes:
        resto = [i for i in sorted(livres) if i not in usados]
        armadura = r['_tipo'] in ('Capacete', 'Peitoral', 'Grevas')
        if armadura:
            # peça sem ícone próprio: prefere outro ícone de armadura e muda a peça para bater com ele
            resto.sort(key=lambda i: 0 if livres[i] in TIPO_PECA else 1)
        if resto:
            i = resto[0]; usados.add(i); r['_icone'] = i
            fam_icone = livres[i]
            if armadura:
                if fam_icone in TIPO_PECA:
                    r['_tipo'] = TIPO_PECA[fam_icone]
                    r['_familia'] = {'Capacete': 'capacete', 'Peitoral': 'peitoral', 'Grevas': 'grevas'}[r['_tipo']]
                elif fam_icone in ACESSORIOS:
                    r['_tipo'], r['_familia'] = 'Acessorio', fam_icone
                else:
                    r['_tipo'], r['_familia'] = 'Cosmetico', fam_icone
            else:
                r['_familia'] = r['_familia'] or fam_icone
            if r['_tipo'] == 'Arma' and r['_familia'] not in FAM_ARMA:
                r['_familia'] = ARMA_PADRAO[r['grupo']]
    saida += rows

# ---------------------------------------------------------------- nomes únicos
usados_nome = set()
for _k in range(1, 6):
    _p = R + f'catalogo/itens_v{_k}.csv'
    if _k != V and os.path.exists(_p):
        for _r in csv.DictReader(open(_p)):
            if _r.get('carregado') == 'sim': usados_nome.add(_r['nome_pt'])
cont_mat = collections.Counter()
MAT_GENERICOS = [('Fragmento', M, 'Fragment'), ('Lasca', F, 'Chip'), ('Pó', M, 'Dust'), ('Essência', F, 'Essence'), ('Resíduo', M, 'Residue'),
                 ('Estilhaço', M, 'Shard'), ('Centelha', F, 'Spark'), ('Retalho', M, 'Scrap'), ('Liga', F, 'Alloy'), ('Engaste', M, 'Setting'),
                 ('Amostra', F, 'Sample'), ('Caco', M, 'Sherd')]


def unico(pt, en):
    base_pt, base_en, n = pt, en, 2
    while pt in usados_nome:
        romano = ['', '', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X'][n] if n <= 10 else str(n)
        pt, en, n = f'{base_pt} {romano}', f'{base_en} {romano}', n + 1
    usados_nome.add(pt)
    return pt, en


def nome_combinado(r, opcoes):
    o = r['origem']
    descs = DESC[o]
    k = h(r['item'])
    for t in range(len(opcoes) * len(descs)):
        pt_n, gen, en_n = opcoes[(k + t) % len(opcoes)]
        d = descs[(k // 7 + t * 5) % len(descs)]
        pt = f'{pt_n} {adj(d, gen)}'
        en = f'{d[2]} {en_n}'
        if pt not in usados_nome:
            usados_nome.add(pt)
            return pt, en
    return unico(f'{opcoes[0][0]} {adj(descs[0], opcoes[0][1])}', f'{descs[0][2]} {opcoes[0][2]}')


for r in saida:
    o, t, f = r['origem'], r['_tipo'], r['_familia']
    if t == 'Arma':
        r['_pt'], r['_en'] = nome_combinado(r, NOMES[f if f in NOMES else ARMA_PADRAO[r['grupo']]])
    elif t in ('Capacete', 'Peitoral', 'Grevas'):
        r['_pt'], r['_en'] = nome_combinado(r, NOMES_ARMADURA[(t, ESTILO_ARMADURA[r['grupo']])])
    elif t in ('Acessorio', 'Cosmetico'):
        r['_pt'], r['_en'] = nome_combinado(r, NOMES[f if f in NOMES else 'berloque'])
    elif t == 'Mascara':
        r['_pt'], r['_en'] = nome_combinado(r, NOMES['mascara'])
    elif t in ('Minerio', 'Barra'):
        pt, en = MATERIAIS[o]['minerio' if t == 'Minerio' else 'barra']
        r['_pt'], r['_en'] = unico(pt, en)
    elif t == 'Material':
        lista = MATERIAIS[o]['material']
        n_mat = cont_mat[(o, 'mat')]; cont_mat[(o, 'mat')] += 1
        if n_mat < len(lista) or V < 4:
            pt, en = lista[n_mat % len(lista)]
            r['_pt'], r['_en'] = unico(pt, en)
        else:
            # lista própria esgotada: nome composto em vez de numeral romano
            r['_pt'], r['_en'] = nome_combinado(r, MAT_GENERICOS)
    elif t == 'Pocao':
        k = h(r['item'], 'p') % len(POCOES)
        for t in range(len(POCOES)):
            if POCOES[(k + t) % len(POCOES)][0] not in usados_nome:
                k = (k + t) % len(POCOES)
                break
        r['_pocao'] = k
        pt, en, _, _ = POCOES[k]
        r['_pt'], r['_en'] = unico(pt, en)
    elif t == 'Comida':
        lista = COMIDAS[o]
        pt, en = lista[cont_mat[(o, 'com')] % len(lista)]; cont_mat[(o, 'com')] += 1
        r['_pt'], r['_en'] = unico(pt, en)
    elif t in ('Picareta', 'Machado', 'Martelo', 'Broca', 'Gancho', 'Varinha'):
        chave = {'Picareta': 'picareta', 'Machado': 'machado_ferr', 'Martelo': 'martelo_ferr', 'Broca': 'broca', 'Gancho': 'gancho', 'Varinha': 'varinha'}[t]
        pt_n, gen, en_n = FERRAMENTAS[chave]
        mat_pt, mat_en = MATERIAIS[o]['barra']
        lig = 'do' if mat_pt.startswith('Barra do ') else 'da' if mat_pt.startswith('Barra da ') else 'de'
        for pre in ('Barra de ', 'Barra do ', 'Barra da ', 'Lingote de '):
            mat_pt = mat_pt.replace(pre, '')
        mat_en = mat_en.replace(' Bar', '').replace(' Ingot', '')
        if V >= 4 and f'{pt_n} {lig} {mat_pt}' in usados_nome:
            r['_pt'], r['_en'] = nome_combinado(r, [FERRAMENTAS[chave]])   # segunda ferramenta igual: ganha um descritor, não um número
        else:
            r['_pt'], r['_en'] = unico(f'{pt_n} {lig} {mat_pt}', f'{mat_en} {en_n}')
    elif t == 'Mascote':
        lista = MASCOTES.get(o, [('Bichinho', 'Critter')])
        pt, en = lista[cont_mat[(o, 'pet')] % len(lista)]; cont_mat[(o, 'pet')] += 1
        r['_pt'], r['_en'] = unico(pt, en)
    elif t == 'Lore':
        lista = LORE.get(o, [('Página Perdida', 'Lost Page', 'Uma página dos Tecelões.', 'A Weavers\' page.')])
        e = lista[cont_mat[(o, 'lore')] % len(lista)]; cont_mat[(o, 'lore')] += 1
        r['_pt'], r['_en'] = unico(e[0], e[1]); r['_lore'] = (e[2], e[3])
    else:
        r['_pt'], r['_en'] = unico(f'{t} {ORIGEM_PT[o]}', f'{ORIGEM_EN[o]} {t}')

# ---------------------------------------------------------------- atributos
SETS = {}
for r in saida:
    o, g, t, f = r['origem'], r['grupo'], r['_tipo'], r['_familia']
    s = ESTAGIO[o]
    mult = NIVEL_MULT[r['nivel']]
    r['_rar'] = min(11, RARIDADE[s] + (1 if r['nivel'] == 'Assinatura' else 0))
    r['_valor'] = int(VALOR[s] * (1.5 if r['nivel'] == 'Raro' else 2.5 if r['nivel'] == 'Assinatura' else 1))
    r['_dano'] = r['_uso'] = r['_custo'] = r['_def'] = r['_poder'] = 0
    r['_kb'] = r['_vel'] = 0.0
    r['_set'] = 0
    if t == 'Arma':
        fam = f if f in FAM_ARMA else ARMA_PADRAO[g]
        if fam not in ARMAS_GRUPO[g][0] + ARMAS_GRUPO[g][1]:
            fam = ARMA_PADRAO[g]
        r['_modo'] = fam
        dm, uso, kb, vel, custo = FAM_ARMA[fam]
        r['_dano'] = max(4, round(DPS[s] * uso / 60 * DPS_FAM[fam] * mult))
        if fam == 'cajado_invocacao':
            r['_dano'] = max(4, round({1: 9, 2: 13, 3: 17, 4: 21, 5: 25, 6: 34, 7: 44, 8: 55, 9: 67, 10: 82, 11: 100, 12: 125, 13: 240, 14: 290, 15: 360}[s] * mult))
        r['_uso'] = uso
        r['_kb'], r['_vel'] = kb, float(vel)
        r['_custo'] = custo + (s - 1) * (1 if custo else 0)
    elif t in ('Capacete', 'Peitoral', 'Grevas'):
        r['_def'] = {('Capacete', 1): 2, ('Peitoral', 1): 3, ('Grevas', 1): 2, ('Capacete', 2): 4, ('Peitoral', 2): 5, ('Grevas', 2): 3,
                     ('Capacete', 3): 5, ('Peitoral', 3): 6, ('Grevas', 3): 5, ('Capacete', 4): 6, ('Peitoral', 4): 7, ('Grevas', 4): 5,
                     ('Capacete', 5): 7, ('Peitoral', 5): 8, ('Grevas', 5): 6, ('Capacete', 6): 10, ('Peitoral', 6): 14, ('Grevas', 6): 10,
                     ('Capacete', 7): 13, ('Peitoral', 7): 17, ('Grevas', 7): 12,
                     ('Capacete', 8): 16, ('Peitoral', 8): 21, ('Grevas', 8): 15, ('Capacete', 9): 19, ('Peitoral', 9): 25, ('Grevas', 9): 18,
                     ('Capacete', 10): 22, ('Peitoral', 10): 28, ('Grevas', 10): 20, ('Capacete', 13): 28, ('Peitoral', 13): 36, ('Grevas', 13): 26,
                     ('Capacete', 14): 31, ('Peitoral', 14): 40, ('Grevas', 14): 29, ('Capacete', 15): 34, ('Peitoral', 15): 44, ('Grevas', 15): 32}[(t, s)]
        if ESTILO_ARMADURA[g] == 'pesado': r['_def'] += 1
        if ESTILO_ARMADURA[g] == 'arcano': r['_def'] = max(1, r['_def'] - 1)
        chave = (r['lote'], g)
        SETS.setdefault(chave, len(SETS) + 1)
        r['_set'] = SETS[chave]
    elif t == 'Acessorio':
        r['_def'] = s if f == 'escudo_acc' else 0
    elif t == 'Picareta':
        r['_poder'] = {1: 50, 2: 60, 3: 70, 4: 75, 5: 90, 6: 165, 7: 200, 8: 205, 9: 215, 10: 220, 13: 230, 14: 240, 15: 250}[s]; r['_dano'] = 4 + 2 * s + (8 if s > 5 else 0); r['_uso'] = 18 if s < 6 else 13
    elif t == 'Broca':
        r['_poder'] = {1: 50, 2: 60, 3: 70, 4: 75, 5: 90, 6: 165, 7: 200, 8: 205, 9: 215, 10: 220, 13: 230, 14: 240, 15: 250}[s]; r['_dano'] = 3 + 2 * s + (8 if s > 5 else 0); r['_uso'] = 10 if s < 6 else 7
    elif t == 'Machado':
        r['_poder'] = {1: 11, 2: 14, 3: 17, 4: 20, 5: 22, 6: 26, 7: 30, 8: 33, 9: 35, 10: 36, 13: 38, 14: 40, 15: 42}[s]; r['_dano'] = 6 + 3 * s + (14 if s > 5 else 0); r['_uso'] = 22
    elif t == 'Martelo':
        r['_poder'] = {1: 50, 2: 60, 3: 70, 4: 75, 5: 85, 6: 90, 7: 95, 8: 100, 9: 110, 10: 115, 13: 125, 14: 130, 15: 140}[s]; r['_dano'] = 7 + 3 * s + (14 if s > 5 else 0); r['_uso'] = 24
    elif t == 'Gancho':
        r['_poder'] = 300 + 40 * s   # alcance em px
        r['_vel'] = 11.0 + s
    elif t == 'Pocao':
        r['_poder'] = r.get('_pocao', 0)
    elif t == 'Comida':
        r['_poder'] = s

# corpo e pernas de cada capacete/peitoral/grevas
for r in saida:
    if r['_tipo'] in ('Peitoral', 'Grevas'):
        corpo, pernas = CORPO[(r['origem'], ESTILO_ARMADURA[r['grupo']])]
        r['_vanilla'] = corpo if r['_tipo'] == 'Peitoral' else pernas
    else:
        r['_vanilla'] = ''

# ---------------------------------------------------------------- texturas
DST = SRC + 'Content/Gerados/'
os.makedirs(DST + 'Icones', exist_ok=True)
os.makedirs(DST + 'Projeteis', exist_ok=True)


def recorta(im):
    b = im.getbbox()
    return im.crop(b) if b else im


def folha_cabeca(icone):
    """Folha 40x1120 (20 quadros de 40x56) com o ícone no lugar da cabeça, em pixels de 2x2."""
    im = recorta(icone)
    s = min(12 / im.width, 12 / im.height)
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.BOX)
    im = im.resize((im.width * 2, im.height * 2), Image.NEAREST)
    folha = Image.new('RGBA', (40, 56 * 20), (0, 0, 0, 0))
    for q in range(20):
        dy = -2 if q in (7, 8, 9, 14, 15, 16) else 0
        x = 21 - im.width // 2
        y = 24 - im.height + dy
        folha.alpha_composite(im, (x, q * 56 + max(0, y)))
    return folha


feitos = 0
for r in saida:
    if r['_icone'] is None or r['_tipo'] in ADIADOS:
        continue
    orig = R + f"arte/bruto/itens/{r['lote']}/{r['_icone']:02d}.png"
    if not os.path.exists(orig):
        r['_icone'] = None
        continue
    im = Image.open(orig).convert('RGBA')
    big = recorta(im)
    big = big.resize((big.width * 2, big.height * 2), Image.NEAREST)
    big.save(DST + f"Icones/{r['item']}.png")
    if r['_tipo'] in ('Capacete', 'Mascara'):
        folha_cabeca(im).save(DST + f"Icones/{r['item']}_Head.png")
    feitos += 1

# projéteis da versão (arte/bruto/projeteis/v<V>): recortados, tamanho original
pdir = R + f'arte/bruto/projeteis/v{V}/'
nproj = 0
for i in (range(64) if V == 1 else []):
    p = pdir + f'{i:02d}.png'
    if os.path.exists(p):
        recorta(Image.open(p).convert('RGBA')).save(DST + f'Projeteis/P{i:02d}.png')
        nproj += 1

# ---------------------------------------------------------------- C#
validos = [r for r in saida if r['_icone'] is not None and r['_tipo'] not in ADIADOS]


def cs_str(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'


linhas = []
for r in validos:
    gat = GATILHOS.index(r['gatilho']) if r['gatilho'] in GATILHOS else -1
    ef = EFEITOS.index(r['efeito']) if r['efeito'] in EFEITOS else -1
    ef2 = -1
    if r['nivel'] in ('Raro', 'Assinatura') and ef >= 0:
        ef2 = (ef + 1 + h(r['item'], 'e2') % (len(EFEITOS) - 1)) % len(EFEITOS)
    fam = r.get('_modo') or r['_familia'] or 'nenhuma'
    fam_i = FAMILIAS.index(fam) if fam in FAMILIAS else 0
    nivel = ['Comum', 'Raro', 'Assinatura'].index(r['nivel'])
    linhas.append(
        f'        new({cs_str(r["item"])}, {ORIGENS.index(r["origem"])}, {GRUPOS.index(r["grupo"])}, {TIPOS.index(r["_tipo"])}, '
        f'{fam_i}, {nivel}, {gat}, {ef}, {ef2}, {r["_dano"]}, {r["_uso"]}, {r["_kb"]:.1f}f, {r["_vel"]:.1f}f, {r["_custo"]}, '
        f'{r["_rar"]}, {r["_valor"]}, {r["_def"]}, {r["_poder"]}, {r["_set"]}, {cs_str(r["_vanilla"])}),')

cs = f'''// Gerado por tools/itens_gerar.py a partir de catalogo/itens.csv. Não editar à mão.
namespace Ruptura.Content.Gerados;

public static partial class Dados
{{
    public static readonly DefItem[] V{V} =
    {{
{chr(10).join(linhas)}
    }};
}}
'''
open(DST + f'Dados{V}.cs', 'w').write(cs)


def enum(nome, valores):
    corpo = ', '.join(re.sub(r'[^A-Za-z0-9]', '', v.title().replace(' ', '')) or 'X' for v in valores)
    return f'public enum {nome} {{ {corpo} }}\n'


enums = ('// Gerado por tools/itens_gerar.py. A ordem tem de bater com as tabelas do script.\nnamespace Ruptura.Content.Gerados;\n\n'
         + enum('Origem', ORIGENS) + enum('Grupo', GRUPOS) + enum('Tipo', TIPOS) + enum('Familia', FAMILIAS)
         + 'public enum Gatilho { Nenhum = -1, ' + ', '.join(f'G{i}' for i in range(len(GATILHOS))) + ' }\n'
         + 'public enum Efeito { Nenhum = -1, ' + ', '.join(f'E{i}' for i in range(len(EFEITOS))) + ' }\n')
open(DST + 'Enums.cs', 'w').write(enums)

# ---------------------------------------------------------------- textos
os.makedirs(SRC + 'Localization/Gerados', exist_ok=True)


def hj(s):
    s = s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\n')
    return f'"{s}"'


CLASSE_PT = {'Ladino': 'Ladino', 'Necromante': 'Necromante', 'Paladino': 'Paladino', 'Bruxo': 'Bruxo', 'Guerreiro': 'Corpo a corpo',
             'Ioios': 'Ioiô', 'Arqueiro': 'Distância', 'Mago': 'Magia', 'Invocador': 'Invocação', 'Gerais': ''}
CLASSE_EN = {'Ladino': 'Rogue', 'Necromante': 'Necromancer', 'Paladino': 'Paladin', 'Bruxo': 'Warlock', 'Guerreiro': 'Melee',
             'Ioios': 'Yoyo', 'Arqueiro': 'Ranged', 'Mago': 'Magic', 'Invocador': 'Summon', 'Gerais': ''}
for lang in ('pt-BR', 'en-US'):
    pt = lang == 'pt-BR'
    out = ['// Gerado por tools/itens_gerar.py. Não editar à mão.']
    for r in validos:
        nome = r['_pt'] if pt else r['_en']
        dicas = []
        if r['gatilho'] in TXT_GATILHO and r['efeito'] in TXT_EFEITO:
            g = TXT_GATILHO[r['gatilho']][0 if pt else 1]
            e = TXT_EFEITO[r['efeito']][0 if pt else 1]
            dicas.append(f'{g}, {e}')
        if r['_tipo'] == 'Lore':
            dicas.append(r['_lore'][0 if pt else 1])
        if r['nivel'] == 'Assinatura':
            dicas.append('Assinatura' if pt else 'Signature')
        orig = ORIGEM_PT[r['origem']] if pt else ORIGEM_EN[r['origem']]
        dicas.append(f'[c/9a9aa8:{"De" if pt else "From"}: {orig}]')
        out.append(f'{r["item"]}: {{\n\tDisplayName: {hj(nome)}\n\tTooltip: {hj(chr(10).join(dicas))}\n}}')
    os.makedirs(R + 'catalogo/loc', exist_ok=True)
    open(R + f'catalogo/loc/v{V}_{lang}.hjson', 'w').write('\n'.join(out[1:]) + '\n')
    partes = [out[0]]
    for k in range(1, 6):
        pk = R + f'catalogo/loc/v{k}_{lang}.hjson'
        if os.path.exists(pk): partes.append(open(pk).read().rstrip('\n'))
    open(SRC + f'Localization/Gerados/{lang}_Mods.Ruptura.Items.hjson', 'w').write('\n'.join(partes) + '\n')

# ---------------------------------------------------------------- relatório
with open(R + f'catalogo/itens_v{V}.csv', 'w', newline='') as fh:
    w = csv.writer(fh)
    w.writerow(['item', 'lote', 'icone', 'origem', 'grupo', 'tipo', 'familia', 'nivel', 'nome_pt', 'nome_en', 'dano', 'uso', 'defesa', 'set', 'carregado'])
    for r in saida:
        w.writerow([r['item'], r['lote'], r['_icone'], r['origem'], r['grupo'], r['_tipo'], r.get('_modo') or r['_familia'], r['nivel'],
                    r['_pt'], r['_en'], r['_dano'], r['_uso'], r['_def'], r['_set'],
                    'sim' if r in validos else ('adiado' if r['_tipo'] in ADIADOS else 'sem ícone')])

c = collections.Counter(r['_tipo'] for r in validos)
print(f'V{V}: {len(saida)} itens, {len(validos)} carregados, {feitos} ícones, {nproj} projéteis, {len(SETS)} conjuntos')
print('por tipo:', dict(c))
print('adiados:', sum(1 for r in saida if r['_tipo'] in ADIADOS), ' sem ícone:', sum(1 for r in saida if r['_icone'] is None))
