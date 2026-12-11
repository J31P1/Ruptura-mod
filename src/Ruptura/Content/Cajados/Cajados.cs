using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.Miticos;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Cajados;

// 0.7.1: um cajado de invocação por chefe. Cada um chama uma versão pequena do próprio chefe, desenhada da folha
// de animação dele, com um jeito de lutar tirado da luta (LacaioChefe.cs). Tudo roda no ProjServo: nenhum tipo
// novo de projétil. Os itens são instâncias de uma classe só, como os do catálogo e os míticos.
public sealed class DefCajado
{
    public readonly int Num;            // 0..27, na ordem dos chefes dos míticos
    public readonly string Id;          // CJ01 ... CJ28
    public readonly Origem Origem;
    public readonly string Chefe;       // classe do chefe que solta
    public readonly int Estagio;
    public readonly float Fator;
    public readonly string Folha;       // textura da folha de animação do chefe
    public readonly int L, A, Colunas;
    public readonly Anim Parado, Ataque;
    public readonly bool ArteEsq;       // a arte do quadro olha para a esquerda
    public readonly float Tam;          // lado maior do quadro na tela, em pixels
    public readonly string Sons;        // pasta dos sons do chefe (null: sons de arma da origem)
    // 0.7.2: lacaio de chefe terrestre anda no chão (com gravidade e pulo); o de chefe que voa em alguma fase voa
    // com os quadros dessa fase. Andar: quadros de caminhada (N = 0: usa os de parado).
    public readonly bool Terrestre;
    public readonly Anim Andar;

    public DefCajado(int num, string folha, int l, int a, int colunas, Anim parado, Anim ataque, float tam, float fator,
        bool arteEsq = false, string sons = "", bool terrestre = false, Anim andar = default)
    {
        DefMitico m = Miticos.Miticos.Todos[num * 3];
        Num = num;
        Id = $"CJ{num + 1:00}";
        Origem = m.Origem; Chefe = m.Chefe; Estagio = m.Estagio;
        Folha = folha; L = l; A = a; Colunas = colunas; Parado = parado; Ataque = ataque; Tam = tam * Regua.Lacaio; Fator = fator; ArteEsq = arteEsq;
        Sons = sons == "" ? m.Chefe : sons;
        Terrestre = terrestre; Andar = andar;
    }

    public Tema Tema => Tema.De(Origem);
    public Color Cor => Tema.Cor;

    // dano por segundo de referência de cada fase do jogo, o mesmo dos itens do catálogo
    static readonly int[] Dps = { 30, 34, 44, 54, 64, 74, 108, 138, 172, 208, 260, 330, 420, 820, 1000, 1250 };
    public int Dano => Math.Max(1, (int)(Dps[Math.Clamp(Estagio, 0, 15)] * 0.8f * Fator * ItemGerado.MultPosLua(Estagio)));
    public int Raridade => Estagio switch { <= 2 => ItemRarityID.Orange, <= 5 => ItemRarityID.LightRed, <= 7 => ItemRarityID.Pink, <= 9 => ItemRarityID.Yellow, <= 11 => ItemRarityID.Cyan, _ => ItemRarityID.Purple };
    public int Valor => Item.sellPrice(gold: Math.Max(1, Estagio * Estagio / 2 + 1));
}

public static class Cajados
{
    public const int Total = 28;
    const string C = "Ruptura/Content/NPCs/Chefes/";
    static string F(string n) => C + n + "/" + n;
    public static DefCajado[] Todos;
    static readonly List<ItemCajado> itens = new();
    static readonly Dictionary<string, ItemCajado> porChefe = new();
    static readonly Dictionary<string, uint> ultimaQueda = new();

