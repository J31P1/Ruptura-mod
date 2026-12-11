using System.Collections.Generic;
using Ruptura.Common.Systems;
using Ruptura.Content.Items.Cadernos;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Historia;

// O presente da história: o Guia (neto dos netos dos alunos do Oren) e os outros moradores comentam
// o que o jogador já fez, o próximo passo e o último caderno lido. Os cadernos contam o passado; eles, o agora.
public class FalasNPCs : GlobalNPC
{
    static bool F(string c) => FalasChefes.Feito(c);
    static T Um<T>(IList<T> l) => l[Main.rand.Next(l.Count)];

    public override void GetChat(NPC npc, ref string chat)
    {
        string fala = npc.type switch
        {
            NPCID.Guide => Main.rand.NextBool(5, 8) ? Guia() : null,
            _ => Main.rand.NextBool(2) ? Morador(npc.type) : null,
        };
        if (!string.IsNullOrEmpty(fala)) chat = fala;
    }

    // ------------------------------------------------------------------ Guia
    static string Guia()
    {
        var leitor = Main.LocalPlayer.GetModPlayer<LeitorPlayer>();
        int r = Main.rand.Next(3);
        if (r == 1 && leitor.Ultimo > 0) return SobreLivro(leitor.Ultimo);
        if (r == 2)
        {
            string p = ProximoLivro(leitor);
            if (p != null) return p;
        }
        return Progresso();
    }

