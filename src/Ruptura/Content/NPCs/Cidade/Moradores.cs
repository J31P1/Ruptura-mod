using System.Collections.Generic;
using Ruptura.Common.Historia;
using Ruptura.Common.Systems;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes.Itens;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Cidade;

// 0.8.0j: os moradores do plano (o Cartógrafo fica em Cartografo.cs). Cada um chega depois de um marco, conta um
// pedaço da história nas falas, vende itens do jogo-base e uma vitrine do catálogo do mod que cresce com a
// progressão, e se defende arremessando um projétil do jogo-base.

// A Costureira de Retalhos: visuais, enfeites e mascotes. Conta do Sonho Afogado e dos sonhadores.
[AutoloadHead]
public class Costureira : MoradorBase
{
    protected override string[] Nomes => new[] { "Benedita", "Clotilde", "Leopoldina", "Matilde", "Rosalva" };
    protected override bool Chega() => FalasChefes.Feito("MariposaDaVelaMorta");
    protected override int Projetil => ProjectileID.ThrowingKnife;
    protected override int DanoBase => 14;

    protected override string[] FalasPt => new[]
    {
        "Cada retalho deste vestido veio de um sonho que alguém esqueceu ao acordar.",
        "Lá embaixo, no Sonho Afogado, eles dormem de mãos dadas. Se um acorda, a costura do céu solta um ponto.",
        "A Mariposa comia as velas dos vigias. Agora que ela se foi, eu posso costurar à noite outra vez.",
        "Um visual novo para cada chefe que você derrubar. É justo: você está vestindo a história deles.",
        "Não puxe esse fio solto da sua manga. Às vezes o mundo inteiro vem junto.",
    };

    protected override string[] FalasEn => new[]
    {
        "Every patch on this dress came from a dream someone forgot when they woke up.",
        "Down in the Drowned Dream they sleep holding hands. If one wakes, the sky's seam loses a stitch.",
        "The Moth ate the watchmen's candles. Now that it's gone, I can sew at night again.",
        "A new look for every boss you bring down. Fair enough: you are wearing their story.",
        "Don't pull that loose thread on your sleeve. Sometimes the whole world comes with it.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.Silk);
        loja.Add(ItemID.RedDye);
        loja.Add(ItemID.YellowDye);
        loja.Add(ItemID.GreenDye);
        loja.Add(ItemID.BlueDye);
        loja.Add(ItemID.PurpleDye);
        loja.Add(ItemID.PinkDye);
        loja.Add(ItemID.BlackDye);
        loja.Add(ItemID.SilverDye);
    }

    protected override bool Candidato(DefItem d) => d.Tipo is Tipo.Cosmetico or Tipo.Mascara or Tipo.Mascote;
    protected override string Chave(DefItem d) => d.Origem + "/" + d.Tipo + "/" + d.Familia;
}

// O Aprendiz da Forja: armas das 8 classes, munição e uma arma da semana pela metade do preço.
// Conta da Forja Sem Sol, do Ferreiro Cego e da agulha gigante.
[AutoloadHead]
public class Aprendiz : MoradorBase
{
    protected override string[] Nomes => new[] { "Tonico", "Juca", "Zeca", "Bento", "Caio" };
    protected override bool Chega() => FalasChefes.Feito("Ferromandibula");
    protected override int Projetil => ProjectileID.MechanicWrench;
    protected override int DanoBase => 18;
    protected override float Recuo => 5f;
    protected override float Gravidade => 2f;

    protected override string[] FalasPt => new[]
    {
        "Fui aprendiz do Ferreiro Cego. Ele ouvia o metal e dizia onde a agulha ia quebrar.",
        "A Forja Sem Sol não tem dia. O fogo de lá foi aceso antes do primeiro amanhecer.",
        "Dizem que a maior agulha do Véu ainda está lá, enfiada no céu, esperando alguém puxar a linha.",
        "A Ferromandíbula era sucata nossa. Alguém da Forja costurou aquela fera ao pântano.",
        "Toda arma que vendo foi testada. Quase todas no próprio aprendiz.",
        "Uma arma da vitrine sai pela metade do preço. Troca toda semana, então não demore.",
    };

