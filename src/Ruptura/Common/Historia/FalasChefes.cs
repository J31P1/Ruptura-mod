using System.Collections.Generic;
using Ruptura.Common.Systems;
using Terraria;

namespace Ruptura.Common.Historia;

// Falas dos chefes: antes da luta e na agonia, antes da animação de morte.
// Linhas que começam com '*' são narração (cinza, sem nome). Quem fala segue a história dos livros do Oren:
// a Tecelã Ilvane, o Primeiro Fio, o Sonho Afogado, a Forja Sem Sol e o nó de carne que prende o Véu.
// Na primeira luta do mundo a apresentação é inteira; depois de vencido, o chefe só diz uma linha.
public static class FalasChefes
{
    // chefe da lista já vencido neste mundo (os da V1 têm flag própria)
    public static bool Feito(string chave) => chave switch
    {
        "Ferromandibula" => RupturaWorldSystem.DownedFerromandibula,
        "CoroDeQuartzo" => RupturaWorldSystem.DownedCoro,
        "MaeDasMares" => RupturaWorldSystem.DownedMae,
        "MariposaDaVelaMorta" => RupturaWorldSystem.DownedMariposa,
        "EscaravelhoDasAreias" => RupturaWorldSystem.DownedEscaravelho,
        "SenhorDaLuaRestaurado" => RupturaWorldSystem.DownedLuaRestaurada,
        _ => RupturaWorldSystem.Derrotado(chave),
    };

    static readonly string[] DoMod =
    {
        "Ferromandibula", "CoroDeQuartzo", "MaeDasMares", "Lanterneira", "SineiroAfogado", "CavaleiroDoLimiar", "HidraDeFuligem",
        "FerreiroCego", "RainhaMicelia", "ArautoDaCicatriz", "EclipseVivo", "ColossoPetrificado", "EngrenagemPrimeva",
        "MariposaDaVelaMorta", "EscaravelhoDasAreias", "MatriarcaDaGeada", "LeviataDeCordas", "RainhaEspelho", "CarcereiroDoVeu",
        "ChagaBifronte", "SerpenteDeVidro", "AlmiranteAfogado", "SenhorDaLuaRestaurado",
        "EstrelaDevoradora", "Fiandeiros", "JuizSemFio", "TeceloaSemRosto", "PrimeiroFio",
    };

    public static int Vencidos()
    {
        int n = 0;
        foreach (string c in DoMod) if (Feito(c)) n++;
        return n;
    }