    // o próximo passo da jornada, do primeiro dia até a lua
    public static string Progresso()
    {
        if (F("SenhorDaLuaRestaurado"))
            return "Quando a lua caiu de vez, eu ouvi uma coisa que nunca tinha ouvido: um tear batendo, longe, do outro lado do céu. Meu avô chamava esse lugar de Tear Vazio. Ainda não sei como se chega lá.";
        if (NPC.downedMoonlord)
            return "O Senhor da Lua caiu, mas o corpo não descansou. Tinha fios de ouro presos nele, igual nas histórias. Se ele levantar de novo, mire no peito.";
        if (NPC.downedAncientCultist)
            return "Aquele culto rezava para a coisa presa na lua. Os pilares celestes são as últimas amarras. Quebre-os e ela desce.";
        if (NPC.downedGolemBoss && !F("ColossoPetrificado"))
            return "Quando o guardião do templo caiu, a terra tremeu até a Floresta Petrificada. Dizem que um dos gigantes de pedra abriu os olhos.";
        if (NPC.downedGolemBoss && !F("EngrenagemPrimeva"))
            return "O gigante de pedra caiu. Agora só falta o coração da Forja Sem Sol: uma engrenagem que gira sozinha desde antes de existir gente. Desligue-a com cuidado.";
        if (NPC.downedPlantBoss && !F("ArautoDaCicatriz"))
            return "Sem a Plantera segurando as raízes, a Cicatriz Celeste abriu mais. Tem uma ave lá em cima que canta para o lado de fora do céu. Não deixe ela terminar a música.";
        if (NPC.downedPlantBoss && !F("ColossoPetrificado"))
            return "Uma floresta inteira virou pedra perto daqui. As árvores parecem gente segurando alguma coisa muito pesada. As ruínas de lá guardam cadernos antigos.";
        if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3 && !F("FerreiroCego"))
            return "Com as três máquinas quebradas, a Forja Sem Sol ficou sem vigia. Lá no fundo trabalha um ferreiro cego. Dizem que ele ouve até a sua respiração.";
        if (NPC.downedMechBossAny && !F("CarcereiroDoVeu"))
            return "Quando a primeira máquina caiu, as gaiolas de luz começaram a se abrir. Tem prisioneiros fugindo pelas ruínas, e quem prendia eles está procurando um culpado na Masmorra.";
        if (NPC.downedMechBossAny && !F("HidraDeFuligem"))
            return "Na Cicatriz Celeste a fumaça criou cabeças. E perto dela há uma bigorna rachada que leva até a Forja Sem Sol. Leve resfriamento: lá dentro o calor sobe.";
        if (Main.hardMode && !F("RainhaEspelho"))
            return "O céu rasgou. Olhe para cima à noite: dá para ver fios soltos balançando. Meu avô dizia que isso ia acontecer um dia, e que quem rasgasse teria que costurar. No Consagrado há um espelho que chora.";
        if (Main.hardMode)
            return "Desde o rasgo, as velhas histórias andam pelo mundo. Leia os cadernos que achar: meu avô dizia que quem escreveu sabia de tudo.";
        if (NPC.downedBoss3 && !F("CavaleiroDoLimiar"))
            return "Antes de descer até a Parede, alguém vai querer te pesar. Um cavaleiro de armadura velha aparece nas noites, na superfície. Ele não é mau. Só é teimoso.";
        if (NPC.downedBoss3 && !F("Lanterneira"))
            return "Agora que o velho da Masmorra descansou, as lanternas lá dentro acenderam sozinhas. Tem alguém lá embaixo cuidando dos mortos.";
        if (NPC.downedBoss3 && F("CavaleiroDoLimiar"))
            return "Você passou pelo Cavaleiro. A Parede está lá embaixo, segurando o céu pela ponta. Pense bem antes de cortar. Ou não pense: o meu avô também nunca pensava.";
        if ((NPC.downedBoss2) && !F("MaeDasMares"))
            return "No Pântano de Ferrugem tem um poço antigo. Agora que a terra podre perdeu o coração, dá para descer nele. Lá embaixo há uma cidade afogada onde a chuva cai para cima.";
        if (NPC.downedBoss2 && !F("SineiroAfogado"))
            return "Os sinos do Sonho Afogado continuam tocando. Quem toca está esperando alguém que acorde os dorminhocos. Talvez você.";
        if (NPC.downedBoss1 && !F("CoroDeQuartzo"))
            return "Há grutas de cristal que cantam, o Geodo Uivante. Escute o compasso: as notas machucam se você estiver fora do ritmo.";
        if (NPC.downedBoss1 && !F("EscaravelhoDasAreias"))
            return "Debaixo do deserto, alguma coisa tece armadilhas com areia. Leve algo para cavar e não fique parado em cima dos fios.";
        if (F("Ferromandibula"))
            return "A fera do pântano tinha a marca da Forja? Então as histórias do meu avô sobre os Tecelões eram verdade. Ele dizia que alguém remenda o céu de madrugada.";
        if (NPC.downedSlimeKing && !F("MariposaDaVelaMorta"))
            return "Já reparou que nas noites com muitas tochas aparece uma mariposa enorme? Ela vem pela luz. Apagar as tochas deixa ela fraca, mas aí você não enxerga nada.";
        return Um(new[]
        {
            "Meu avô dizia que o céu é um pano velho e que alguém passa a noite remendando. Bobagem de velho... eu acho.",
            "Viu o pântano enferrujado? Tem uma fera de sucata morando lá. Prepare-se antes de mexer na lama.",
            "Se achar um caderno velho num baú, guarde. Na minha família sempre se falou de um tal Remendeiro que escrevia tudo.",
        });
    }

    // comentário do Guia sobre o último caderno lido
    static readonly string[] Comentarios =
    {
        "Oren... é o nome que o meu avô dizia! O Remendeiro. Eu achava que era invenção.",
        "Um tempo em que apagavam as luzes para não serem vistos. Agora entendo por que o meu avô dormia de vela apagada.",
        "Um fio que cai do céu e ninguém pergunta o preço. Nada é de graça, nem fio dourado.",
        "Uma cidade inteira só para dormir. Dá até inveja, mas eu não queria acordar com a chuva subindo.",
        "\"Toda canção que não para vira prisão para quem canta.\" Vou lembrar disso da próxima vez que o Bardo vier tocar aqui.",
        "Um ferreiro que deu os olhos ao fogo para enxergar melhor. Que tipo de gente eram esses Tecelões?",
        "Cada ponto custava uma memória. Eles esqueceram tanto para que a gente pudesse viver em paz. Ou com medo, depende de quem conta.",
        "Então a Cicatriz no céu foi um erro de costura. Isso explica a ave gritando lá em cima.",
        "Gaiolas de luz penduradas no céu, e a maior delas era a própria lua. Eu nunca mais vou olhar para a lua do mesmo jeito.",
        "A Parede segura o céu pela ponta... E você quer cortar. Eu só vou ficar aqui, bem longe.",
        "Uma tecelã que carregava luz para os mortos. Se for à Masmorra, leve tochas. Por respeito.",
        "Ilvane. Repetia o nome para não esquecer. Às vezes eu faço isso com o nome dos moradores daqui.",
        "O Véu prende a gente também? Eu sempre achei que ele nos protegia. Agora não sei mais o que achar.",
        "A agulha gigante caiu e a Forja ficou ligada até hoje. Alguém devia ter apagado a luz ao sair.",
        "Ela tirou o rosto para esquecer. Eu não sei se sinto medo ou pena dela.",
        "Os Tecelões estão dormindo lá embaixo, segurando o céu com sonhos. Fale baixo quando passar pela cidade afogada.",
        "Viver enquanto o Véu viver... Será que o Oren ainda anda por aí?",
        "Os Guias são netos dos netos dos alunos dele. Então eu sou... aluno do Oren, de certa forma. Que estranho.",
        "O Véu está cansado. Eu também estaria, depois de tantas eras.",
        "Ele viu você chegar, no primeiro dia. Ele viu nós dois perto da fogueira. E deixou tudo isto para você.",
    };

    static string SobreLivro(int n) => Comentarios[System.Math.Clamp(n, 1, Livros.Total) - 1];

    // aponta o próximo caderno que o jogador ainda não leu e que a história já liberou
    static string ProximoLivro(LeitorPlayer leitor)
    {
        for (int n = 1; n <= Livros.Total; n++)
        {
            if (leitor.JaLeu(n) || !LivrosNoMundo.Liberado(n)) continue;
            int lidos = leitor.Quantos();
            string inicio = lidos == 0 ? "Você ainda não leu nenhum caderno do Remendeiro." : "Você já leu " + lidos + " dos " + Livros.Total + " cadernos.";
            return inicio + " O de número " + n + ", \"" + Livros.Titulos[n - 1] + "\", costuma estar em algum baú perto de " + Livros.Lugar[n - 1] +
                ". Livros de estante às vezes escondem um também.";
        }
        if (leitor.Quantos() >= Livros.Total)
            return "Você leu todos os cadernos. Sabe mais sobre o céu do que qualquer Guia antes de mim.";
        return null;
    }

    // ------------------------------------------------------------------ outros moradores
    static string Morador(int tipo)
    {
        switch (tipo)
        {
            case NPCID.Merchant:
                return "Um viajante cansado passou por aqui no primeiro dia. Disse que se chamava Oren. Não quis comprar nada, só pediu um carretel de linha.";
            case NPCID.Nurse:
                return F("CarcereiroDoVeu")
                    ? "As marcas de corrente nos pulsos sumiram dos meus pacientes. Seja lá quem prendia eles, parou."
                    : NPC.downedMechBossAny ? "Tem gente chegando com marcas de corrente de luz nos pulsos. Dizem que é obra de um carcereiro na Masmorra." : null;
            case NPCID.Wizard:
                return Main.hardMode
                    ? "Sinto magia de fio no ar desde que a Parede caiu. Os Tecelões não usavam feitiço; usavam paciência. É bem mais assustador."
                    : null;
            case NPCID.Clothier:
                return F("RainhaEspelho")
                    ? "Sonhei com uma mulher de máscara de porcelana me ensinando um ponto de costura que não existe. Acordei com os dedos sangrando."
                    : "Eu costuro roupa; os Tecelões costuravam o céu. Às vezes sinto que o meu velho mestre da Masmorra sabia mais disso do que dizia.";
            case NPCID.Mechanic:
                return F("EngrenagemPrimeva")
                    ? "Você desligou a Engrenagem Primeva? Uma máquina que girou sozinha por eras... Espero que tenha guardado um dente dela para mim."
                    : Main.hardMode ? "Uma engrenagem que gira sozinha, sem vapor nem fio? Eu daria tudo para ver o coração da Forja Sem Sol." : null;
            case NPCID.Dryad:
                return Main.hardMode
                    ? "O mundo respira diferente desde o rasgo. A terra lembra do nó de carne. Ela nunca gostou daquilo."
                    : "As raízes contam histórias de gente que costurava o céu com fio de ouro. As raízes também contam que doía.";
            case NPCID.Demolitionist:
                return F("Ferromandibula")
                    ? "A Ferromandíbula? Enferrujada por fora, pólvora velha por dentro. Respeito uma fera assim."
                    : "Ouvi barulho de metal mastigando metal lá no pântano. Se for lá, me traga sucata.";
            case NPCID.Angler:
                return F("LeviataDeCordas")
                    ? "Você soltou o peixe das cordas? Que desperdício! Eu ia pescar ele com a minha vara nova."
                    : "Vi um peixe GIGANTE preso em cordas no mar! Ninguém acredita em mim! As cordas desciam do céu!";
            case NPCID.Painter:
                return "Vi um mural numa ruína: gente dormindo no fundo de um lago, e uma mulher de pé com uma agulha. Pintura triste. Bonita, mas triste.";
            case NPCID.Steampunker:
                return Main.hardMode ? "A Forja Sem Sol tem esteiras que andam sozinhas há eras. Se eu conseguisse uma peça daquelas..." : null;
            case NPCID.Cyborg:
                return NPC.downedPlantBoss ? "Meus sensores captam uma frequência vinda de trás da lua. Ritmo regular. Parece um tear." : null;
            case NPCID.Truffle:
                return F("RainhaMicelia")
                    ? "Os esporos da Rainha ainda falam comigo. Repetem um nome que não é de ninguém daqui: Ilvane."
                    : "Os cogumelos daqui lembram de coisas. Coisas velhas, de antes do céu ser fechado.";
            case NPCID.WitchDoctor:
                return "No templo da selva há um guardião de pedra. Mais velhos que ele, só os gigantes que seguravam o céu na Floresta Petrificada.";
            case NPCID.ArmsDealer:
                return F("AlmiranteAfogado")
                    ? "Os canhões daquele navio fantasma eram de antes de qualquer pólvora que eu conheço. Que almirante era aquele?"
                    : null;
            case NPCID.DyeTrader:
                return "Fio de ouro dos Tecelões não aceita tinta nenhuma. Já tentei. Ele brilha mais forte quando você tenta.";
            case NPCID.Stylist:
                return F("RainhaEspelho") ? "Desde que você quebrou aquele espelho, nenhum espelho daqui mostra a minha franja direito." : null;
            case NPCID.Princess:
                return "Uma princesa sem coroa e uma tecelã sem rosto. Eu prefiro a minha história.";
        }
        return null;
    }
}
