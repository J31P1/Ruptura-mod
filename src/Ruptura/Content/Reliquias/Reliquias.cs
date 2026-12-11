using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Espadas;
using Ruptura.Content.Gerados;
using Ruptura.Content.Miticos;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Ruptura.Content.Reliquias;

// 0.7.1: relíquias. Acessórios com um poder cada, feitos no ReliquiasPlayer. Os efeitos que precisam de corpo
// (espelhos que giram, a coluna do eclipse) usam o ProjEfeito das espadas: nenhum tipo novo de projétil.
public enum PoderReliquia { Veu, Mare, Egide, Queda, Chaga, Espelhos, Eclipse, Fio }

public sealed class DefReliquia
{
    public readonly int Num;
    public readonly string Id;          // RL01 ... RL08
    public readonly Origem Origem;
    public readonly int Estagio;
    public readonly PoderReliquia Poder;
    public readonly (Origem o, int n)[] Mats;

    public DefReliquia(int num, Origem origem, int estagio, PoderReliquia poder, params (Origem, int)[] mats)
    {
        Num = num; Id = $"RL{num + 1:00}"; Origem = origem; Estagio = estagio; Poder = poder; Mats = mats;
    }

    public Tema Tema => Tema.De(Origem);
    public Color Cor => Tema.Cor;
    static readonly int[] Dps = { 30, 34, 44, 54, 64, 74, 108, 138, 172, 208, 260, 330, 420, 820, 1000, 1250 };
    // dano de base dos poderes, antes do bônus de dano do jogador
    public int Base => Math.Max(1, (int)(Dps[Math.Clamp(Estagio, 0, 15)] * 0.5f * ItemGerado.MultPosLua(Estagio)));
    public int Raridade => Estagio switch { <= 2 => ItemRarityID.Orange, <= 5 => ItemRarityID.LightRed, <= 7 => ItemRarityID.Pink, <= 9 => ItemRarityID.Yellow, <= 11 => ItemRarityID.Cyan, _ => ItemRarityID.Purple };
    public int Valor => Item.sellPrice(gold: Math.Max(3, Estagio * Estagio / 2 + 3));
}

public static class Reliquias
{
    public const int Total = 8;
    public static DefReliquia[] Todos;
    static readonly List<ItemReliquia> itens = new();

    static DefReliquia[] Montar() => new[]
    {
        new DefReliquia(0, Origem.CarcereiroDoVeu, 6, PoderReliquia.Veu, (Origem.CarcereiroDoVeu, 10), (Origem.LeviataDeCordas, 5)),
        new DefReliquia(1, Origem.MaeDasMaresParadas, 3, PoderReliquia.Mare, (Origem.MaeDasMaresParadas, 10), (Origem.EscaravelhoDasAreias, 5)),
        new DefReliquia(2, Origem.CavaleiroDoLimiar, 5, PoderReliquia.Egide, (Origem.CavaleiroDoLimiar, 10), (Origem.Lanterneira, 5)),
        new DefReliquia(3, Origem.ArautoDaCicatriz, 8, PoderReliquia.Queda, (Origem.ArautoDaCicatriz, 10), (Origem.RainhaMicelia, 5)),
        new DefReliquia(4, Origem.ChagaBifronte, 7, PoderReliquia.Chaga, (Origem.ChagaBifronte, 10), (Origem.HidraDeFuligem, 5)),
        new DefReliquia(5, Origem.RainhaEspelho, 6, PoderReliquia.Espelhos, (Origem.RainhaEspelho, 10), (Origem.CarcereiroDoVeu, 5)),
        new DefReliquia(6, Origem.EclipseVivo, 8, PoderReliquia.Eclipse, (Origem.EclipseVivo, 10), (Origem.SerpenteDeVidro, 5)),
        new DefReliquia(7, Origem.PrimeiroFio, 15, PoderReliquia.Fio, (Origem.PrimeiroFio, 10), (Origem.TeceloaSemRosto, 6)),
    };

