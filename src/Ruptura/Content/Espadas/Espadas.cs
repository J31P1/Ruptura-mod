using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.Miticos;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Espadas;

// 0.7.1: espadas mágicas. Cortam com o combo desenhado dos itens do catálogo (o golpe do Estilo) e cada uma tem um
// poder próprio, feito em EspadaProj.cs com o ProjEfeito (nenhum tipo novo de projétil).
public enum PoderEspada { Aurora, Mares, Juramento, SolNegro, Prisma, Colosso, Tesoura, Origem }

public sealed class DefEspada
{
    public readonly int Num;
    public readonly string Id;          // ES01 ... ES08
    public readonly Origem Origem;
    public readonly int Estagio, Uso;
    public readonly float Fator, Escala;
    public readonly PoderEspada Poder;
    public readonly (Origem o, int n)[] Mats;

    public DefEspada(int num, Origem origem, int estagio, int uso, float fator, float escala, PoderEspada poder, params (Origem, int)[] mats)
    {
        Num = num; Id = $"ES{num + 1:00}"; Origem = origem; Estagio = estagio; Uso = uso; Fator = fator; Escala = escala; Poder = poder; Mats = mats;
    }

    public Tema Tema => Tema.De(Origem);
    public Color Cor => Tema.Cor;
    static readonly int[] Dps = { 30, 34, 44, 54, 64, 74, 108, 138, 172, 208, 260, 330, 420, 820, 1000, 1250 };
    public int Dano => Math.Max(1, (int)(Dps[Math.Clamp(Estagio, 0, 15)] * 1.4f * Fator * Uso / 60f * ItemGerado.MultPosLua(Estagio)));
    public int Raridade => Estagio switch { <= 2 => ItemRarityID.Orange, <= 5 => ItemRarityID.LightRed, <= 7 => ItemRarityID.Pink, <= 9 => ItemRarityID.Yellow, <= 11 => ItemRarityID.Cyan, _ => ItemRarityID.Purple };
    public int Valor => Item.sellPrice(gold: Math.Max(2, Estagio * Estagio / 2 + 2));
}

public static class Espadas
{
    public const int Total = 8;
    public static DefEspada[] Todos;
    static readonly List<ItemEspada> itens = new();
    // cargas de maré e a última espada que ganhou lâmina de juramento, por jogador
    static readonly int[] mare = new int[256];
    static readonly int[] ultimoJuramento = new int[256];

    static DefEspada[] Montar() => new[]
    {
        new DefEspada(0, Origem.CoroDeQuartzo, 2, 24, 1f, 1f, PoderEspada.Aurora, (Origem.CoroDeQuartzo, 10), (Origem.MariposaDaVelaMorta, 6)),
        new DefEspada(1, Origem.MaeDasMaresParadas, 3, 26, 1f, 1.05f, PoderEspada.Mares, (Origem.MaeDasMaresParadas, 12), (Origem.EscaravelhoDasAreias, 6)),
        new DefEspada(2, Origem.CavaleiroDoLimiar, 5, 24, 0.95f, 1.05f, PoderEspada.Juramento, (Origem.CavaleiroDoLimiar, 12), (Origem.SineiroAfogado, 6)),
        new DefEspada(3, Origem.EclipseVivo, 8, 26, 1f, 1.1f, PoderEspada.SolNegro, (Origem.EclipseVivo, 12), (Origem.ArautoDaCicatriz, 6)),
        new DefEspada(4, Origem.SerpenteDeVidro, 8, 22, 0.9f, 1.05f, PoderEspada.Prisma, (Origem.SerpenteDeVidro, 12), (Origem.RainhaEspelho, 6)),
        new DefEspada(5, Origem.ColossoPetrificado, 9, 36, 1.1f, 1.3f, PoderEspada.Colosso, (Origem.ColossoPetrificado, 14), (Origem.FerreiroCego, 6)),
        new DefEspada(6, Origem.Fiandeiros, 13, 22, 0.9f, 1.1f, PoderEspada.Tesoura, (Origem.Fiandeiros, 12), (Origem.TearVazio, 8)),
        new DefEspada(7, Origem.PrimeiroFio, 15, 24, 1f, 1.15f, PoderEspada.Origem, (Origem.PrimeiroFio, 14), (Origem.TeceloaSemRosto, 8)),
    };