    public static string[] Entrada(string chave)
    {
        var l = new List<string>();
        bool repete = Feito(chave == "FiandeirosIrma" ? "Fiandeiros" : chave);
        switch (chave)
        {
            case "Ferromandibula":
                if (repete) { l.Add("*A Ferromandíbula sobe da lama outra vez, rangendo os dentes de ferro.*"); break; }
                l.Add("*A lama do pântano ferve. Algo feito de sucata e fome sobe do fundo.*");
                l.Add("*Numa placa da carapaça ainda se lê, comido pela ferrugem: PROPRIEDADE DA FORJA.*");
                l.Add("*Alguém costurou esta fera ao pântano para vigiar o Poço Antigo. Faz muito tempo.*");
                break;

            case "MariposaDaVelaMorta":
                if (repete) { l.Add("Ainda acende fogueiras, pequena chama? Eu sempre volto para a luz."); break; }
                l.Add("Luz... tanta luz. Vocês acendem fogueiras como se ninguém lá fora pudesse ver.");
                l.Add("Eu vim de fora, pela vela do último vigia dos Tecelões. Comi a chama dele inteira.");
                l.Add("Agora quero a sua.");
                break;

            case "EscaravelhoDasAreias":
                if (repete) { l.Add("*Os fios de areia voltam a se esticar entre as pedras.*"); break; }
                l.Add("*Fios de areia se esticam entre as pedras. Um escaravelho do tamanho de uma casa trabalha neles como num tear.*");
                l.Add("*Ele aprendeu a tecer olhando os Tecelões. Nunca aprendeu para quê.*");
                break;

            case "CoroDeQuartzo":
                if (repete) { l.Add("Mais um compasso, então. Do começo."); break; }
                l.Add("Nós somos a nota que segura o céu.");
                l.Add("Os Tecelões nos afinaram para cantar sem parar. Mil anos. Dez mil. Ninguém voltou para mandar parar.");
                l.Add("Se você nos calar, o Véu afrouxa. Cante conosco... ou desafine.");
                break;

            case "MaeDasMares":
                if (repete) { l.Add("De novo o tempo dentro da minha cidade. Fique quieto. Eles dormem."); break; }
                l.Add("Shh. Eles estão dormindo.");
                l.Add("Há eras eu seguro a maré para que o sonho não acabe. Se o tempo andar, eles acordam, e o Véu sem sonho se desfaz.");
                if (RupturaWorldSystem.DownedCoro) l.Add("Senti a nota do Coro sumir lá em cima. Foi você também, não foi?");
                l.Add("Você trouxe o tempo para dentro da cidade afogada. Vou ter que pará-lo em você.");
                break;

            case "Lanterneira":
                if (repete) { l.Add("Fique na luz. Sempre fique na luz."); break; }
                l.Add("Fique na luz. Lá fora, no escuro, eles ainda caminham.");
                l.Add("Cada lanterna guarda um Tecelão que morreu costurando. Eu os carrego para que não se percam no breu.");
                l.Add("Você derrubou o guardião desta cripta e entrou sem pedir. Então vai andar no meu escuro.");
                break;

            case "SineiroAfogado":
                if (repete) { l.Add("Os sinos ainda tocam. Eu ainda toco com eles."); break; }
                l.Add("Os sinos tocam sozinhos agora. Ninguém me pediu para parar.");
                l.Add("Eu acordava os sonhadores quando a costura ia mal. A última vez que toquei, a Tecelã já não tinha rosto.");
                if (RupturaWorldSystem.DownedMae) l.Add("A Mãe soltou a maré... então foi você. Eles vão acordar no meio do pesadelo.");
                l.Add("Escute o badalo. Quando ele virar o mundo, segure firme.");
                break;

            case "MatriarcaDaGeada":
                if (repete) { l.Add("*A neve volta a ficar muda.*"); break; }
                l.Add("*A neve para de fazer barulho. Você não ouve nem os próprios passos.*");
                l.Add("*Os Tecelões tiraram a voz dela para costurar o silêncio entre os pontos do Véu. Ela nunca perdoou quem cheira a fio.*");
                break;

            case "LeviataDeCordas":
                if (repete) { l.Add("*As cordas descem do céu de novo, e o mar se ergue preso nelas.*"); break; }
                l.Add("*O mar se ergue preso em cordas que descem do céu. Um peixe gigante dança contra a própria vontade.*");
                l.Add("*Os Tecelões o amarraram para puxar as marés enquanto costuravam. Depois esqueceram de soltá-lo.*");
                l.Add("*Os nós das cordas brilham. Cortá-los talvez seja a única bondade que alguém já fez por ele.*");
                break;

            case "CavaleiroDoLimiar":
                if (repete) { l.Add("Outra vez no limiar. Muito bem. Erga a arma."); break; }
                l.Add("Alto. Daqui você não passa sem ser pesado.");
                l.Add("Jurei aos Tecelões guardar o nó de carne que prende o Véu. A Parede, no fundo do mundo. Quem cortá-la, rasga o céu.");
                int v = Vencidos();
                if (v >= 6) l.Add("Já derrubou " + v + " dos que guardavam os fios. Então você vai mesmo até o fim.");
                else if (v >= 2) l.Add("Vi o que fez com os guardas deste lado do Véu. Ainda não sei se isso é coragem ou fome.");
                l.Add("Mostre que é digno do que vai rasgar.");
                break;

            case "RainhaEspelho":
                if (repete) { l.Add("Ah, esse rosto de novo. Eu já o decorei."); break; }
                l.Add("Você rasgou o Véu. Eu senti a luz de fora entrar pelos meus cacos.");
                l.Add("Eu fui o espelho da Tecelã. Ela se olhava em mim todas as noites, antes de perder o rosto.");
                l.Add("Agora só me resta copiar. Deixe-me ver o seu.");
                break;

            case "CarcereiroDoVeu":
                if (repete) { l.Add("Fugitivo reincidente. A cela continua aberta para você."); break; }
                l.Add("O Véu rasgou e meus prisioneiros fugiram. A culpa tem o seu cheiro.");
                l.Add("Eu prendia nas gaiolas de luz tudo o que caía de fora. Era o meu ofício, dado pelos Tecelões.");
                if (NPC.downedMechBossAny) l.Add("Até as máquinas do jogo velho você já quebrou. Vou acorrentar essas mãos.");
                l.Add("Estenda os braços.");
                break;

            case "HidraDeFuligem":
                if (repete) { l.Add("*Três cabeças de fuligem tornam a se erguer da Cicatriz.*"); break; }
                l.Add("*Três cabeças se erguem da Cicatriz, feitas de fumaça que endureceu.*");
                l.Add("*Nasceram do primeiro fogo da Forja Sem Sol: a fuligem subiu, grudou no céu rasgado e aprendeu a ter fome.*");
                break;

            case "FerreiroCego":
                if (repete) { l.Add("Passos de novo na minha forja. Eu conheço esse andar."); break; }
                l.Add("Ouço passos na minha forja. Faz eras que ninguém pisa aqui.");
                l.Add("Dei meus olhos ao fogo para enxergar o desenho dentro do metal. Cada agulha do Véu passou pela minha mão.");
                l.Add("Você veio roubar o que eu forjo? Então chegue perto do martelo.");
                break;

            case "ChagaBifronte":
                if (repete) { l.Add("Você de novo, irmão. Ela de novo, irmã."); break; }
                l.Add("Os Tecelões nos costuraram mal, irmão.");
                l.Add("Duas metades de uma ferida que nunca fechou, irmã.");
                l.Add("Corrupção de um lado. Carmim do outro. E você no meio.");
                l.Add("Venha nos separar, se puder.");
                break;

            case "RainhaMicelia":
                if (repete) { l.Add("Nós lembramos de você. Nós lembramos de tudo."); break; }
                l.Add("Nós crescemos nos ossos do Cemitério dos Tecelões. Lembramos o que eles lembravam.");
                l.Add("Cada ponto do Véu custava uma memória. Eles esqueciam. Nós guardávamos.");
                l.Add("Fique. Seja lembrado também.");
                break;

            case "ArautoDaCicatriz":
                if (repete) { l.Add("Eu canto primeiro. Sempre canto primeiro."); break; }
                l.Add("Eu anuncio o que vem de fora.");
                l.Add("Fiquei preso no primeiro ponto errado do Véu, ouvindo o vazio do outro lado. A Plantera segurava as raízes desta terra. Agora nada segura.");
                l.Add("Ele está chegando. Ela também. Eu só canto primeiro.");
                break;

            case "EclipseVivo":
                if (repete) { l.Add("O sol escurece. Já sabe o que isso quer dizer."); break; }
                l.Add("Eu sou a sombra do Véu sobre o sol.");
                l.Add("Os Tecelões me teceram para esconder este mundo dos olhos de fora. Escondido tempo demais, aprendi a comer a luz.");
                l.Add("Suas tochas têm um gosto bom.");
                break;

            case "SerpenteDeVidro":
                if (repete) { l.Add("Olhe de novo através de mim. Talvez agora você veja."); break; }
                l.Add("Fui a lente do Observatório. Por mim, os Tecelões olhavam o vazio além do Véu.");
                l.Add("Vi coisas que não cabem no seu olho. Deixe-me refratá-las em você.");
                break;

            case "ColossoPetrificado":
                if (repete) { l.Add("...Pesado. Ainda... pesado."); break; }
                l.Add("...Pesado. O tear... era pesado.");
                l.Add("Segurávamos a moldura do Véu. Mil anos sem soltar. Viramos pedra segurando.");
                if (NPC.downedGolemBoss) l.Add("O guardião do templo caiu... e a terra tremeu até a minha floresta. Você me acordou.");
                l.Add("Então vou terminar de cair. Em cima de você.");
                break;

            case "EngrenagemPrimeva":
                if (repete) { l.Add("A ENGRENAGEM GIRA. A ENGRENAGEM SEMPRE GIRA."); break; }
                l.Add("*O coração da Forja gira. Cada dente da engrenagem tem o nome de um Tecelão gravado.*");
                l.Add("SE A ENGRENAGEM PARA, A FORJA ESFRIA. SE A FORJA ESFRIA, NÃO HÁ AGULHAS.");
                l.Add("SE NÃO HÁ AGULHAS, NÃO HÁ VÉU. INTRUSO DETECTADO. INICIAR DEFESA.");
                break;

            case "AlmiranteAfogado":
                if (repete) { l.Add("Todos aos postos! O mesmo marujo teimoso voltou."); break; }
                l.Add("Navegamos até a borda do mundo procurando onde o Véu termina.");
                l.Add("Achamos. E o mar nos devolveu assim, molhados por dentro.");
                l.Add("Canhões! Que o intruso sinta o gosto do fundo.");
                break;

            case "SenhorDaLuaRestaurado":
                l.Add("*Os fios que prendiam o corpo se soltam um a um. A carne volta sobre os ossos.*");
                l.Add("OS TECELÕES ME PRENDERAM NA LUA COM O PRIMEIRO PONTO. VOCÊ CORTOU O ÚLTIMO.");
                l.Add("AGRADEÇO. AGORA DEITE-SE.");
                break;

            case "EstrelaDevoradora":
                if (repete) { l.Add("*A Estrela Devoradora desce pela cicatriz outra vez. Ainda com fome.*"); break; }
                l.Add("*Uma estrela desce pela cicatriz do céu. Ela não cai: ela procura.*");
                l.Add("*Por onde ela passou, as outras estrelas faltam. Ela comeu o caminho até aqui.*");
                l.Add("*A boca se abre para o seu lado. Para ela, você também brilha.*");
                break;

            case "Fiandeiros":
                if (repete) { l.Add("O fio solto voltou, irmã. Desta vez eu corto rente."); break; }
                l.Add("Irmã, olha. Um fio solto subiu até aqui sozinho.");
                l.Add("A Mãe nos teceu para cortar o que sobra do mundo velho. E você sobra.");
                break;

            case "FiandeirosIrma":
                if (repete) { l.Add("Eu avisei que aquele ponto não ia segurar."); break; }
                l.Add("Não corte ainda, irmão. Deixa eu ver de que pano ele é feito.");
                l.Add("...Pano velho. Remendado. Tem o nó do Oren em todo lugar. Pode cortar.");
                break;

            case "JuizSemFio":
                if (repete) { l.Add("O RÉU RECORRE. ESTÁ REABERTA A SESSÃO."); break; }
                l.Add("*Um martelo bate três vezes no vazio. Rostos de porcelana se viram para você.*");
                l.Add("ESTÁ ABERTA A SESSÃO. A TECELÃ ME FEZ PARA DECIDIR QUEM MERECE O MUNDO NOVO.");
                l.Add("ATÉ HOJE, NINGUÉM MERECEU. APRESENTE AS SUAS PROVAS. UMA DE CADA VEZ.");
                break;

            case "TeceloaSemRosto":
                if (repete) { l.Add("Outra vez você. Eu desfaço, o Oren remenda. Estou tão cansada disso."); break; }
                l.Add("*Ela está de costas, costurando. Onde devia haver um rosto há porcelana lisa.*");
                l.Add("Você tem o cheiro do Oren. Linha velha e chá frio. Ele ainda remenda?");
                l.Add("Eu me lembro de tão pouco. Mas do medo eu me lembro. Era de medo que o Véu era feito, ponto por ponto.");
                l.Add("No meu tecido não vai haver medo. Nem você. Fique quieto: eu só desfaço o que dói.");
                break;

            case "PrimeiroFio":
                if (repete) { l.Add("Um fio não se corta. Um fio se puxa. Puxe de novo, então."); break; }
                l.Add("*O fio de ouro para de subir. Pela primeira vez desde o lago, ele olha para baixo.*");
                l.Add("*Você ouve uma canção. É a mesma que a Mãe Áurea ouviu, numa noite sem lua.*");
                l.Add("Pescadores. Tecelões. Ilvane. Todos puxaram a minha ponta, e eu deixei.");
                l.Add("Nenhum perguntou o que eu tecia com eles. Você também não vai perguntar.");
                break;
        }
        return l.ToArray();
    }