    public static DefReliquia DoItem(int itemType) => itemType > 0 && ItemLoader.GetItem(itemType) is ItemReliquia r ? r.D : null;
    public static Tema TemaDoItem(int itemType) => DoItem(itemType)?.Tema;
    public static int Tipo(int num) => num >= 0 && num < itens.Count ? itens[num].Type : 0;

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        Todos = Montar();
        foreach (DefReliquia d in Todos)
        {
            var it = new ItemReliquia(d);
            mod.AddContent(it);
            itens.Add(it);
        }
        mod.Logger.Info($"Relíquias: {itens.Count}");
    }

    public static void Limpar()
    {
        itens.Clear();
        Todos = null;
    }

    // dano de um poder, com o bônus de dano geral do jogador
    public static int Dano(Player p, DefReliquia d, float k) =>
        Math.Max(1, (int)(d.Base * k * p.GetDamage(DamageClass.Generic).Additive * p.GetDamage(DamageClass.Generic).Multiplicative));

    public static int Novo(Player p, int modo, Vector2 pos, Vector2 vel, int dano, int item, float extra)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<ProjEfeito>(), Math.Max(1, dano), 2f, p.whoAmI, modo, item, extra);
        if (i < 0 || i >= Main.maxProjectiles) return -1;
        Main.projectile[i].DamageType = DamageClass.Generic;
        Main.projectile[i].GetGlobalProjectile<GeradosProjetil>().DeEfeito = true;
        return i;
    }
}

[Autoload(false)]
public class ItemReliquia : ModItem
{
    public DefReliquia D;

    public ItemReliquia(DefReliquia d) { D = d; }

    public override string Name => D.Id;
    public override string Texture => "Ruptura/Content/Reliquias/Icones/" + D.Id;
    protected override bool CloneNewInstances => true;

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.accessory = true;
        Item.rare = D.Raridade;
        Item.value = D.Valor;
        Item.maxStack = 1;
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        ReliquiasPlayer rp = player.GetModPlayer<ReliquiasPlayer>();
        rp.Tem[D.Num] = true;
        rp.ItemDe[D.Num] = Item.type;
        if (D.Poder == PoderReliquia.Queda) player.noFallDmg = true;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        float k = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2.5f);
        Color nome = Color.Lerp(Color.Lerp(D.Cor, Color.White, 0.25f), new Color(255, 245, 210), k * 0.45f);
        foreach (TooltipLine t in tooltips)
            if (t.Name == "ItemName" && t.Mod == "Terraria") t.OverrideColor = nome;
        // quanto falta para o poder voltar
        Player p = Main.LocalPlayer;
        ReliquiasPlayer rp = p.GetModPlayer<ReliquiasPlayer>();
        int falta = rp.Recarga(D.Poder);
        if (falta > 0)
        {
            bool pt = Language.ActiveCulture.Name.StartsWith("pt");
            tooltips.Add(new TooltipLine(Mod, "RecargaReliquia", (pt ? "Recarregando: " : "Recharging: ") + (falta + 59) / 60 + " s") { OverrideColor = new Color(160, 160, 175) });
        }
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
        r.AddTile(TileID.TinkerersWorkbench).Register();
    }
}

public class ReliquiasPlayer : ModPlayer
{
    public bool[] Tem = new bool[Reliquias.Total];
    public int[] ItemDe = new int[Reliquias.Total];
    public int CdVeu, CdEgide, CdEclipse, CdFio, PulsoChaga, ParadaT;
    public bool EgidePronta;
    float quedaAntes, quedaMax;
    bool mergulhou;

    const int RecVeu = 480, RecEgide = 900, RecEclipse = 300, RecFio = 5400;

    DefReliquia D(PoderReliquia p) => Reliquias.Todos?[(int)p];

    public int Recarga(PoderReliquia p) => p switch
    {
        PoderReliquia.Veu => CdVeu,
        PoderReliquia.Egide => EgidePronta ? 0 : CdEgide,
        PoderReliquia.Eclipse => CdEclipse,
        PoderReliquia.Fio => CdFio,
        _ => 0,
    };

    public override void ResetEffects()
    {
        Array.Clear(Tem, 0, Tem.Length);
    }

    public override void UpdateDead()
    {
        quedaMax = quedaAntes = 0f;
        ParadaT = 0;
    }