    public static DefEspada DoItem(int itemType) => itemType > 0 && ItemLoader.GetItem(itemType) is ItemEspada e ? e.D : null;
    public static Tema TemaDoItem(int itemType) => DoItem(itemType)?.Tema;
    public static int Tipo(int num) => num >= 0 && num < itens.Count ? itens[num].Type : 0;

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        Todos = Montar();
        foreach (DefEspada d in Todos)
        {
            var it = new ItemEspada(d);
            mod.AddContent(it);
            itens.Add(it);
        }
        mod.Logger.Info($"Espadas mágicas: {itens.Count}");
    }

    public static void Limpar()
    {
        itens.Clear();
        Todos = null;
    }

    static int Novo(Player p, int modo, Vector2 pos, Vector2 vel, int dano, int item, float extra)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<ProjEfeito>(), Math.Max(1, dano), 3f, p.whoAmI, modo, item, extra);
        if (i < 0 || i >= Main.maxProjectiles) return -1;
        Main.projectile[i].DamageType = DamageClass.Melee;
        Main.projectile[i].GetGlobalProjectile<GeradosProjetil>().DeEfeito = true;
        return i;
    }

    static Vector2 Rato(Player p, float max)
    {
        Vector2 d = Main.MouseWorld - p.Center;
        return d.Length() > max ? p.Center + d.SafeNormalize(Vector2.UnitX) * max : Main.MouseWorld;
    }

    static int ContarOrbitais(Player p, int item, out int livre)
    {
        int n = 0, tipo = ModContent.ProjectileType<ProjEfeito>();
        bool[] usado = new bool[5];
        foreach (Projectile q in Main.ActiveProjectiles)
            if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == EspadaProj.Orbital && (int)q.ai[1] == item && q.ai[2] < 100f)
            {
                n++;
                usado[Math.Clamp((int)q.ai[2], 0, 4)] = true;
            }
        livre = Array.IndexOf(usado, false);
        return n;
    }

    // o poder de cada espada, a cada golpe do combo (passo 2 = o terceiro golpe, o finalizador)
    public static void Poder(Player p, DefEspada d, Item item, int passo, Vector2 mira, int dano)
    {
        if (p.whoAmI != Main.myPlayer) return;
        int tipo = item.type;
        switch (d.Poder)
        {
            case PoderEspada.Aurora:
                if (passo == 2)
                    for (int i = -1; i <= 1; i++)
                        Novo(p, EspadaProj.Voadora, p.Center + mira * 20f, mira.RotatedBy(i * 0.25f) * 15f, (int)(dano * 0.6f), tipo, 0f);
                break;
            case PoderEspada.Mares:
                if (passo == 2 && mare[p.whoAmI] > 0)
                {
                    int c = mare[p.whoAmI];
                    mare[p.whoAmI] = 0;
                    Novo(p, EspadaProj.Redemoinho, Rato(p, 420f), Vector2.Zero, (int)(dano * (0.2f + 0.07f * c)), tipo, c);
                    SoundEngine.PlaySound(SoundID.Item21, p.Center);
                }
                break;
            case PoderEspada.Juramento:
                if (passo == 2)
                {
                    Vector2 alvo = Main.MouseWorld;
                    int n = 0, tp = ModContent.ProjectileType<ProjEfeito>();
                    foreach (Projectile q in Main.ActiveProjectiles)
                        if (q.owner == p.whoAmI && q.type == tp && (int)q.ai[0] == EspadaProj.Orbital && (int)q.ai[1] == tipo && q.ai[2] < 100f)
                        {
                            q.ai[2] += 100f;
                            q.velocity = (alvo - q.Center).SafeNormalize(Vector2.UnitX) * 20f;
                            q.timeLeft = 70;
                            q.netUpdate = true;
                            n++;
                        }
                    if (n > 0) SonsItens.Classe("impeto_especial", p.Center, 0.6f, 0.1f);
                }
                break;
            case PoderEspada.SolNegro:
                if (passo == 2)
                {
                    Vector2 onde = Rato(p, 520f);
                    NPC perto = Motor.MaisPerto(onde, 160f, -1);
                    if (!perto.IsNull) onde = perto.Center;
                    Novo(p, EspadaProj.Coluna, onde, Vector2.Zero, (int)(dano * 0.5f), tipo, 0f);
                }
                break;
            case PoderEspada.Prisma:
                Novo(p, EspadaProj.Voadora, p.Center + mira * 20f, mira * 18f, (int)(dano * 0.5f), tipo, 1f);
                break;
            case PoderEspada.Colosso:
                if (passo == 2)
                {
                    Vector2 onde = Rato(p, 480f);
                    Novo(p, EspadaProj.Gigante, onde - new Vector2(0f, 520f), new Vector2(0f, 6f), (int)(dano * 2.2f), tipo, onde.Y);
                }
                break;
            case PoderEspada.Tesoura:
                for (int s = 0; s < 2; s++)
                {
                    Vector2 de = p.Center + mira.RotatedBy(s == 0 ? -1.6f : 1.6f) * 50f;
                    Novo(p, EspadaProj.Voadora, de, mira.RotatedBy(s == 0 ? -0.9f : 0.9f) * 14f, (int)(dano * 0.45f), tipo, 2 + s);
                }
                break;
            case PoderEspada.Origem:
                if (passo == 2)
                {
                    Novo(p, EspadaProj.Fenda, p.Center + mira * 30f, mira, (int)(dano * 2.5f), tipo, 560f);
                    SonsItens.Classe("fio_criado", p.Center, 0.7f, -0.2f);
                }
                break;
        }
    }

    // chamado quando o golpe de uma espada mágica acerta (do EstiloProj.Acertou)
    public static void Golpeou(Projectile golpe, NPC alvo, int dano)
    {
        DefEspada d = DoItem((int)golpe.ai[1]);
        if (d == null || golpe.owner != Main.myPlayer) return;
        Player p = Main.player[golpe.owner];
        switch (d.Poder)
        {
            case PoderEspada.Mares:
                if (mare[p.whoAmI] < 6)
                {
                    mare[p.whoAmI]++;
                    Vfx.Soltar(Vfx.PAnelFino, p.Center, Vector2.Zero, d.Cor, 10f, 18, 3f);
                }
                break;
            case PoderEspada.Juramento:
                // uma lâmina nova por golpe que acerta, até 5 girando em volta de você
                if (ultimoJuramento[p.whoAmI] == golpe.whoAmI + 1) break;
                ultimoJuramento[p.whoAmI] = golpe.whoAmI + 1;
                if (ContarOrbitais(p, (int)golpe.ai[1], out int livre) < 5 && livre >= 0)
                    Novo(p, EspadaProj.Orbital, p.Center, Vector2.Zero, (int)(golpe.damage * 0.4f), (int)golpe.ai[1], livre);
                break;
            case PoderEspada.Origem:
            {
                // o fio corre do alvo para até dois inimigos perto
                int feitos = 0;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (feitos >= 2) break;
                    if (n.whoAmI == alvo.whoAmI || !n.CanBeChasedBy() || Vector2.Distance(n.Center, alvo.Center) > 260f) continue;
                    Poderes.Ferir(p, n, Math.Max(1, (int)(dano * 0.4f)), false, 1f);
                    for (int i = 0; i <= 10; i++)
                        Vfx.Soltar(Vfx.PGlow, Vector2.Lerp(alvo.Center, n.Center, i / 10f), Vector2.Zero, d.Cor, 9f, 16);
                    Vfx.Estouro(n.Center, d.Cor, 14f, 4, false);
                    feitos++;
                }
                break;
            }
        }
    }
}