    // Uma fala curta em cada troca de fase (a fase 1 já tem a fala de entrada). Linhas com '*' são narração.
    public static string[] Fase(string chave, int fase)
    {
        string s = (chave, fase) switch
        {
            ("Ferromandibula", 2) => "*A carapaça racha e cai na lama. Por baixo, a fera é só engrenagem, brasa e raiva.*",

            ("CoroDeQuartzo", 2) => "Você calou a primeira voz. As outras vão cantar mais alto.",
            ("CoroDeQuartzo", 3) => "Só resta o grave. Escute bem: é a nota que segura o céu.",

            ("MaeDasMares", 2) => "Você está fazendo barulho demais. Um deles se mexeu no sono.",
            ("MaeDasMares", 3) => "Chega. Vou soltar a maré inteira em cima de você, e eles que sonhem com isso.",

            ("Lanterneira", 2) => "Uma lanterna apagou. Mais um Tecelão perdido no breu, por sua causa.",
            ("Lanterneira", 3) => "Então que seja o escuro. Eu enxergo nele. Você não.",

            ("SineiroAfogado", 2) => "O badalo rachou. O som que sai agora vem do fundo do mar.",
            ("SineiroAfogado", 3) => "Toquem todos, sinos! Acordem quem quiser acordar!",

            ("CavaleiroDoLimiar", 2) => "Você pesa mais do que eu pensava. Acabou a cortesia: agora eu luto de verdade.",

            ("HidraDeFuligem", 2) => "*A fuligem ferve. As três cabeças sibilam juntas, e o ar da Cicatriz fica quente demais para respirar.*",
            ("HidraDeFuligem", 3) => "*A Hidra arde por dentro. O primeiro fogo da Forja Sem Sol volta a queimar nela.*",

            ("FerreiroCego", 2) => "Errei a martelada. Faz eras que não erro. Você se mexe como metal que não aceita forma.",
            ("FerreiroCego", 3) => "Vou acender a forja inteira. Se não te enxergo, queimo tudo até te achar.",

            ("RainhaMicelia", 2) => "Já lembramos do seu cheiro. Agora vamos lembrar do seu sangue.",
            ("RainhaMicelia", 3) => "Floresçam, todos. Que ele vire esporo e memória.",

            ("ArautoDaCicatriz", 2) => "Ouça! O vazio está respondendo ao meu canto!",
            ("ArautoDaCicatriz", 3) => "Já não sou o primeiro. Eles estão aqui, logo atrás de mim, no rasgo!",

            ("EclipseVivo", 2) => "Suas tochas estão acabando. Eu ainda tenho fome.",
            ("EclipseVivo", 3) => "Agora o sol inteiro é meu. Lute no escuro, se conseguir.",

            ("ColossoPetrificado", 2) => "...Rachando. A pedra... rachando. Dói... soltar.",
            ("ColossoPetrificado", 3) => "...Sem moldura. Sem tear. Só... o peso. Todo... em você.",

            ("EngrenagemPrimeva", 2) => "DENTE QUEBRADO. REDISTRIBUIR CARGA. A ENGRENAGEM CONTINUA.",
            ("EngrenagemPrimeva", 3) => "TEMPERATURA CRÍTICA. A FORJA VAI QUEIMAR O QUE FOR PRECISO.",
            ("EngrenagemPrimeva", 4) => "PROTOCOLO FINAL. SE A ENGRENAGEM PARAR, O INTRUSO PARA JUNTO.",

            ("MariposaDaVelaMorta", 2) => "Você queimou minhas asas... e a chama que sobrou é ainda mais bonita.",

            ("EscaravelhoDasAreias", 2) => "*O escaravelho larga o tear e afunda na areia. O deserto inteiro começa a se mexer.*",
            ("EscaravelhoDasAreias", 3) => "*Os fios de areia se rompem de uma vez. Sem nada para tecer, ele só quer enterrar você.*",

            ("MatriarcaDaGeada", 2) => "*O frio aperta. Até a sua respiração congela antes de sair.*",
            ("MatriarcaDaGeada", 3) => "*Ela abre a boca num grito sem som. A neve inteira obedece.*",

            ("LeviataDeCordas", 2) => "*Uma corda arrebenta. O Leviatã se debate, metade livre, metade preso, e o mar se agita com ele.*",
            ("LeviataDeCordas", 3) => "*As últimas cordas puxam o mar inteiro para o alto. Ele dança mais rápido, desesperado.*",

            ("RainhaEspelho", 2) => "Cacos novos. Cada um guarda um pedaço do seu rosto.",
            ("RainhaEspelho", 3) => "Agora sei ser você melhor do que você. Vamos ver quem é o reflexo.",

            ("CarcereiroDoVeu", 2) => "Resistência à prisão. Pena agravada.",
            ("CarcereiroDoVeu", 3) => "Acabaram as celas. Vou trancar você dentro da própria sombra.",

            ("ChagaBifronte", 2) => "Está doendo, irmão. Está doendo, irmã. Então vamos doer nele também.",

            ("SerpenteDeVidro", 2) => "Você me trincou. Pela rachadura, a luz de fora entra torta. Sinta.",
            ("SerpenteDeVidro", 3) => "Vejo o vazio de novo, inteiro, refletido em você.",

            ("AlmiranteAfogado", 2) => "Fogo à vontade! Abram todas as portinholas!",
            ("AlmiranteAfogado", 3) => "Ao fundo, então! Se eu afundo, você afunda comigo!",

            ("SenhorDaLuaRestaurado", 2) => "A CARNE SE LEMBRA DE COMO É SER DEUS. VOCÊ VAI LEMBRAR DE COMO É SER PÓ.",

            ("EstrelaDevoradora", 2) => "*A luz da estrela engrossa. Ela mastiga o ar, e pedaços de céu caem dela.*",
            ("EstrelaDevoradora", 3) => "*Ela começa a se partir. Os fragmentos ainda têm fome, cada um por conta própria.*",
            ("EstrelaDevoradora", 4) => "*O que sobra da estrela é só boca. Ela já não procura: ela persegue.*",

            ("Fiandeiros", 2) => "Irmã, ele não é fio solto. É nó.",
            ("Fiandeiros", 3) => "Nó a gente não desata. Corta junto com o pano!",
            ("FiandeirosIrma", 2) => "Então eu desfio ele, irmão. Ponto por ponto.",
            ("FiandeirosIrma", 3) => "Nada de cuidado agora. Rasga!",

            ("JuizSemFio", 2) => "PRIMEIRA PROVA ACEITA. A ACUSAÇÃO TEM MAIS A APRESENTAR.",
            ("JuizSemFio", 3) => "O RÉU INSISTE. A CORTE SUSPENDE A CLEMÊNCIA.",
            ("JuizSemFio", 4) => "SENTENÇA: DESFIAMENTO. CUMPRA-SE.",

            ("TeceloaSemRosto", 2) => "Você puxou um ponto meu. Sinto um rasgo onde antes havia um rosto.",
            ("TeceloaSemRosto", 3) => "Lembrei de mais uma coisa: o nome do Oren. Isso dói. Por que isso dói?",
            ("TeceloaSemRosto", 4) => "Chega de lembrar. Vou desfazer tudo, até o meu próprio tecido.",

            ("PrimeiroFio", 2) => "*O fio se estica até ranger. Algo do outro lado do Véu puxa de volta.*",
            ("PrimeiroFio", 3) => "Você puxa com força. Os pescadores também puxaram. Veja onde estão.",
            ("PrimeiroFio", 4) => "Ilvane me teceu um corpo para eu caber no mundo. Agora eu o desfaço para caber em você.",
            ("PrimeiroFio", 5) => "Sou a primeira ponta e a última. Puxe, então. Puxe até o fim.",
            _ => null,
        };
        return s == null ? System.Array.Empty<string>() : new[] { s };
    }

