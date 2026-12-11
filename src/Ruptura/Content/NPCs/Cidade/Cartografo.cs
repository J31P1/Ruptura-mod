using Ruptura.Content.Fendas;
using Ruptura.Content.Gerados;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Cidade;

// O Cartógrafo: o primeiro morador do mod (o piloto da 0.8.0), agora com sprite próprio e a loja do plano: mapas e
// ganchos, as Fendas das dimensões e os altares onde elas pousam, cada par liberado no mesmo marco do templo da sua
// dimensão. As chaves continuam tendo que ser conquistadas.
[AutoloadHead]
public class Cartografo : MoradorBase
{
    protected override string[] Nomes => new[] { "Anselmo", "Tibério", "Olavo", "Baltazar", "Quirino" };

    // chega depois do Olho de Cthulhu
    protected override bool Chega() => NPC.downedBoss1;
    protected override int Projetil => ProjectileID.ThrowingKnife;
    protected override int DanoBase => 16;
    protected override int Vitrine => 16;

    protected override string[] FalasPt => new[]
    {
        "Todo mapa mente um pouco. Os meus mentem menos.",
        "Há lugares onde o mundo é mais fino. Eu marco esses com tinta vermelha.",
        "Se encontrar um poço que não reflete o céu, me avise. Quero desenhar.",
        "Conforme o mundo avança, surgem templos acima das nuvens, com altares de ouro. Uma Fenda posta num deles acha o caminho sozinha.",
        "Vendo as Fendas, mas as chaves você mesmo tem que conquistar. Mapa nenhum mostra atalho para isso.",
    };

    protected override string[] FalasEn => new[]
    {
        "Every map lies a little. Mine lie less.",
        "There are places where the world is thinner. I mark those in red ink.",
        "If you find a well that doesn't reflect the sky, tell me. I want to draw it.",
        "As the world moves on, temples with golden altars appear above the clouds. A Rift set on one finds its own way.",
        "I sell the Rifts, but the keys you have to earn yourself. No map shows a shortcut for that.",
    };

    protected override void Fixos(NPCShop loja)
    {
        loja.Add(ItemID.Rope);
        loja.Add(ItemID.GrapplingHook);
        loja.Add(ItemID.Compass);
        loja.Add(ItemID.DepthMeter);
        loja.Add(ModContent.ItemType<FendaDoSonhoItem>());
        loja.Add(ModContent.ItemType<AltarDoSonhoItem>());
        loja.Add(ModContent.ItemType<FendaDaForjaItem>(), Quando("DepoisDeUmaMaquina", () => NPC.downedMechBossAny));
        loja.Add(ModContent.ItemType<AltarDaForjaItem>(), Quando("DepoisDeUmaMaquina", () => NPC.downedMechBossAny));
        loja.Add(ModContent.ItemType<FendaDoTearItem>(), Quando("DepoisDoSenhorDaLua", () => NPC.downedMoonlord));
        loja.Add(ModContent.ItemType<AltarDoTearItem>(), Quando("DepoisDoSenhorDaLua", () => NPC.downedMoonlord));
    }

    protected override bool Candidato(DefItem d) => d.Tipo == Tipo.Gancho;
}