    static DefCajado[] Montar() => new[]
    {
        // terrestres: Ferromandíbula, Escaravelho, Lanterneira, Sineiro, Matriarca, Cavaleiro, Hidra, Ferreiro, Chaga, Colosso e Fiandeiros.
        // A Rainha Espelho e a Rainha Micélia só voam a partir da fase 2, e o Carcereiro na fase 3: os lacaios delas usam esses quadros.
        new DefCajado(0, "Ruptura/Content/NPCs/Ferromandibula/Ferromandibula", 252, 160, 8, new Anim(8, 8), new Anim(24, 8), 84f, 1f, sons: null, terrestre: true, andar: new Anim(0, 8)),
        new DefCajado(1, F("MariposaDaVelaMorta"), 125, 126, 16, new Anim(0, 9), new Anim(9, 14), 70f, 0.9f),
        new DefCajado(2, F("CoroDeQuartzo"), 154, 155, 13, new Anim(0, 9), new Anim(9, 9), 74f, 0.9f),
        new DefCajado(3, F("EscaravelhoDasAreias"), 128, 116, 16, new Anim(0, 9), new Anim(9, 17), 72f, 1f, terrestre: true, andar: new Anim(0, 9)),
        new DefCajado(4, F("MaeDasMares"), 128, 128, 16, new Anim(0, 9), new Anim(9, 9), 72f, 0.9f),
        new DefCajado(5, F("Lanterneira"), 117, 128, 17, new Anim(0, 9), new Anim(9, 17), 70f, 0.85f, true, terrestre: true, andar: new Anim(138, 9)),
        new DefCajado(6, F("SineiroAfogado"), 119, 119, 17, new Anim(0, 9), new Anim(18, 17), 70f, 1f, terrestre: true, andar: new Anim(9, 9)),
        new DefCajado(7, F("MatriarcaDaGeada"), 128, 118, 16, new Anim(0, 9), new Anim(9, 17), 74f, 1f, terrestre: true, andar: new Anim(0, 9)),
        new DefCajado(8, F("LeviataDeCordas"), 152, 146, 13, new Anim(0, 9), new Anim(9, 17), 76f, 0.9f),
        new DefCajado(9, F("CavaleiroDoLimiar"), 128, 114, 16, new Anim(0, 9), new Anim(18, 17), 72f, 1f, terrestre: true, andar: new Anim(9, 9)),
        new DefCajado(10, F("RainhaEspelho"), 125, 124, 16, new Anim(43, 9), new Anim(52, 17), 70f, 0.85f),
        new DefCajado(11, F("CarcereiroDoVeu"), 127, 128, 16, new Anim(81, 9), new Anim(90, 17), 72f, 0.9f),
        new DefCajado(12, F("HidraDeFuligem"), 152, 139, 13, new Anim(0, 9), new Anim(18, 17), 78f, 0.9f, terrestre: true, andar: new Anim(9, 9)),
        new DefCajado(13, F("FerreiroCego"), 160, 147, 12, new Anim(0, 9), new Anim(18, 17), 78f, 1f, terrestre: true, andar: new Anim(9, 9)),
        new DefCajado(14, F("ChagaBifronte"), 128, 128, 16, new Anim(0, 9), new Anim(9, 17), 74f, 1f, terrestre: true, andar: new Anim(0, 9)),
        new DefCajado(15, F("RainhaMicelia"), 127, 122, 16, new Anim(52, 9), new Anim(61, 17), 70f, 0.85f),
        new DefCajado(16, F("ArautoDaCicatriz"), 146, 160, 14, new Anim(9, 9), new Anim(18, 17), 76f, 0.95f),
        new DefCajado(17, F("EclipseVivo"), 121, 117, 16, new Anim(0, 9), new Anim(9, 12), 66f, 0.9f),
        new DefCajado(18, F("SerpenteDeVidro"), 64, 64, 32, new Anim(9, 9), new Anim(27, 9), 40f, 0.85f),
        new DefCajado(19, F("ColossoPetrificado"), 160, 160, 12, new Anim(0, 9), new Anim(18, 17), 84f, 1.05f, terrestre: true, andar: new Anim(9, 9)),
        new DefCajado(20, F("AlmiranteAfogado"), 159, 159, 12, new Anim(0, 9), new Anim(9, 17), 86f, 0.9f),
        new DefCajado(21, F("EngrenagemPrimeva"), 160, 159, 12, new Anim(0, 9), new Anim(9, 12), 70f, 0.95f),
        new DefCajado(22, F("EstrelaDevoradora"), 154, 150, 13, new Anim(0, 6), new Anim(6, 17), 80f, 1f),
        new DefCajado(23, C + "LuaRestaurada/SenhorDaLuaRestaurado", 256, 255, 8, new Anim(0, 9), new Anim(9, 9), 104f, 1f),
        new DefCajado(24, F("Fiandeiros"), 128, 122, 16, new Anim(0, 9), new Anim(9, 17), 64f, 0.95f, terrestre: true),
        new DefCajado(25, F("JuizSemFio"), 160, 146, 12, new Anim(0, 9), new Anim(9, 17), 80f, 1f),
        new DefCajado(26, F("TeceloaSemRosto"), 128, 128, 16, new Anim(0, 9), new Anim(9, 17), 78f, 0.95f),
        new DefCajado(27, F("PrimeiroFio"), 96, 96, 17, new Anim(0, 9), new Anim(9, 8), 70f, 1f),
    };