    public override void PostUpdate()
    {
        Player p = Player;
        if (Reliquias.Todos == null) return;
        if (CdVeu > 0) CdVeu--;
        if (CdEclipse > 0) CdEclipse--;
        if (CdFio > 0) CdFio--;
        bool meu = p.whoAmI == Main.myPlayer;
        bool manda = Main.netMode != NetmodeID.MultiplayerClient;   // quem mexe em inimigos e projéteis inimigos

        // ---- Passo do Véu: pronto, deixa cair fiapos de véu
        if (Tem[0] && CdVeu <= 0 && Main.rand.NextBool(10))
            Vfx.Soltar(Vfx.PGlow, p.Center + Main.rand.NextVector2Circular(18f, 24f), new Vector2(0f, -0.6f), D(PoderReliquia.Veu).Cor, 8f, 30);

        // ---- Ampulheta da Maré Parada: campo que atrasa inimigos e projéteis inimigos
        if (Tem[1])
        {
            Color cor = D(PoderReliquia.Mare).Cor;
            const float raio = 260f;
            if (manda)
            {
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (n.friendly || n.dontTakeDamage || n.lifeMax <= 5 || Vector2.DistanceSquared(n.Center, p.Center) > raio * raio) continue;
                    n.position -= n.velocity * (n.boss ? 0.15f : 0.45f);
                    if (Main.rand.NextBool(12)) Vfx.Soltar(Vfx.PGlow, n.Center + Main.rand.NextVector2Circular(n.width * 0.5f, n.height * 0.5f), Vector2.Zero, cor, 10f, 24);
                }
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (Poderes.Elegivel(q) && Vector2.DistanceSquared(q.Center, p.Center) < raio * raio)
                        q.position -= q.velocity * 0.4f;
            }
            if (Main.GameUpdateCount % 3 == 0)
            {
                float a = Main.GameUpdateCount * 0.05f + Main.rand.NextFloat(-0.2f, 0.2f);
                for (int s = 0; s < 2; s++)
                {
                    Vector2 o = (a + s * MathHelper.Pi).ToRotationVector2() * raio;
                    Vfx.Soltar(Vfx.PGlow, p.Center + o, o.RotatedBy(MathHelper.PiOver2) * 0.004f, cor * 0.8f, 9f, 40);
                }
            }
        }

        // ---- Égide do Limiar: o escudo recarrega
        if (Tem[2])
        {
            if (!EgidePronta && --CdEgide <= 0)
            {
                EgidePronta = true;
                Vfx.Choque(p.Center, D(PoderReliquia.Egide).Cor, 50f, 18);
                SoundEngine.PlaySound(SoundID.MaxMana, p.Center);
            }
            if (EgidePronta && Main.GameUpdateCount % 4 == 0)
            {
                float a = Main.GameUpdateCount * 0.06f;
                for (int s = 0; s < 3; s++)
                    Vfx.Soltar(Vfx.PEstrela, p.Center + (a + s * MathHelper.TwoPi / 3f).ToRotationVector2() * new Vector2(30f, 38f), Vector2.Zero, D(PoderReliquia.Egide).Cor, 9f, 10);
            }
        }
        else { EgidePronta = false; CdEgide = RecEgide; }

        // ---- Asas da Cicatriz: mergulho segurando para baixo e onda de choque ao pousar
        if (Tem[3]) Queda(p, D(PoderReliquia.Queda), meu);
        else { quedaMax = 0f; mergulhou = false; }
        quedaAntes = p.velocity.Y;