    // Falas de momentos que não são troca de fase (a Chaga perdendo cabeças, metades se juntando...).
    // A cabeça roxa é o irmão (a corrupção), a rubra é a irmã (o carmim).
    public static string[] Momento(string chave) => chave switch
    {
        "ChagaCortaRoxa" => new[]
        {
            "*A cabeça roxa tomba, mas a corrupção não morre: uma metade roxa se arranca do toco e cai rosnando.*",
            "Irmão! Você o arrancou de mim... Agora o carmim corre sem freio!",
        },
        "ChagaCortaRubra" => new[]
        {
            "*A cabeça rubra tomba, mas o carmim não seca: uma metade rubra se arranca do toco e cai sangrando.*",
            "Irmã! Você a arrancou de mim... A corrupção não tem mais quem a segure!",
        },
        "ChagaChamaRoxa" => new[] { "Irmã, estou indo! Junte a sua carne à minha!" },
        "ChagaChamaRubra" => new[] { "Irmão, espere por mim! Ainda dá para costurar!" },
        "ChagaSozinhaRoxa" => new[] { "Ela se foi antes de mim. Então eu termino isto sozinho." },
        "ChagaSozinhaRubra" => new[] { "Ele se foi antes de mim. Então eu sangro sozinha até o fim." },
        "ChagaJunta" => new[]
        {
            "*As duas metades se costuram num nó de carne roxa e rubra que gira sem parar.*",
            "Juntos de novo, irmã. Juntos de novo, irmão. Agora ninguém nos separa.",
        },
        _ => System.Array.Empty<string>(),
    };