    protected override string[] FalasEn => new[]
    {
        "I was apprentice to the Blind Smith. He listened to the metal and knew where a needle would snap.",
        "The Sunless Forge has no day. Its fire was lit before the first dawn.",
        "They say the Veil's largest needle is still up there, stuck in the sky, waiting for someone to pull the thread.",
        "Rustjaw was our scrap. Someone from the Forge stitched that beast to the swamp.",
        "Every weapon I sell has been tested. Almost all of them on the apprentice.",
        "One weapon on display goes for half price. It changes every week, so don't wait.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.WoodenArrow);
        loja.Add(ItemID.MusketBall);
        loja.Add(ItemID.FlamingArrow, Quando("DepoisDoOlho", () => NPC.downedBoss1));
        loja.Add(ItemID.SilverBullet, Quando("Hardmode", () => Main.hardMode));
    }

    // uma arma comum de cada classe e origem
    protected override bool Candidato(DefItem d) => d.Tipo == Tipo.Arma && d.Nivel == 0;
    protected override string Chave(DefItem d) => d.Origem + "/" + d.Grupo;

    // a arma da semana: uma das armas à venda custa a metade, e a escolhida troca a cada 7 amanheceres
    public override void ModifyActiveShop(string shopName, Item[] items)
    {
        var armas = new List<int>();
        for (int i = 0; i < items.Length; i++)
        {
            Item it = items[i];
            if (it.IsNull || it.IsAir) continue;
            if (ModContent.GetModItem(it.type) is ItemGerado g && g.D.Tipo == Tipo.Arma) armas.Add(i);
        }
        if (armas.Count == 0) return;
        int semana = MoradoresSystem.Dias / 7;
        int k = (int)((uint)(Main.worldID * 31 + semana * 7919) % (uint)armas.Count);
        Item escolhida = items[armas[k]];
        escolhida.shopCustomPrice = System.Math.Max(1, escolhida.value / 2);
    }
}

// A Mascate do Vazio: acessórios, com metade do estoque trocando a cada dia. Conta do Vazio e do que desce do céu.
[AutoloadHead]
public class Mascate : MoradorBase
{
    protected override string[] Nomes => new[] { "Zuleica", "Odete", "Nadir", "Irene", "Sálvia" };
    protected override bool Chega() => Progresso.AlgumEvento();
    protected override int Projetil => ProjectileID.Shuriken;
    protected override int DanoBase => 16;
    protected override int Vitrine => 30;

    protected override string[] FalasPt => new[]
    {
        "Compro o que cai do céu. Quase tudo o que cai do céu é bom de vender. Quase.",
        "Do outro lado do Véu não há nada. Nem escuro. O Vazio é só o lugar onde ninguém costurou.",
        "Metade do estoque muda todo dia. A outra metade tem medo de mim.",
        "Quando uma estrela cai devagar demais, não toque nela. Aquilo não é estrela.",
        "Já vendi um amuleto para um Tecelão. Ele pagou com um pedaço do próprio nome.",
    };

    protected override string[] FalasEn => new[]
    {
        "I buy whatever falls from the sky. Almost everything that falls from the sky sells well. Almost.",
        "On the other side of the Veil there is nothing. Not even dark. The Void is just where no one stitched.",
        "Half my stock changes every day. The other half is afraid of me.",
        "When a star falls too slowly, don't touch it. That is not a star.",
        "I once sold an amulet to a Weaver. He paid with a piece of his own name.",
    };

    protected override bool Candidato(DefItem d) => d.Tipo == Tipo.Acessorio && d.Nivel == 0;
    protected override string Chave(DefItem d) => d.Origem + "/" + d.Familia;
}