        // ---- Coração Bifronte: a cada 40 tiques, suga quem está perto
        if (Tem[4] && meu && ++PulsoChaga >= 40)
        {
            PulsoChaga = 0;
            DefReliquia d = D(PoderReliquia.Chaga);
            int pegos = 0;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, p.Center) > 240f) continue;
                Poderes.Ferir(p, n, Reliquias.Dano(p, d, 0.35f), false, 0f);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 de = n.Center + Main.rand.NextVector2Circular(n.width * 0.4f, n.height * 0.4f);
                    Vfx.Soltar(Vfx.PGlow, de, (p.Center - de) * 0.06f, i % 2 == 0 ? new Color(220, 60, 90) : d.Cor, 10f, 18);
                }
                pegos++;
            }
            if (pegos > 0 && !p.dead && p.statLife < p.statLifeMax2) p.Heal(Math.Min(3, pegos) * 2);
            if (pegos > 0) SonsItens.Classe("essencia_pega", p.Center, 0.3f, -0.2f);
        }

        // ---- Coroa de Espelhos: três espelhos sempre girando em volta
        if (Tem[5] && meu)
        {
            DefReliquia d = D(PoderReliquia.Espelhos);
            int tipo = ModContent.ProjectileType<ProjEfeito>();
            bool[] tem = new bool[3];
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.type == tipo && (int)q.ai[0] == EspadaProj.Espelho)
                {
                    tem[Math.Clamp((int)q.ai[2], 0, 2)] = true;
                    q.damage = Reliquias.Dano(p, d, 0.8f);
                }
            for (int i = 0; i < 3; i++)
                if (!tem[i]) Reliquias.Novo(p, EspadaProj.Espelho, p.Center, Vector2.Zero, Reliquias.Dano(p, d, 0.8f), ItemDe[5], i);
        }

        // ---- Olho do Eclipse: um raio de sol negro a cada 5 s
        if (Tem[6] && meu && CdEclipse <= 0)
        {
            NPC alvo = Motor.MaisPerto(Main.MouseWorld, 360f, -1);
            if (alvo.IsNull || Vector2.Distance(alvo.Center, p.Center) > 900f) alvo = Motor.MaisPerto(p.Center, 700f, -1);
            if (!alvo.IsNull)
            {
                CdEclipse = RecEclipse;
                Reliquias.Novo(p, EspadaProj.Coluna, alvo.Center, Vector2.Zero, Reliquias.Dano(p, D(PoderReliquia.Eclipse), 1.2f), ItemDe[6], 0f);
            }
        }

        // ---- Carretel do Primeiro Fio: o tempo parado
        if (ParadaT > 0)
        {
            ParadaT--;
            if (manda)
            {
                foreach (NPC n in Main.ActiveNPCs)
                    if (!n.friendly && n.lifeMax > 5 && Vector2.DistanceSquared(n.Center, p.Center) < 1800f * 1800f)
                    {
                        GeradosNPC g = n.GetGlobalNPC<GeradosNPC>();
                        g.Parado = Math.Max(g.Parado, 2);
                    }
                foreach (Projectile q in Main.ActiveProjectiles)
                    if (Poderes.Elegivel(q) && Vector2.DistanceSquared(q.Center, p.Center) < 1800f * 1800f)
                    {
                        q.position -= q.velocity;
                        q.timeLeft++;
                    }
            }
            if (Main.rand.NextBool(2))
                Vfx.Soltar(Vfx.PGlow, p.Center + Main.rand.NextVector2Circular(500f, 300f), Vector2.Zero, D(PoderReliquia.Fio).Cor * 0.7f, 8f, 30);
        }
    }

    void Queda(Player p, DefReliquia d, bool meu)
    {
        bool noAr = p.velocity.Y != 0f && !p.mount.Active && p.grappling[0] < 0 && !p.pulley;
        if (noAr && p.velocity.Y > 0f && p.controlDown && meu)
        {
            // o mergulho: cai o dobro, acima do limite de queda
            Vector2 mov = Collision.TileCollision(p.position, new Vector2(0f, 12f), p.width, p.height, false, false, (int)p.gravDir);
            p.position += mov;
            mergulhou = true;
            if (Main.rand.NextBool(2)) Vfx.Soltar(Vfx.PGlow, p.Center + new Vector2(Main.rand.NextFloat(-10f, 10f), -16f), new Vector2(0f, -2f), d.Cor, 12f, 14);
        }
        if (noAr && p.velocity.Y > 0f) quedaMax = Math.Max(quedaMax, p.velocity.Y + (mergulhou ? 12f : 0f));
        bool pousou = p.velocity.Y == 0f && quedaAntes > 0f;
        if (!pousou) { if (!noAr) { quedaMax = 0f; mergulhou = false; } return; }
        float queda = quedaMax;
        quedaMax = 0f;
        bool foi = mergulhou;
        mergulhou = false;
        if (queda < 9f) return;
        float k = Math.Clamp((queda - 9f) / 12f, 0.25f, 1.4f);
        float raio = 110f + 90f * k;
        Vector2 chao = p.Bottom;
        if (meu)
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, chao) > raio + n.width * 0.5f) continue;
                Poderes.Ferir(p, n, Reliquias.Dano(p, d, 1f + 2f * k), false, 6f * k);
                if (!n.boss && n.knockBackResist > 0f) n.velocity.Y -= 7f * k * n.knockBackResist;
            }
        Vfx.Choque(chao, d.Cor, raio, 24, foi ? 2 : 1);
        for (int i = -6; i <= 6; i++)
            Vfx.Soltar(Vfx.PFumaca, chao + new Vector2(i * raio / 7f, -4f), new Vector2(i * 0.5f, -Main.rand.NextFloat(1f, 3f)), new Color(170, 170, 190) * 0.6f, 26f, 34, 0.5f, 0.93f);
        for (int i = 0; i < 10; i++)
            Vfx.Soltar(Vfx.PFaisca, chao, new Vector2(Main.rand.NextFloat(-7f, 7f), -Main.rand.NextFloat(2f, 8f)), d.Cor, 10f, 22, 0f, 0.95f, 0.25f);
        TremorTela.Somar(2f + 4f * k);
        SoundEngine.PlaySound(SoundID.Item14, chao, -0.3f, 0.6f + 0.3f * k);
    }

    public override bool FreeDodge(Player.HurtInfo info)
    {
        if (!Tem[2] || !EgidePronta || Reliquias.Todos == null) return false;
        Player p = Player;
        DefReliquia d = D(PoderReliquia.Egide);
        EgidePronta = false;
        CdEgide = RecEgide;
        p.SetImmuneTimeForAllTypes(p.longInvince ? 100 : 60);
        Vfx.Choque(p.Center, d.Cor, 150f, 24, 2);
        Vfx.Estouro(p.Center, d.Cor, 40f, 16, false);
        Vfx.Clarao(d.Cor, 0.1f);
        SonsItens.Classe("aparar_perfeito", p.Center, 0.8f, 0f);
        if (p.whoAmI == Main.myPlayer)
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy() || Vector2.Distance(n.Center, p.Center) > 170f + n.width * 0.5f) continue;
                Poderes.Ferir(p, n, Reliquias.Dano(p, d, 1.5f) + info.Damage, false, 9f);
            }
        return true;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        Player p = Player;
        if (Reliquias.Todos == null || p.whoAmI != Main.myPlayer) return;

        // Passo do Véu: some e aparece atrás do inimigo mais perto, que fica preso nas correntes
        if (Tem[0] && CdVeu <= 0)
        {
            CdVeu = RecVeu;
            DefReliquia d = D(PoderReliquia.Veu);
            Vector2 de = p.Center;
            NPC n = Motor.MaisPerto(p.Center, 480f, -1);
            if (!n.IsNull)
            {
                int lado = n.Center.X >= p.Center.X ? 1 : -1;
                Vector2[] tentativas =
                {
                    n.Center + new Vector2(lado * (n.width * 0.5f + 34f), 0f),
                    new Vector2(n.Center.X, n.Top.Y - p.height * 0.5f - 10f),
                };
                foreach (Vector2 c in tentativas)
                {
                    Vector2 canto = c - p.Size * 0.5f;
                    if (Collision.SolidCollision(canto, p.width, p.height)) continue;
                    p.position = canto;
                    p.velocity = new Vector2(0f, Math.Min(0f, p.velocity.Y));
                    p.fallStart = (int)(p.position.Y / 16f);
                    break;
                }
                if (!n.boss) n.GetGlobalNPC<GeradosNPC>().Parado = Math.Max(n.GetGlobalNPC<GeradosNPC>().Parado, 50);
                for (int i = 0; i <= 12; i++)
                    Vfx.Soltar(Vfx.PGlow, Vector2.Lerp(de, p.Center, i / 12f), Main.rand.NextVector2Circular(1f, 1f), d.Cor, 10f, 22);
            }
            p.SetImmuneTimeForAllTypes(Math.Max(p.immuneTime, 70));
            Vfx.Estouro(de, d.Cor, 26f, 10, false);
            Vfx.Estouro(p.Center, d.Cor, 26f, 10, false);
            SoundEngine.PlaySound(SoundID.Item8, p.Center);
        }
    }

    public override void PostHurt(Player.HurtInfo info)
    {
        Player p = Player;
        // Carretel do Primeiro Fio: com pouca vida, o fio para o tempo
        if (Reliquias.Todos != null && p.whoAmI == Main.myPlayer && Tem[7] && CdFio <= 0 && !p.dead && p.statLife > 0 && p.statLife < p.statLifeMax2 * 0.3f)
            PararTempo(p);
    }

    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
    {
        // o golpe que mataria: o fio segura você com 1 de vida e para o tempo do mesmo jeito
        if (Reliquias.Todos == null || !Tem[7] || CdFio > 0) return true;
        Player p = Player;
        p.statLife = 1;
        PararTempo(p);
        playSound = genDust = false;
        return false;
    }

    void PararTempo(Player p)
    {
        CdFio = RecFio;
        ParadaT = 180;
        DefReliquia d = D(PoderReliquia.Fio);
        p.Heal(p.statLifeMax2 / 4);
        p.SetImmuneTimeForAllTypes(Math.Max(p.immuneTime, 90));
        Vfx.Clarao(d.Cor, 0.3f);
        Vfx.Choque(p.Center, d.Cor, 600f, 40, 3);
        TremorTela.Somar(4f);
        SonsItens.Classe("julgamento", p.Center, 0.9f, 0.2f);
    }
}