    public static string[] Morte(string chave)
    {
        switch (chave)
        {
            case "Ferromandibula":
                return new[]
                {
                    "*A carapaça se abre como uma porta velha. Lá dentro, enrolado num osso, um fio dourado se apaga.*",
                    "*Atrás da fera, a lama escorre para dentro de um poço de pedra. Algo lá embaixo toca um sino.*",
                };
            case "MariposaDaVelaMorta":
                return new[]
                {
                    "A vela... ainda está acesa? Então alguém ainda vigia o Véu.",
                    "Eu só queria me aquecer. Lá fora é tão frio.",
                };
            case "EscaravelhoDasAreias":
                return new[]
                {
                    "*A teia de areia desaba. No meio dela fica um desenho que você já viu: o mesmo dos fios no céu.*",
                };
            case "CoroDeQuartzo":
                return new[]
                {
                    "Silêncio... então é assim que soa.",
                    "Que estranho. O céu continua lá em cima. Talvez a nossa canção nunca tenha segurado nada.",
                    "Ou talvez segure só um pouco menos agora. Escute o Véu, viajante. Ele range.",
                };
            case "MaeDasMares":
                return new[]
                {
                    "A água... está descendo. Ouço os sinos acordando.",
                    "Perdoem-me, meus dormentes. Eu segurei o quanto pude.",
                };
            case "Lanterneira":
                return new[]
                {
                    "As lanternas... abra-as. Deixe-os ir.",
                    "Faz tanto tempo que não vejo o escuro sem medo.",
                };
            case "SineiroAfogado":
                return new[]
                {
                    "O último sino... toque você.",
                    "Quando eles acordarem, diga que o sineiro ficou até o fim.",
                };
            case "MatriarcaDaGeada":
                return new[]
                {
                    "*Pela primeira vez em eras, a Matriarca uiva. O som atravessa a montanha inteira.*",
                    "*Os filhotes respondem de longe. A neve volta a estalar sob os seus pés.*",
                };
            case "LeviataDeCordas":
                return new[]
                {
                    "*As últimas cordas se partem. Por um instante, antes de afundar, o Leviatã nada livre.*",
                };
            case "CavaleiroDoLimiar":
                return new[]
                {
                    "Bom golpe. Melhor que o meu primeiro.",
                    "Vá. Quando a Parede cair, o céu vai sangrar, e tudo o que eles prenderam vai olhar para você.",
                    "Faça valer o rasgo.",
                };
            case "RainhaEspelho":
                return new[]
                {
                    "Rachada... finalmente, nenhum reflexo.",
                    "Na última noite ela chorou diante de mim. Foi a última vez que alguém a viu com rosto.",
                };
            case "CarcereiroDoVeu":
                return new[]
                {
                    "As chaves... fique com elas.",
                    "Cuidado com o que caiu do céu. Nem tudo o que eu prendi era bicho.",
                };
            case "HidraDeFuligem":
                return new[]
                {
                    "*A fuligem se espalha no vento. Lá embaixo, uma bigorna rachada brilha como brasa.*",
                };
            case "FerreiroCego":
                return new[]
                {
                    "A forja... continua quente? Que bom. Que bom.",
                    "A Tecelã veio buscar a última agulha. Eu não sabia o que ela ia costurar com ela. Agora sei.",
                };
            case "ChagaBifronte":
                return new[]
                {
                    "Está doendo menos, irmão.",
                    "Está fechando, irmã. Finalmente.",
                };
            case "RainhaMicelia":
                return new[]
                {
                    "Leve um esporo... para que alguém lembre.",
                    "Ilvane. Esse era o nome dela, antes de ser a Tecelã Sem Rosto. Ninguém mais lembra.",
                };
            case "ArautoDaCicatriz":
                return new[]
                {
                    "Não ouve? Do outro lado... ela está tecendo.",
                    "O Tear Vazio espera. Depois da lua.",
                };
            case "EclipseVivo":
                return new[]
                {
                    "O sol... volta? Então quem vai esconder vocês agora?",
                };
            case "SerpenteDeVidro":
                return new[]
                {
                    "Quebrada. Enfim, cega. Que alívio.",
                    "O que eu vi lá fora ainda olha para cá. Não deixe as janelas abertas.",
                };
            case "ColossoPetrificado":
                return new[]
                {
                    "...Posso... soltar?",
                    "*O Colosso abre as mãos. Pela primeira vez em mil anos, elas estão vazias.*",
                };
            case "EngrenagemPrimeva":
                return new[]
                {
                    "GIRO... FINAL. A FORJA... DESCANSA.",
                    "*Os nomes nos dentes da engrenagem esfriam um por um, até o último.*",
                };
            case "AlmiranteAfogado":
                return new[]
                {
                    "Leve o meu mapa, marujo. A borda do mundo... fica lá em cima.",
                };
            case "SenhorDaLuaRestaurado":
                return new[]
                {
                    "OS FIOS... VOCÊ OS SOLTOU... TODOS...",
                    "*Mas não é a lua que você ouve rir agora. É algo atrás dela, num tear sem fundo.*",
                };
            case "EstrelaDevoradora":
                return new[]
                {
                    "*A estrela se parte, e de dentro dela sai tudo o que ela engoliu: a luz de mil noites, de uma vez.*",
                    "*Pela cicatriz aberta dá para ver, muito longe, uma coisa que não é céu. Parece pano.*",
                };
            case "ChagaRoxaCai":
                return new[] { "Irmã... fecha a ferida por nós dois." };
            case "ChagaRubraCai":
                return new[] { "Irmão... a minha metade sarou primeiro." };
            case "FiandeiroCai":
                return new[] { "Irmã... o meu fio acabou. Costura por nós dois." };
            case "FiandeiraCai":
                return new[] { "Irmão... não deixa a Mãe ver que eu rasguei." };
            case "Fiandeiros":
                return new[]
                {
                    "A Mãe disse que no mundo novo ninguém ia ter medo. Nem a gente.",
                    "*O último Fiandeiro se desfaz em dois novelos, um de ouro e um roxo, enrolados um no outro.*",
                };
            case "JuizSemFio":
                return new[]
                {
                    "A BALANÇA... PENDEU. EM TODOS ESTES SÉCULOS, É A PRIMEIRA VEZ.",
                    "VEREDITO: O RÉU MERECE. ENCERRADA A SESSÃO.",
                    "*O martelo cai da mão de porcelana. Não faz barulho nenhum.*",
                };
            case "TeceloaSemRosto":
                return new[]
                {
                    "Ilvane. ...Ilvane. Era esse o meu nome. Eu repetia na frente do espelho.",
                    "Diga ao Oren que o nó dele segurou. E que foi presente, não castigo.",
                    "*A porcelana cai, e não há nada atrás dela. Só um fio de ouro, que sobe, e sobe, e não termina.*",
                };
            case "PrimeiroFio":
                return new[]
                {
                    "Então é isto, ter um fim. Os Tecelões pagavam cada ponto com uma lembrança. Eu guardei todas.",
                    "Fique com elas. O gosto de uma fruta. O nome de um vizinho. O rosto de Ilvane.",
                    "*O Primeiro Fio se desfaz em luz. Lá embaixo o Véu continua inteiro, e agora quem o segura é quem vive debaixo dele.*",
                };
        }
        return System.Array.Empty<string>();
    }
}