// A Fiandeira Velha: materiais dos chefes vencidos, as invocações dos chefes já vencidos e o tear.
// Conta do Tear Vazio, de Ilvane e dos Fiandeiros.
[AutoloadHead]
public class Fiandeira : MoradorBase
{
    protected override string[] Nomes => new[] { "Aurora", "Filomena", "Celeste", "Graça", "Iolanda" };
    protected override bool Chega() => RupturaWorldSystem.DownedMae;
    protected override int Projetil => ProjectileID.ClothiersCurse;
    protected override int DanoBase => 16;
    protected override int Vitrine => 10;
    protected override int Rodando => 4;

    protected override string[] FalasPt => new[]
    {
        "Ilvane tecia mais rápido que todos nós. Um dia teceu tão rápido que o rosto dela ficou no tear.",
        "O Tear Vazio não está vazio. Está esperando alguém sentar nele.",
        "Os Fiandeiros são dois irmãos que cortam o que sobra. Eu fui a primeira coisa que eles acharam que sobrava.",
        "Traga o que os chefes deixam cair. Fio bom não se joga fora.",
        "Toda invocação que vendo é um nó que eu desfaço. Cuidado com o que ela puxa de volta.",
    };

    protected override string[] FalasEn => new[]
    {
        "Ilvane wove faster than all of us. One day she wove so fast her face stayed on the loom.",
        "The Empty Loom isn't empty. It is waiting for someone to sit at it.",
        "The Spinners are two siblings who cut what is left over. I was the first thing they thought was left over.",
        "Bring me what the bosses drop. Good thread is never thrown away.",
        "Every summoning I sell is a knot I untie. Careful with what it pulls back.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.Loom);
        // a invocação de cada chefe do mod, depois que ele cai neste mundo
        foreach (ModItem m in Mod.GetContent<ModItem>())
        {
            if (m is not InvocacaoChefe inv) continue;
            ModNPC chefe = ModContent.GetModNPC(inv.Chefe);
            if (chefe == null) continue;
            string nome = chefe.Name;
            loja.Add(m.Type, Quando("ChefeVencido", () => FalasChefes.Feito(nome)));
        }
    }

    protected override bool Candidato(DefItem d) => d.Tipo is Tipo.Material or Tipo.Barra or Tipo.Minerio;
}

// A Sineira: instrumentos, sinos e poções. Conta dos sinos que mantinham os Tecelões dormindo.
[AutoloadHead]
public class Sineira : MoradorBase
{
    protected override string[] Nomes => new[] { "Clara", "Glória", "Ester", "Lúcia", "Íris" };
    protected override bool Chega() => FalasChefes.Feito("SineiroAfogado");
    protected override int Projetil => ProjectileID.QuarterNote;
    protected override int DanoBase => 14;
    protected override float Recuo => 9f;

    protected override string[] FalasPt => new[]
    {
        "Os sinos não acordavam os Tecelões. Eles faziam os Tecelões continuarem dormindo.",
        "Cada badalada é um ponto no ar. Se você tocar errado, o ponto solta.",
        "O Sineiro era meu mestre. Ele tocou até a água subir acima do campanário.",
        "Um sino bem tocado empurra mais que qualquer espada. Quer ver?",
        "Quando o mundo fica quieto demais, é porque alguém parou de tocar.",
    };

    protected override string[] FalasEn => new[]
    {
        "The bells did not wake the Weavers. They kept the Weavers asleep.",
        "Every toll is a stitch in the air. Ring it wrong and the stitch comes loose.",
        "The Bellringer was my master. He rang until the water rose above the belfry.",
        "A well-rung bell pushes harder than any sword. Want to see?",
        "When the world gets too quiet, it means someone stopped ringing.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.Bell);
        loja.Add(ItemID.Harp, Quando("Hardmode", () => Main.hardMode));
    }

    protected override bool Candidato(DefItem d) => d.Familia == Familia.Instrumento || d.Tipo == Tipo.Pocao;
}