[Autoload(false)]
public class ItemEspada : ModItem
{
    public DefEspada D;

    public ItemEspada(DefEspada d) { D = d; }

    public override string Name => D.Id;
    public override string Texture => "Ruptura/Content/Espadas/Icones/" + D.Id;
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = Item.height = 46;
        Item.damage = D.Dano;
        Item.DamageType = DamageClass.Melee;
        Item.useTime = Item.useAnimation = D.Uso;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.knockBack = D.Poder == PoderEspada.Colosso ? 8f : 5.5f;
        Item.autoReuse = true;
        Item.UseSound = D.Poder == PoderEspada.Colosso ? SoundID.Item18 : SoundID.Item1;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.shoot = ModContent.ProjectileType<ProjEfeito>();
        Item.shootSpeed = 1f;
        Item.scale = D.Escala;
        Item.rare = D.Raridade;
        Item.value = D.Valor;
        Item.maxStack = 1;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        int passo = player.GetModPlayer<GeradosPlayer>().ProximoPasso();
        Vector2 mira = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
        Estilo.Novo(player, EstiloProj.Golpe, player.Center, mira, damage, Item.type, passo, Item.DamageType, true, knockback);
        if (!Main.dedServ)
            SoundEngine.PlaySound(new SoundStyle($"Ruptura/Assets/Sons/Armas/{SonsItens.Pasta(D.Origem)}/melee")
            { Volume = passo == 2 ? 0.8f : 0.55f, Pitch = passo == 2 ? -0.25f : passo * 0.1f, PitchVariance = 0.12f, MaxInstances = 3 }, player.Center);
        Espadas.Poder(player, D, Item, passo, mira, damage);
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        float k = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 3f);
        Color nome = Color.Lerp(Color.Lerp(D.Cor, Color.White, 0.2f), new Color(255, 240, 200), k * 0.5f);
        foreach (TooltipLine t in tooltips)
            if (t.Name == "ItemName" && t.Mod == "Terraria") t.OverrideColor = nome;
    }

    public override void AddRecipes()
    {
        Recipe r = CreateRecipe();
        bool algum = false;
        foreach ((Origem o, int n) in D.Mats)
        {
            int mat = Registro.MaterialDaOrigem(o);
            if (mat <= 0) continue;
            if (Registro.GrupoDeMateriais(o, out RecipeGroup g)) r.AddRecipeGroup(g, n);
            else r.AddIngredient(mat, n);
            algum = true;
        }
        if (!algum) return;
        r.AddTile(D.Estagio >= 13 ? TileID.LunarCraftingStation : D.Estagio >= 6 ? TileID.MythrilAnvil : TileID.Anvils).Register();
    }
}
