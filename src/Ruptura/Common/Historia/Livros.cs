namespace Ruptura.Common.Historia;

// Os 20 cadernos do Oren, o Remendeiro: a história do Véu contada do começo até o dia em que este mundo nasceu.
// O que vem depois (a jornada do jogador) é contado pelo Guia e pelos outros moradores.
// Onde cada um aparece (EstruturasHistoria): pântano 1-3, geodo 5, Sonho Afogado 4/7/10/11/16, ilhas do céu 8-9,
// Forja Sem Sol 6/14, Cicatriz Celeste 12-13, Floresta Petrificada 15/17-20.
public static class Livros
{
    public const int Total = 20;

    public static readonly string[] Titulos =
    {
        "Quem escreve",
        "Antes do Véu",
        "O Primeiro Fio",
        "A cidade que dormia",
        "O Coro e o compasso",
        "A Forja Sem Sol",
        "A grande costura",
        "O primeiro ponto errado",
        "O Carcereiro e as gaiolas de luz",
        "O nó de carne",
        "Luz para os mortos",
        "Ilvane",
        "O que o Fio disse",
        "A agulha que caiu",
        "O rosto",
        "A noite em que o sonho parou",
        "Por que eu fiquei acordado",
        "Os povos novos",
        "O Véu está cansado",
        "Hoje",
    };

    // onde o caderno costuma estar: aparece na dica do item e nas falas do Guia
    public static readonly string[] Lugar =
    {
        "Pântano de Ferrugem", "Pântano de Ferrugem", "Pântano de Ferrugem", "Sonho Afogado", "Geodo Uivante",
        "Forja Sem Sol", "Sonho Afogado", "ilhas do céu", "ilhas do céu", "Sonho Afogado",
        "Sonho Afogado", "Cicatriz Celeste", "Cicatriz Celeste", "Forja Sem Sol", "Floresta Petrificada",
        "Sonho Afogado", "Floresta Petrificada", "Floresta Petrificada", "Floresta Petrificada", "Floresta Petrificada",
    };