// O Faroleiro: pesca, poções de mergulho e armas e acessórios do mar. Conta do mar, da Mãe das Marés e do Almirante.
[AutoloadHead]
public class Faroleiro : MoradorBase
{
    protected override string[] Nomes => new[] { "Damião", "Lauro", "Teodoro", "Nestor", "Gaspar" };
    protected override bool Chega() => FalasChefes.Feito("LeviataDeCordas");
    protected override int Projetil => ProjectileID.JavelinFriendly;
    protected override int DanoBase => 20;
    protected override float Recuo => 5f;
    protected override float Velocidade => 11f;
    protected override float Gravidade => 2f;
    protected override int Vitrine => 20;

    protected override string[] FalasPt => new[]
    {
        "Meu farol não aponta para o porto. Aponta para onde o mar acaba.",
        "A Mãe das Marés Paradas segurava a água para os sonhadores não acordarem. Agora a maré anda de novo.",
        "O Almirante Afogado navegou até a borda do Véu. O mar devolveu o navio, mas não do jeito que ele saiu.",
        "Aquele Leviatã puxou marés por mil anos preso em cordas. Cortar as cordas foi a única bondade que ele conheceu.",
        "Isca boa, vara firme e uma poção para respirar debaixo d'água. O resto é paciência.",
    };

    protected override string[] FalasEn => new[]
    {
        "My lighthouse doesn't point to the harbor. It points to where the sea ends.",
        "The Mother of Still Tides held the water so the dreamers wouldn't wake. Now the tide moves again.",
        "The Drowned Admiral sailed to the edge of the Veil. The sea gave the ship back, but not the way it left.",
        "That Leviathan pulled tides for a thousand years, tied in strings. Cutting them was the only kindness it ever knew.",
        "Good bait, a steady rod and a potion to breathe underwater. The rest is patience.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.WoodFishingPole);
        loja.Add(ItemID.ReinforcedFishingPole);
        loja.Add(ItemID.ApprenticeBait);
        loja.Add(ItemID.JourneymanBait);
        loja.Add(ItemID.MasterBait, Quando("Hardmode", () => Main.hardMode));
        loja.Add(ItemID.GillsPotion);
        loja.Add(ItemID.FlipperPotion);
        loja.Add(ItemID.SonarPotion);
        loja.Add(ItemID.FishingPotion);
        loja.Add(ItemID.CratePotion);
    }

    protected override bool Candidato(DefItem d) =>
        (d.Tipo == Tipo.Arma || d.Tipo == Tipo.Acessorio) && d.Nivel == 0
        && d.Origem is Origem.MaeDasMaresParadas or Origem.LeviataDeCordas or Origem.AlmiranteAfogado or Origem.SonhoAfogado;
    protected override string Chave(DefItem d) => d.Origem + "/" + d.Tipo + "/" + d.Grupo + "/" + d.Familia;
}

// O Chaveiro: chaves, baús e os itens que começam os eventos já vencidos. Foi ajudante do Carcereiro do Véu.
[AutoloadHead]
public class Chaveiro : MoradorBase
{
    protected override string[] Nomes => new[] { "Elias", "Severino", "Otávio", "Horácio", "Cândido" };
    protected override bool Chega() => FalasChefes.Feito("CarcereiroDoVeu");
    protected override int Projetil => ProjectileID.PoisonedKnife;
    protected override int DanoBase => 22;

    protected override string[] FalasPt => new[]
    {
        "Fui ajudante do Carcereiro do Véu. Eu polia as gaiolas de luz; ele escolhia quem entrava.",
        "Nem tudo o que estava preso lá em cima era bicho. Algumas gaiolas falavam.",
        "Uma gaiola nunca foi aberta. A chave dela eu joguei no mar, por ordem dele.",
        "Toda fechadura tem uma história. Eu vendo as chaves, a história fica por sua conta.",
        "Se ouvir correntes no céu à noite, não responda. Elas aprendem nomes.",
    };