    public static DefCajado Def(int num) => Todos != null && num >= 0 && num < Todos.Length ? Todos[num] : null;
    public static DefCajado DoItem(int itemType) => itemType > 0 && ItemLoader.GetItem(itemType) is ItemCajado c ? c.D : null;
    public static int Tipo(int num) => num >= 0 && num < itens.Count ? itens[num].Type : 0;

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        porChefe.Clear();
        ultimaQueda.Clear();
        Todos = Montar();
        foreach (DefCajado d in Todos)
        {
            var it = new ItemCajado(d);
            mod.AddContent(it);
            itens.Add(it);
            porChefe[d.Chefe] = it;
        }
        mod.Logger.Info($"Cajados dos chefes: {itens.Count}");
    }

    public static void Limpar()
    {
        itens.Clear();
        porChefe.Clear();
        ultimaQueda.Clear();
        Todos = null;
    }

    // chance de o cajado cair quando o chefe morre (sorteio separado do mítico); sobe com a dificuldade do mundo
    public static float Chance => Escala.Modo == 2 ? 1f : Escala.Modo == 1 ? 0.5f : Main.expertMode || Main.masterMode ? 0.34f : 0.25f;

    // chamado do MiticosNPC.OnKill, já no servidor (ou no jogo solo) e só para chefes do mod
    public static void Soltar(NPC npc)
    {
        if (!porChefe.TryGetValue(npc.ModNPC.Name, out ItemCajado it)) return;
        // chefes de mais de um corpo (os gêmeos, as metades) só sorteiam uma vez
        uint agora = Main.GameUpdateCount;
        if (ultimaQueda.TryGetValue(it.D.Chefe, out uint antes) && agora - antes < 300) return;
        ultimaQueda[it.D.Chefe] = agora;
        if (Main.rand.NextFloat() >= Chance) return;
        int i = Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, it.Type);
        if (Main.netMode == NetmodeID.Server && i >= 0) NetMessage.SendData(MessageID.SyncItem, number: i);
    }
}

[Autoload(false)]
public class ItemCajado : ModItem
{
    public DefCajado D;

    public ItemCajado(DefCajado d) { D = d; }

    public override string Name => D.Id;
    public override string Texture => "Ruptura/Content/Cajados/Icones/" + D.Id;
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.GamepadWholeScreenUseRange[Type] = true;
        ItemID.Sets.LockOnIgnoresCollision[Type] = true;
        // 0.7.2: cada lacaio ocupa meio espaço de servo (dois sem equipamento). O jogo só conta espaços inteiros aqui,
        // então o item não pede nenhum e o ProjServo.AbrirEspaco libera o mais antigo quando passa do limite.
        ItemID.Sets.StaffMinionSlotsRequired[Type] = 0;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 40;
        Item.damage = D.Dano;
        Item.DamageType = DamageClass.Summon;
        Item.mana = 10 + D.Estagio;
        Item.useTime = Item.useAnimation = 34;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.noMelee = true;
        Item.knockBack = 3f;
        Item.rare = D.Raridade;
        Item.value = D.Valor;
        Item.maxStack = 1;
        Item.UseSound = SoundID.Item44;
        Item.autoReuse = false;
        Item.buffType = ModContent.BuffType<BuffServos>();
        Item.shoot = ModContent.ProjectileType<ProjServo>();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        player.AddBuff(Item.buffType, 2);
        ProjServo.AbrirEspaco(player, 0.5f);
        Projectile.NewProjectile(source, Main.MouseWorld, Vector2.Zero, type, damage, knockback, player.whoAmI, 0f, Item.type, 0f);
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        // o nome pulsa entre o branco e a cor do chefe
        float k = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.5f);
        Color nome = Color.Lerp(Color.Lerp(D.Cor, Color.White, 0.25f), Color.White, k * 0.6f);
        foreach (TooltipLine t in tooltips)
            if (t.Name == "ItemName" && t.Mod == "Terraria") t.OverrideColor = nome;
    }

    // feito com o material do chefe: 12 unidades na bigorna (de mitril a partir da fase 6)
    public override void AddRecipes()
    {
        int mat = Registro.MaterialDaOrigem(D.Origem);
        if (mat <= 0) return;
        Recipe r = CreateRecipe();
        if (Registro.GrupoDeMateriais(D.Origem, out RecipeGroup grupo)) r.AddRecipeGroup(grupo, 12);
        else r.AddIngredient(mat, 12);
        r.AddTile(D.Estagio >= 6 ? TileID.MythrilAnvil : TileID.Anvils).Register();
    }
}