    public static readonly string[][] Paginas =
    {
        new[] // 1
        {
            "Meu nome é Oren. Fui o último aprendiz da última Tecelã, e sou o único de nós que ainda anda acordado.\n\nEscrevo porque hoje a terra se mexeu de novo: um mundo novo acabou de nascer debaixo do Véu, com montanhas ainda mornas e rios que não sabem para onde correr.",
            "Já vi isso acontecer muitas vezes. Um mundo nasce, gente chega, alguém acende a primeira fogueira.\n\nDesta vez, porém, o Véu range mais alto do que nunca. Acho que é a última vez que o vejo inteiro.",
            "Por isso vou deixar estes cadernos nos baús das casas velhas dos Tecelões, espalhados do pântano às ilhas do céu. Quem achar todos saberá o que eu sei.\n\nComece pelo pântano. Foi lá que tudo começou a afundar.",
        },
        new[] // 2
        {
            "No começo o céu era aberto. Não havia estrelas como você as conhece: havia o Vazio, e no Vazio havia coisas que olhavam para baixo.\n\nÀs vezes desciam. Uma mariposa do tamanho de uma casa, atraída pelo fogo das aldeias. Um eclipse que não passava. Aves feitas de grito.",
            "Os povos daquele tempo viviam escondidos, apagando as luzes à noite.\n\nMeus avós contavam que uma aldeia inteira sumiu numa só noite porque uma criança esqueceu uma vela na janela.",
            "Foi nesse mundo de medo que nasceram os Tecelões: uma família de pescadores à beira de um lago sem fundo, que sabia fazer redes tão finas que seguravam até o vento.",
        },
        new[] // 3
        {
            "Numa noite sem lua, a mais velha das tecedeiras, que chamavam de Mãe Áurea, viu um fio dourado pendurado do céu sobre o lago.\n\nEle não vinha de lugar nenhum e não terminava em lugar nenhum. E cantava.",
            "Ela o puxou, e o fio veio. Era quente como um bicho vivo. Quando ela o trançou na rede, a rede ficou dura como muralha e leve como pena.\n\nNaquela noite, nenhuma coisa de fora conseguiu descer sobre a aldeia.",
            "Chamaram-no de Primeiro Fio. Ninguém perguntou de onde vinha, nem o que queria em troca.\n\nEu também não perguntei, quando chegou a minha vez. Essa é a primeira coisa de que me arrependo.",
        },
        new[] // 4
        {
            "O Primeiro Fio só mostrava o desenho do Véu a quem sonhava. Então os Tecelões ergueram uma cidade inteira na beira do lago só para dormir: casas de pedra azul, torres de sino, camas em fileiras como num hospital.",
            "Quanto mais fundo dormiam, mais longe enxergavam o desenho. Pediram ajuda a uma criatura antiga do lago, a Mãe das Marés, que sabia parar a água no tempo.\n\nEla parou a maré, a cidade afundou devagar, e o sonho nunca mais precisou acabar.",
            "Para acordar os sonhadores quando a costura dava errado, havia o Sineiro e seus sinos.\n\nEu cresci ouvindo aqueles sinos. Ainda hoje, quando a chuva cai para cima, juro que os escuto.",
        },
        new[] // 5
        {
            "Um tecido tão grande precisa de compasso, ou os pontos saem tortos. Os Tecelões desceram às grutas de cristal e afinaram o quartzo até ele cantar uma única nota, a mesma, para sempre.",
            "Esse foi o Coro de Quartzo. Enquanto a nota soava, cada agulha do mundo batia no mesmo ritmo.\n\nEu era menino e me deixavam ficar na gruta ouvindo. Foi lá que conheci Ilvane, que viria a ser a minha mestra.",
            "Ela me disse: \"Escute bem, Oren. Toda canção que não para um dia vira prisão para quem canta.\"\n\nEu não entendi. Ela sorriu como quem já sabia o fim.",
        },
        new[] // 6
        {
            "Um Véu se costura com agulhas, e as agulhas precisavam de um fogo que nunca apagasse.\n\nSob a terra, onde o sol não chega, os Tecelões acenderam a Forja e puseram no centro dela a Engrenagem Primeva, um coração de metal que girava sozinho.",
            "O melhor ferreiro da ordem dizia que não conseguia ver o desenho dentro do metal. Então deu os próprios olhos ao fogo. Ficou cego e nunca mais errou uma agulha.\n\nNós o chamávamos só de Ferreiro, e baixávamos a voz perto dele.",
            "Uma agulha gigante, do tamanho de uma torre, ficou pronta por último. Era para o ponto final.\n\nLembre-se dela. Um dia ela cai.",
        },
        new[] // 7
        {
            "A costura levou gerações. Gigantes de pedra seguravam a moldura do tear, tão imóveis que viraram parte da paisagem.\n\nUm peixe enorme do mar, o Leviatã, foi amarrado com cordas para puxar as marés e baixar o céu onde se costurava.",
            "Cada ponto custava ao Tecelão uma memória. Primeiro coisas pequenas: o gosto de uma fruta, o nome de um vizinho. Depois coisas grandes.\n\nPor isso gravávamos nossos nomes nas lápides do Cemitério antes de morrer: para que alguém lembrasse por nós.",
            "Até o silêncio virou linha. Tiraram a voz de uma loba da neve, a Matriarca, para costurar o silêncio entre os pontos, e assim o Véu não fazia barulho quando o vento batia.\n\nEla nos odiou desde aquele dia, e com razão.",
        },
        new[] // 8
        {
            "Nem tudo saiu certo. No primeiro ponto do céu alto a agulha escorregou, e o tecido ficou com uma cicatriz.\n\nUma ave do Vazio, o Arauto, ficou presa ali dentro, metade de fora, metade de dentro, cantando para o outro lado.",
            "Da mesma ferida escorreu a fumaça do primeiro fogo da Forja e grudou no céu. Anos depois vimos que ela tinha criado cabeças.\n\nFingimos que não era problema nosso. Os Tecelões eram bons em fingir.",
            "A Cicatriz Celeste ficou fechada por pontos de emergência. Se um dia ela abrir, vai ser por ali que o céu sangra primeiro.",
        },
        new[] // 9
        {
            "Com o Véu quase pronto, o que já tinha descido do Vazio continuava aqui. Os Tecelões entregaram a um dos seus o ofício de prender: o Carcereiro, que forjou gaiolas de luz e as pendurou no céu com correntes.",
            "Ali ficaram estrelas pequenas, sombras com dentes, coisas sem nome. Cada gaiola tinha uma chave, e cada chave ficava com ele.\n\nEle não dormia. Dizia que quem dorme perto de prisioneiro acorda prisioneiro.",
            "Ao maior de todos, que tinha forma de lua e olhos nas mãos, prenderam com o primeiro ponto do Véu, lá em cima. Não foi uma gaiola. Foi um selo.\n\nPor eras ele ficou parado no céu, olhando.",
        },
        new[] // 10
        {
            "Um tecido sem nó se desfaz. Os Tecelões procuraram algo forte o bastante para prender a ponta do Véu e não encontraram nada no mundo que aguentasse.\n\nEntão usaram o próprio mundo.",
            "No fundo da terra, onde o calor é carne, costuraram a ponta do Véu na carne viva do mundo e deram um nó.\n\nA Parede, você a conhece. Ela grita porque está segurando o céu inteiro pela ponta.",
            "Um cavaleiro jurou guardar o caminho até ela: o Cavaleiro do Limiar. Quem cortar a Parede rasga o Véu, e tudo o que estava preso lá fora passa a olhar para cá.\n\nEscrevo isto para que você saiba o que está fazendo quando erguer a espada.",
        },
        new[] // 11
        {
            "Os Tecelões que morriam costurando eram enterrados numa cripta debaixo de um castelo. Mas a cripta era escura demais, e os vivos tinham medo de descer.",
            "Uma tecelã se ofereceu para carregar luz lá embaixo. Acendia uma lanterna para cada morto e guardava nela o que restava dele.\n\nPassou a vida no escuro. Chamamos de Lanterneira quem nunca quis nome.",
            "Muito depois, um velho foi amaldiçoado a guardar a porta daquele castelo.\n\nQuando você derrubar esse guardião, a Lanterneira vai achar que você veio pelos mortos. Leve luz. Ela respeita quem leva luz.",
        },
        new[] // 12
        {
            "Ilvane foi a última Tecelã-Mestra. Tinha as mãos mais rápidas da ordem e a pior memória, porque tinha costurado mais que qualquer um.\n\nEu era o aprendiz que lembrava por ela: o nome das ruas, das flores, da mãe dela.",
            "Todas as noites ela se olhava num espelho alto, de moldura de cristal, e repetia o próprio nome em voz alta, para não esquecer. \"Ilvane. Ilvane.\"\n\nÀs vezes errava uma letra. Eu fingia não ouvir.",
            "Foi nesse tempo que ela começou a ir sozinha ao lago, de madrugada, conversar com o Primeiro Fio.",
        },
        new[] // 13
        {
            "Um dia ela voltou do lago branca. Contou que o Fio tinha falado com ela, não com palavras, mas com o desenho.\n\nO Véu não prendia só o que estava fora. Prendia também o que estava dentro. Nós, o mundo, o futuro.",
            "\"Somos um bicho numa rede, Oren\", ela disse. \"Fizemos a rede com medo, e o medo nunca para de puxar.\"\n\nPerguntei o que ela queria fazer. Ela disse que ia desfazer tudo e tecer de novo, do jeito certo. Um mundo sem medo e sem Véu.",
            "Eu deveria ter contado aos outros naquela noite. Não contei.\n\nEla era a minha mestra, e eu tinha esquecido como se diz não para ela. Talvez o Fio tenha me tirado isso também.",
        },
        new[] // 14
        {
            "Ilvane foi à Forja e pediu ao Ferreiro a agulha gigante, a do ponto final. Ele não podia ver o rosto dela, então entregou.\n\nEla voou com a agulha para o céu e começou a desfazer os pontos.",
            "Os Tecelões perceberam tarde. Houve uma luta no céu. A agulha caiu e se cravou na terra, onde está até hoje, rachada.\n\nA Forja continuou funcionando sem ninguém, porque ninguém voltou para desligá-la.",
            "Na queda, a terra se partiu em duas cores: uma de podridão roxa, outra de carne vermelha. Tentaram costurar a ferida às pressas.\n\nFicou aquilo que vocês chamam de Corrupção e Carmim, e algo de duas cabeças nasceu na costura.",
        },
        new[] // 15
        {
            "Para tecer um mundo novo, Ilvane precisava esquecer o velho. Mas o rosto dela ainda lembrava: as rugas de rir, a cicatriz no queixo de quando caiu no lago criança.\n\nEntão ela tirou o rosto.",
            "Eu vi. Ela o deixou diante do espelho alto e pôs no lugar uma máscara de porcelana lisa.\n\nO espelho chorou rachaduras por ela. Desde aquela noite ele copia todo rosto que vê, para nunca mais ficar vazio.",
            "Os Tecelões a chamaram de Tecelã Sem Rosto. Ela não respondeu a esse nome nem ao antigo.\n\nAcho que já não sabia qual era o dela.",
        },
        new[] // 16
        {
            "Não conseguimos vencê-la. Ela tinha o Fio do lado dela.\n\nEntão os Tecelões fizeram a única coisa que sabiam: dormir. Todos desceram à cidade afogada, deitaram nas camas de pedra e sonharam o Véu inteiro outra vez, ponto por ponto, para segurá-lo com o sonho.",
            "A Mãe das Marés parou o tempo. O Sineiro ficou de vigia. A chuva começou a cair para cima e nunca mais caiu para baixo.\n\nEnquanto eles sonharem, o Véu se segura. Se acordarem, o céu desfia.",
            "Ilvane fugiu para fora do Véu, para um lugar que chamamos de Tear Vazio, e lá começou o tecido novo.\n\nDizem que teceu filhos para ajudá-la, dois irmãos fiandeiros, e um juiz de porcelana para decidir quem merece o mundo novo.",
        },
        new[] // 17
        {
            "Eu não desci para dormir. Antes de fugir, Ilvane me amarrou ao Véu com um fio do próprio cabelo.\n\n\"Alguém tem que remendar\", ela disse. \"Você vai viver enquanto o Véu viver.\" Até hoje não sei se foi castigo ou presente.",
            "Virei o Remendeiro. Andei pelo mundo inteiro com agulha e linha, fechando rasgos pequenos, apagando velas esquecidas nas janelas.\n\nVi o Colosso virar pedra segurando a moldura, porque ninguém veio dizer que ele podia soltar.",
            "Vi a Rainha dos cogumelos crescer no Cemitério, comendo as memórias que os mortos tinham guardado nas lápides.\n\nEla lembra de coisas que eu esqueci. Uma vez me disse o meu próprio sobrenome.",
        },
        new[] // 18
        {
            "As eras passaram. Povos novos chegaram sem saber de nada: construíram reinos, templos para o sol, máquinas, cultos à lua.\n\nEnsinei a alguns deles o ofício de guiar quem chega. Os Guias de hoje são netos dos netos desses alunos, e já não lembram de mim.",
            "Vi um povo erguer um templo na selva e pôr lá dentro um guardião de pedra. Vi piratas navegarem até a borda do mundo procurando o fim do Véu e voltarem afogados.\n\nVi um culto rezar para a coisa presa na lua, pedindo que ela acordasse.",
            "Cada vez que um mundo nasce debaixo do Véu, a Parede nasce junto, segurando a ponta. É assim que funciona.\n\nÉ por isso que tudo isto ainda está aqui, esperando por você.",
        },
        new[] // 19
        {
            "Nos últimos séculos os rasgos ficaram mais frequentes. A nota do Coro desafina. O Leviatã puxa as cordas com mais força.\n\nNas noites de eclipse, a sombra do Véu desce sobre o sol e come as tochas das aldeias.",
            "Os sonhadores estão sonhando pior. Do lado de fora, sinto Ilvane puxando os fios, devagar, há milênios.\n\nEla é paciente. Ela tem todo o tempo que o Véu ainda tiver.",
            "Estou velho até para um remendo. As mãos tremem. Ontem não consegui enfiar a linha na agulha e chorei como criança.\n\nAcho que logo o Véu vai precisar de outra pessoa. Talvez não para remendar.",
        },
        new[] // 20
        {
            "Hoje, enquanto escrevo, a terra deste mundo ainda se arruma. Vi de longe uma fogueira acesa no lugar onde o mundo começou.\n\nUm Guia ao lado dela, e alguém novo, que acabou de chegar, olhando para o céu como se sentisse o Véu ranger.",
            "Não vou me apresentar. Não teria coragem de pedir o que quero pedir.\n\nVou deixar estes cadernos nos baús e ir embora, andando para onde os fios terminam.",
            "Se você está lendo o último, já viu quase tudo. Sabe que a Parede segura o céu, que os sonhadores seguram o Véu e que Ilvane espera do outro lado.\n\nNão sei se você deve terminar o que ela começou ou o que nós começamos. Só sei que alguém precisa terminar. Que seja você.\n\nCom carinho,\nOren, o Remendeiro",
        },
    };
}