    protected override string[] FalasEn => new[]
    {
        "I was the Veil Jailer's helper. I polished the cages of light; he chose who went in.",
        "Not everything locked up there was a beast. Some cages talked.",
        "One cage was never opened. I threw its key into the sea, on his orders.",
        "Every lock has a story. I sell the keys, the story is up to you.",
        "If you hear chains in the sky at night, don't answer. They learn names.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.Chest);
        loja.Add(ItemID.GoldChest, Quando("DepoisDoEsqueletron", () => NPC.downedBoss3));
        loja.Add(ItemID.GoldenKey, Quando("DepoisDoEsqueletron", () => NPC.downedBoss3));
        loja.Add(ItemID.GoblinBattleStandard, Quando("DepoisDosGoblins", () => NPC.downedGoblins));
        loja.Add(ItemID.PirateMap, Quando("DepoisDosPiratas", () => NPC.downedPirates && Main.hardMode));
        loja.Add(ItemID.SnowGlobe, Quando("DepoisDaLegiao", () => NPC.downedFrost && Main.hardMode));
        loja.Add(ItemID.BloodMoonStarter, Quando("DepoisDoOlho", () => NPC.downedBoss1));
        loja.Add(ItemID.PumpkinMoonMedallion, Quando("DepoisDoRei", () => NPC.downedHalloweenKing));
        loja.Add(ItemID.NaughtyPresent, Quando("DepoisDaRainhaDoGelo", () => NPC.downedChristmasIceQueen));
        loja.Add(ItemID.SolarTablet, Quando("DepoisDoGolem", () => NPC.downedGolemBoss));
    }
}

// A Herbolária do Pântano: sementes, poções, comida e as armas de cura do Paladino.
// Conta do Pântano de Ferrugem, da Chaga e da Micélia.
[AutoloadHead]
public class Herbolaria : MoradorBase
{
    protected override string[] Nomes => new[] { "Jurema", "Iara", "Açucena", "Florinda", "Hortência" };
    protected override bool Chega() => MoradoresSystem.VisitouPantano;
    protected override int Projetil => ProjectileID.ToxicFlask;
    protected override int DanoBase => 16;
    protected override float Gravidade => 2f;

    protected override string[] FalasPt => new[]
    {
        "A ferrugem do pântano não é só ferro. É a casca de uma ferida que os Tecelões nunca fecharam.",
        "A Chaga tem duas bocas e uma dor só. Corrupção de um lado, carmim do outro.",
        "Os cogumelos da Rainha Micélia lembram de tudo. Não coma os que sussurram.",
        "Planto as sementes de dia e colho de noite. Algumas preferem ser colhidas.",
        "Um frasco meu cura quase tudo. O outro frasco é para quem me irrita.",
    };

    protected override string[] FalasEn => new[]
    {
        "The swamp's rust isn't just iron. It is the scab of a wound the Weavers never closed.",
        "The Wound has two mouths and one pain. Corruption on one side, crimson on the other.",
        "The Mycelium Queen's mushrooms remember everything. Don't eat the ones that whisper.",
        "I plant seeds by day and harvest by night. Some prefer to be harvested.",
        "One of my flasks cures almost anything. The other flask is for whoever annoys me.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.DaybloomSeeds);
        loja.Add(ItemID.BlinkrootSeeds);
        loja.Add(ItemID.MoonglowSeeds);
        loja.Add(ItemID.WaterleafSeeds);
        loja.Add(ItemID.DeathweedSeeds);
        loja.Add(ItemID.ShiverthornSeeds);
        loja.Add(ItemID.FireblossomSeeds);
        loja.Add(ItemID.LesserHealingPotion);
        loja.Add(ItemID.HealingPotion, Quando("Hardmode", () => Main.hardMode));
    }

    protected override bool Candidato(DefItem d) =>
        d.Tipo == Tipo.Comida || (d.Grupo == Grupo.Paladino && d.Tipo == Tipo.Arma && d.Nivel == 0);
    protected override string Chave(DefItem d) => d.Tipo == Tipo.Comida ? d.Id : "paladino/" + d.Origem;
}
