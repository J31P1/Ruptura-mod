using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Classes;
using Ruptura.Common.Players;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// Registro dos itens do catálogo: cria as instâncias no Load e responde "qual é a barra do Pântano".
public static class Registro
{
    static readonly Dictionary<(Origem, Tipo), int> porOrigem = new();
    static readonly List<ItemGerado> itens = new();

    public static IReadOnlyList<ItemGerado> Itens => itens;

    public static void Carregar(Mod mod)
    {
        itens.Clear();
        foreach (DefItem d in Dados.Todos())
        {
            ItemGerado it = ItemGerado.Criar(d);
            mod.AddContent(it);
            itens.Add(it);
        }
        mod.Logger.Info($"Itens gerados: {itens.Count}");
    }

    public static int ItemDaOrigem(Origem o, Tipo t)
    {
        if (porOrigem.Count == 0)
            foreach (ItemGerado it in itens)
                if (it.D.Tipo is Tipo.Minerio or Tipo.Barra or Tipo.Material && !porOrigem.ContainsKey((it.D.Origem, it.D.Tipo)))
                    porOrigem[(it.D.Origem, it.D.Tipo)] = it.Type;
        return porOrigem.TryGetValue((o, t), out int tipo) ? tipo : 0;
    }

    // material que as receitas de uma origem pedem: o do catálogo ou, no Senhor da Lua Restaurado, o Fio Lunar
    public static int MaterialDaOrigem(Origem o)
    {
        int m = ItemDaOrigem(o, Tipo.Material);
        if (m <= 0 && o == Origem.SenhorDaLuaRestaurado)
            m = ModContent.ItemType<global::Ruptura.Content.NPCs.Chefes.LuaRestaurada.FioLunar>();
        return m;
    }

    // todos os minérios, barras ou materiais de uma origem, na ordem do catálogo
    static readonly Dictionary<(Origem, Tipo), List<int>> listas = new();
    static readonly List<int> vazia = new();

    public static IReadOnlyList<int> Lista(Origem o, Tipo t)
    {
        if (listas.Count == 0)
            foreach (ItemGerado it in itens)
                if (it.D.Tipo is Tipo.Minerio or Tipo.Barra or Tipo.Material)
                {
                    if (!listas.TryGetValue((it.D.Origem, it.D.Tipo), out var l)) listas[(it.D.Origem, it.D.Tipo)] = l = new List<int>();
                    l.Add(it.Type);
                }
        return listas.TryGetValue((o, t), out var r) ? r : vazia;
    }

    // "qualquer material de <origem>": as receitas aceitam todos os materiais da origem, então todo material serve para algo
    static readonly Dictionary<Origem, RecipeGroup> grupos = new();
    static readonly HashSet<Origem> semGrupo = new();

    public static bool GrupoDeMateriais(Origem o, out RecipeGroup grupo)
    {
        grupo = default;
        if (semGrupo.Contains(o)) return false;
        if (grupos.TryGetValue(o, out grupo)) return true;
        var mats = Lista(o, Tipo.Material);
        if (mats.Count < 2) { semGrupo.Add(o); return false; }
        try
        {
            int primeiro = mats[0];
            int[] todos = new int[mats.Count];
            for (int i = 0; i < todos.Length; i++) todos[i] = mats[i];
            grupo = RecipeGroup.Register("Ruptura:Material" + o, () =>
                (Terraria.Localization.Language.ActiveCulture.Name.StartsWith("pt") ? "Qualquer material: " : "Any material: ") + Lang.GetItemNameValue(primeiro), todos);
            if (grupo.IsNull) { semGrupo.Add(o); return false; }
            grupos[o] = grupo;
            return true;
        }
        catch (Exception)
        {
            semGrupo.Add(o);
            return false;
        }
    }

    public static void Limpar()
    {
        itens.Clear();
        porOrigem.Clear();
        listas.Clear();
        Escudos.Limpar();
        grupos.Clear();
        semGrupo.Clear();
    }
}

// Gatilhos e efeitos. Poucos componentes que todos os itens usam.
public static class Motor
{
    public static NPC MaisPerto(Vector2 de, float raio, int ignorar)
    {
        NPC melhor = default;
        float d = raio;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.whoAmI == ignorar || !n.CanBeChasedBy()) continue;
            float dist = Vector2.Distance(n.Center, de);
            if (dist < d) { d = dist; melhor = n; }
        }
        return melhor;
    }

    public static void Golpe(Player p, NPC n, int dano, DamageClass classe, float recuo = 0f)
    {
        if (n.IsNull || !n.active || n.dontTakeDamage || n.friendly || dano <= 0) return;
        n.SimpleStrikeNPC(dano, Math.Sign(n.Center.X - p.Center.X), false, recuo, classe);
    }

    public static void Area(Player p, Vector2 centro, float raio, int dano, DamageClass classe, int poeira)
    {
        foreach (NPC n in Main.ActiveNPCs)
            if (!n.friendly && !n.dontTakeDamage && n.lifeMax > 5 && Vector2.Distance(n.Center, centro) < raio + n.width / 2f)
                Golpe(p, n, dano, classe, 3f);
        for (int i = 0; i < 16; i++)
        {
            Dust d = Dust.NewDustPerfect(centro, poeira, Main.rand.NextVector2Circular(raio / 10f, raio / 10f), 80, default, 1.3f);
            d.noGravity = true;
        }
    }

    static int efeitoAtual;

    static int Tiro(Player p, DefItem d, Vector2 de, Vector2 vel, int dano, int bandeiras, DamageClass classe, int sprite = -1)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        // cada efeito de cada item tem o seu sprite, sempre o mesmo (antes era sorteado a cada tiro)
        int s = sprite >= 0 ? sprite : d.Tema.Projetil(Arte.Hash(d.Id) + 1 + efeitoAtual);
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), de, vel, ModContent.ProjectileType<ProjDisparo>(), dano, 2f, p.whoAmI,
            s, bandeiras | ProjDisparo.Efeito | ProjDisparo.DaOrigem(d.Origem), 0);
        if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = classe;
        return i;
    }

    static int Efeito(Player p, ModoEfeito modo, Vector2 em, Vector2 vel, int dano, DefItem d, float extra = 0f)
    {
        if (p.whoAmI != Main.myPlayer) return -1;
        int i = Projectile.NewProjectile(p.GetSource_FromThis(), em, vel, ModContent.ProjectileType<ProjEfeito>(), dano, 3f, p.whoAmI,
            (int)modo, (int)d.Origem, extra);
        if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = ItemGerado.Classe(d.Grupo);
        return i;
    }

    // ---------------------------------------------------------------- gatilhos
    // 0.7.2: quase todos os gatilhos valem ao usar a arma (não precisam acertar ninguém). Só 3 dependem de acerto:
    // ao matar (1), no acerto crítico (2) e no primeiro golpe em cada inimigo (16). 4 e 5 são ao levar dano / aparar.
    public static bool PorAcerto(Gatilho g) => (int)g is 1 or 2 or 16;
    public static bool PorUso(Gatilho g) => (int)g >= 0 && !PorAcerto(g) && (int)g is not (4 or 5);

    public static bool Gatilho(Player p, DefItem d, NPC alvo, bool critico, bool matou, GeradosPlayer gp)
    {
        int g = (int)d.Gatilho;
        if (g < 0) return false;
        string chave = d.Id;
        switch (g)
        {
            case 1: return matou;
            case 2: return critico && gp.Livre(chave, 15);
            case 3: return gp.Conta(chave) % 3 == 0;
            case 4: case 5: return false;            // tratados quando o jogador toma dano
            case 16: return !alvo.IsNull && alvo.GetGlobalNPC<GeradosNPC>().PrimeiroGolpe(p.whoAmI);
            case 22: return gp.Livre(chave, 600);
        }
        bool cond = g switch
        {
            0 => true,
            6 => gp.UsoContinuo > 60,
            7 => p.velocity.LengthSquared() < 0.25f,
            8 => Math.Abs(p.velocity.X) > 4f,
            9 => p.velocity.Y != 0f,
            10 => p.wet,
            11 => !Main.dayTime,
            12 => p.statLife < p.statLifeMax2 / 3,
            13 => BarraCheia(p, d.Grupo),
            14 => !alvo.IsNull && Vector2.Distance(p.Center, alvo.Center) < 160f,
            15 => !alvo.IsNull && Vector2.Distance(p.Center, alvo.Center) > 480f,
            17 => gp.TempoDesdeTroca < 180,
            18 => gp.TempoDesdePocao < 600,
            19 => gp.TempoDesdePuloDuplo < 120,
            20 => !alvo.IsNull && alvo.boss,
            21 => InimigosPerto(p.Center, 400f) >= 3,
            23 => gp.TempoDesdeColeta < 300,
            24 => Main.raining || Main.invasionType > 0 || Main.bloodMoon || Main.eclipse || Main.pumpkinMoon || Main.snowMoon,
            _ => false,
        };
        return cond && gp.Livre(chave, 30);
    }

    static int InimigosPerto(Vector2 c, float r)
    {
        int n = 0;
        foreach (NPC x in Main.ActiveNPCs)
            if (x.CanBeChasedBy() && Vector2.Distance(x.Center, c) < r) n++;
        return n;
    }

    static bool BarraCheia(Player p, Grupo g) => g switch
    {
        Grupo.Ladino => p.GetModPlayer<ImpetoPlayer>().Cheio,
        Grupo.Necromante => global::Ruptura.Common.Medidores.Med.De(p).Cheio(global::Ruptura.Common.Medidores.Medidor.Almas),
        Grupo.Paladino => global::Ruptura.Common.Medidores.Med.De(p).Cheio(global::Ruptura.Common.Medidores.Medidor.Fe),
        Grupo.Bruxo => p.GetModPlayer<PactoPlayer>().Transe,
        Grupo.Mago => p.statMana >= p.statManaMax2,
        _ => p.statLife >= p.statLifeMax2,
    };

    // ---------------------------------------------------------------- disparo de um item num acerto
    public static void AoAcertar(Player p, DefItem d, NPC alvo, int dano, bool critico, bool matou)
    {
        // ferramentas continuam disparando no acerto; armas e acessórios só nos 3 gatilhos de acerto
        bool ferramenta = d.Tipo is Tipo.Picareta or Tipo.Machado or Tipo.Martelo or Tipo.Broca;
        if (!ferramenta && !PorAcerto(d.Gatilho)) return;
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        if (!gp.PodeEfeito()) return;
        if (!Gatilho(p, d, alvo, critico, matou, gp)) return;
        Aplicar(p, d, d.Efeito, alvo, dano);
        if (d.Efeito2 != Gerados.Efeito.Nenhum) Aplicar(p, d, d.Efeito2, alvo, (int)(dano * 0.7f));
    }

    // 0.7.2: disparo ao usar. O alvo é o inimigo mais perto do cursor (ou do jogador); sem inimigo, o efeito sai no cursor.
    public static void AoUsar(Player p, DefItem d, int dano)
    {
        if (p.whoAmI != Main.myPlayer || !PorUso(d.Gatilho)) return;
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        NPC alvo = MaisPerto(Main.MouseWorld, Regua.P(10f), -1);
        if (alvo.IsNull) alvo = MaisPerto(p.Center, Regua.P(14f), -1);
        if (!Gatilho(p, d, alvo, false, false, gp)) return;
        if (!gp.PodeEfeito()) return;
        Vector2 onde = !alvo.IsNull ? alvo.Center : Main.MouseWorld;
        Aplicar(p, d, d.Efeito, alvo, dano, onde);
        if (d.Efeito2 != Gerados.Efeito.Nenhum) Aplicar(p, d, d.Efeito2, alvo, (int)(dano * 0.7f), onde);
    }

    // ---------------------------------------------------------------- golpe de assinatura (armas de assinatura de chefe)
    // A cada 4 usos (no máximo um a cada 2,5 s), a arma solta um ataque do tamanho dos ataques do chefe de onde veio.
    public static readonly string[] AssinaturaPt =
    {
        "uma chuva de meteoros cai em volta do cursor",
        "uma coroa de estacas de gelo rompe o chão em volta do cursor",
        "três colunas de raio caem no cursor",
        "um buraco negro abre no cursor e puxa tudo para ele",
        "uma nova de cristal explode no cursor em 16 estilhaços",
        "três nuvens tóxicas cobrem o chão em volta do cursor",
        "dois gêiseres sobem e uma onda gigante corre pelo chão",
        "o chão estoura em 5 pontos em linha até o cursor",
        "8 lâminas giram para fora do jogador e voltam",
        "um feixe sagrado desce no cursor com dois feixes menores ao lado",
    };
    public static readonly string[] AssinaturaEn =
    {
        "a meteor shower falls around the cursor",
        "a crown of ice spikes bursts from the ground around the cursor",
        "three lightning columns strike the cursor",
        "a black hole opens at the cursor and pulls everything in",
        "a crystal nova bursts at the cursor in 16 shards",
        "three toxic clouds cover the ground around the cursor",
        "two geysers rise and a giant wave runs along the ground",
        "the ground bursts in 5 points in a line to the cursor",
        "8 blades spin out from you and come back",
        "a holy beam descends on the cursor with two smaller beams beside it",
    };

    public static void Assinatura(Player p, DefItem d, int dano)
    {
        if (p.whoAmI != Main.myPlayer || d.Nivel < 2 || d.Tipo != Tipo.Arma) return;
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        string chave = d.Id + "#ass";
        if (gp.Conta(chave) % 4 != 0 || !gp.Livre(chave, 150)) return;
        int item = p.HeldItem.type;
        DamageClass c = ItemGerado.Classe(d.Grupo, d.Familia);
        Vector2 cur = Main.MouseWorld;
        int forte = (int)(dano * 1.6f);
        float antes = Regua.Abrir(Regua.DoItem(d));
        try
        {
            switch (Estilo.ElementoDe(d.Origem))
            {
                case Elemento.Fogo:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 alvo = cur + new Vector2((i - 2.5f) * Regua.P(2.6f), 0f);
                        Vector2 de = alvo + new Vector2(Main.rand.NextFloat(-120f, 120f) - Regua.P(3f), -Regua.P(14f) - i * 30f);
                        Estilo.Novo(p, EstiloProj.Queda, de, (alvo - de).SafeNormalize(Vector2.UnitY) * 15f, forte / 3, item, 36f, c);
                    }
                    break;
                case Elemento.Gelo:
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 q = Estilo.Chao(cur + new Vector2((i - 5.5f) * Regua.P(1.3f), -Regua.P(3f)), 40);
                        Estilo.Tiro(p, d, q + new Vector2(0f, 8f), new Vector2(0f, -13f - i % 3 * 2f), forte / 5, ProjDisparo.Atravessa | ProjDisparo.Grande);
                    }
                    break;
                case Elemento.Raio:
                    for (int i = -1; i <= 1; i++)
                        Estilo.Novo(p, EstiloProj.Raio, cur + new Vector2(i * Regua.P(4f), 0f), Vector2.Zero, (int)(forte * (i == 0 ? 0.6f : 0.4f)), item, 0f, c);
                    break;
                case Elemento.Vazio:
                    Projectile.NewProjectile(p.GetSource_FromThis(), cur, Vector2.Zero, Estilo.TipoEfeito, 0, 0f, p.whoAmI, (int)ModoEfeito.Fenda, (int)d.Origem, 0);
                    Estilo.Novo(p, EstiloProj.Nuvem, cur, Vector2.Zero, Math.Max(1, forte / 6), item, 70f, c);
                    FxTema.Explosao(cur, Visual.Abissal, FxTema.CorDe(d), 40f, item);
                    break;
                case Elemento.Cristal:
                    for (int i = 0; i < 16; i++)
                        Estilo.Tiro(p, d, cur, (MathHelper.TwoPi * i / 16f).ToRotationVector2() * 12f, forte / 6, ProjDisparo.Atravessa | ProjDisparo.Grande);
                    FxTema.Explosao(cur, Visual.Puro, FxTema.CorDe(d), 34f, item);
                    break;
                case Elemento.Veneno:
                    for (int i = -1; i <= 1; i++)
                        Estilo.Novo(p, EstiloProj.Nuvem, Estilo.Chao(cur + new Vector2(i * Regua.P(5f), -Regua.P(2f)), 40) - new Vector2(0f, Regua.P(1.5f)), Vector2.Zero, Math.Max(1, forte / 8), item, 70f, c);
                    break;
                case Elemento.Agua:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Estilo.Novo(p, EstiloProj.Raio, Estilo.Chao(cur + new Vector2(s * Regua.P(3f), 0f), 40), Vector2.Zero, forte / 3, item, 1f, c);
                        Projectile.NewProjectile(p.GetSource_FromThis(), Estilo.Chao(p.Center, 30) - new Vector2(0f, 55f), new Vector2(s * 10f, 0f), Estilo.TipoEfeito,
                            forte / 3, 6f, p.whoAmI, (int)ModoEfeito.Onda, (int)d.Origem, 0);
                    }
                    break;
                case Elemento.Terra:
                {
                    Vector2 dir = (cur - p.Center).SafeNormalize(new Vector2(p.direction, 0f));
                    for (int i = 1; i <= 5; i++)
                        Estilo.Novo(p, EstiloProj.Rombo, p.Center + dir * Regua.P(2.6f) * i, Vector2.Zero, forte / 3, item, 22f + 3f * i, c);
                    break;
                }
                case Elemento.Metal:
                    for (int i = 0; i < 8; i++)
                    {
                        int k = Estilo.Novo(p, EstiloProj.Lamina, p.Center, (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 11f, forte / 4, item, 2f, c);
                        if (k >= 0) Main.projectile[k].scale = 3.4f;
                    }
                    break;
                default: // Luz
                    for (int i = -1; i <= 1; i++)
                        Estilo.Novo(p, EstiloProj.Raio, cur + new Vector2(i * Regua.P(3.5f), 0f), Vector2.Zero, (int)(forte * (i == 0 ? 0.7f : 0.35f)), item, 0f, c);
                    FxTema.Explosao(cur, Visual.Sagrado, FxTema.CorDe(d), 40f, item);
                    break;
            }
        }
        finally { Regua.Fechar(antes); }
        if (!Main.dedServ)
        {
            SonsItens.Tocar(d, cur, 1f, -0.4f);
            Vfx.Clarao(d.Tema.Cor, 0.18f);
        }
        TremorTela.Somar(6f);
    }

    public static void AoTomarDano(Player p, DefItem d, int danoRecebido)
    {
        int g = (int)d.Gatilho;
        if (g != 4 && !(g == 5 && Main.rand.NextBool(2))) return;
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        if (!gp.PodeEfeito() || !gp.Livre(d.Id, 60)) return;
        NPC alvo = MaisPerto(p.Center, 480f, -1);
        int dano = Math.Max(ItemGerado.DanoFinal(d), 10 + d.Estagio * 6) + danoRecebido;
        Aplicar(p, d, d.Efeito, alvo, dano);
        if (d.Efeito2 != Gerados.Efeito.Nenhum) Aplicar(p, d, d.Efeito2, alvo, (int)(dano * 0.7f));
    }

    // aparar de verdade (Paladino): os itens de "ao aparar" disparam sempre, e mais forte
    public static void AoAparar(Player p, DefItem d)
    {
        if ((int)d.Gatilho != 5) return;
        GeradosPlayer gp = p.GetModPlayer<GeradosPlayer>();
        if (!gp.PodeEfeito() || !gp.Livre(d.Id, 30)) return;
        NPC alvo = MaisPerto(p.Center, 480f, -1);
        int dano = (int)(Math.Max(ItemGerado.DanoFinal(d), 10 + d.Estagio * 6) * 1.5f);
        Aplicar(p, d, d.Efeito, alvo, dano);
        if (d.Efeito2 != Gerados.Efeito.Nenhum) Aplicar(p, d, d.Efeito2, alvo, (int)(dano * 0.7f));
    }

    // ---------------------------------------------------------------- os efeitos
    // 0.7.2: cada efeito tem um desenho próprio, no visual do item, e tudo fica 5x maior (8x nas armas de assinatura)
    public static void Aplicar(Player p, DefItem d, Efeito ef, NPC alvo, int dano, Vector2? onde = null)
    {
        float antes = Regua.Abrir(Regua.DoItem(d));
        try { AplicarEfeito(p, d, ef, alvo, dano, onde); }
        finally { Regua.Fechar(antes); }
    }

    static void Fx(Vector2 c, Visual v, Color cor, float raio, int semente)
    {
        if (!Main.dedServ) FxTema.Explosao(c, v, cor, raio, semente);
    }

    // uma linha de partículas do visual entre dois pontos (correntes, roubos de vida, trocas)
    static void Linha(Vector2 a, Vector2 b, Visual v, Color cor, float tam)
    {
        if (Main.dedServ) return;
        int n = Math.Clamp((int)(Vector2.Distance(a, b) / 40f), 3, 24);
        for (int i = 0; i <= n; i++) FxTema.Rastro(Vector2.Lerp(a, b, i / (float)n), Vector2.Zero, v, cor, tam);
    }

    static void AplicarEfeito(Player p, DefItem d, Efeito ef, NPC alvo, int dano, Vector2? onde)
    {
        Tema t = d.Tema;
        DamageClass c = ItemGerado.Classe(d.Grupo);
        bool tem = !alvo.IsNull;
        Vector2 em = tem ? alvo.Center : onde ?? p.Center;
        GeradosNPC gn = tem ? alvo.GetGlobalNPC<GeradosNPC>() : null;
        bool comum = tem && !alvo.boss && alvo.knockBackResist > 0f;
        int e = (int)ef;
        efeitoAtual = e;
        Visual vis = FxTema.De(d);
        Color cor = FxTema.CorDe(d);
        int sem = Arte.Hash(d.Id) + e * 131;
        switch (e)
        {
            case 0: // ricochete
            {
                NPC outro = MaisPerto(em, 600f, tem ? alvo.whoAmI : -1);
                if (!outro.IsNull) { Tiro(p, d, em, (outro.Center - em).SafeNormalize(Vector2.UnitX) * 12f, dano / 2, ProjDisparo.Teleguiado, c); Linha(em, outro.Center, vis, cor, 2f); }
                Fx(em, vis, cor, 6f, sem);
                break;
            }
            case 1: // perfurar: golpe extra que ignora a defesa, uma lança de luz do jogador até o alvo
                if (tem) Golpe(p, alvo, dano / 4 + alvo.defense / 2, c);
                Linha(p.Center, em, Visual.Puro, cor, 3f);
                Fx(em, Visual.Puro, cor, 8f, sem);
                break;
            case 2: // dividir em 3
                for (int i = 0; i < 3; i++) Tiro(p, d, em, (MathHelper.TwoPi * i / 3f + Main.rand.NextFloat()).ToRotationVector2() * 9f, (int)(dano * 0.4f), 0, c);
                if (!Main.dedServ) Vfx.Soltar(Vfx.PAnelFino, em, Vector2.Zero, cor, 10f, 20, 3f);
                break;
            case 3: // explosão
                Efeito(p, ModoEfeito.Explosao, em, Vector2.Zero, dano / 2, d);
                break;
            case 4: // corrente elétrica: salta para até 4 inimigos
            {
                int saltos = 0;
                Vector2 de = em;
                foreach (NPC n in Main.ActiveNPCs)
                {
                    if (saltos >= 4) break;
                    if ((tem && n.whoAmI == alvo.whoAmI) || !n.CanBeChasedBy() || Vector2.Distance(n.Center, em) > 600f) continue;
                    Golpe(p, n, (int)(dano * 0.35f), c);
                    Linha(de, n.Center, Visual.Eletrico, cor, 2.4f);
                    de = n.Center;
                    saltos++;
                }
                if (tem) Golpe(p, alvo, (int)(dano * 0.25f), c);
                Fx(em, Visual.Eletrico, cor, 8f, sem);
                break;
            }
            case 5: // marcar o alvo
                if (gn != null) gn.Marcado = 300;
                if (!Main.dedServ) { Vfx.Choque(em, cor, 30f, 26, 2); Vfx.Soltar(Vfx.PEstrela, em, Vector2.Zero, cor, 18f, 30, 0f, 1f, 0f, 0.05f); }
                break;
            case 6: // fenda que puxa
                Efeito(p, ModoEfeito.Fenda, em, Vector2.Zero, 0, d);
                break;
            case 7: // parar o tempo na área
                foreach (NPC n in Main.ActiveNPCs)
                    if (!n.friendly && Vector2.Distance(n.Center, em) < 420f) n.GetGlobalNPC<GeradosNPC>().Parado = n.boss ? 20 : 60;
                if (!Main.dedServ)
                {
                    Vfx.Choque(em, Color.White, 84f, 30, 3);
                    for (int i = 0; i < 12; i++) Vfx.Soltar(Vfx.PEstrela, em + Main.rand.NextVector2Circular(80f, 80f), Vector2.Zero, Color.Lerp(cor, Color.White, 0.6f), 5f, 60, 0f, 1f);
                    Vfx.Clarao(Color.White, 0.12f);
                }
                break;
            case 8: // um projétil sobe do chão até o alvo
            {
                Vector2 de = em + new Vector2(Main.rand.NextFloat(-40, 40), 300f);
                Tiro(p, d, de, new Vector2(0, -14f), dano / 2, ProjDisparo.Atravessa | ProjDisparo.Grande, c);
                Fx(de, Visual.Telurico, cor, 8f, sem);
                break;
            }
            case 9: // apagar a luz
                if (tem) { alvo.AddBuff(BuffID.Confused, 150); alvo.AddBuff(BuffID.Darkness, 150); }
                Fx(em, Visual.Corrompido, cor, 10f, sem);
                break;
            case 10: // acender a área
                Efeito(p, ModoEfeito.Luz, em, Vector2.Zero, 0, d);
                foreach (NPC n in Main.ActiveNPCs)
                    if (!n.friendly && Vector2.Distance(n.Center, em) < 600f) n.GetGlobalNPC<GeradosNPC>().Marcado = Math.Max(n.GetGlobalNPC<GeradosNPC>().Marcado, 120);
                break;
            case 11: // eco no compasso: anéis de som que se repetem
                if (gn != null) gn.Agendar(p.whoAmI, 30, dano / 2, c, t.Poeira, false);
                if (!Main.dedServ) for (int i = 0; i < 3; i++) Vfx.Soltar(Vfx.PAnelFino, em, Vector2.Zero, cor, 6f, 18 + i * 8, 1.6f + i * 0.4f);
                break;
            case 12: // infectar o chão
                Efeito(p, ModoEfeito.Zona, Chao(em) - new Vector2(0f, 24f), Vector2.Zero, Math.Max(1, dano / 5), d);
                break;
            case 13: // transformar inimigo fraco
                if (tem && comum && alvo.lifeMax <= 150 && !alvo.townNPC && !alvo.SpawnedFromStatue && Main.rand.NextBool(6))
                {
                    alvo.Transform(NPCID.Bunny);
                    SoundEngine.PlaySound(SoundID.Item6, alvo.Center);
                }
                Fx(em, Visual.Puro, cor, 7f, sem);
                break;
            case 14: // plantar ou colher
                if (Main.rand.NextBool(4))
                {
                    int[] ervas = { ItemID.Daybloom, ItemID.Blinkroot, ItemID.Moonglow, ItemID.Waterleaf, ItemID.Deathweed, ItemID.Shiverthorn };
                    Item.NewItem(p.GetSource_FromThis(), em, Vector2.One * 8, ervas[Main.rand.Next(ervas.Length)]);
                }
                Fx(em, Visual.Telurico, new Color(120, 220, 90), 7f, sem);
                break;
            case 15: // barreira
                Efeito(p, ModoEfeito.Barreira, Vector2.Lerp(p.Center, em, 0.5f), Vector2.Zero, Math.Max(1, dano / 4), d);
                break;
            case 16: // órbita protetora
                if (p.ownedProjectileCounts[ModContent.ProjectileType<ProjEfeito>()] < 10)
                    Efeito(p, ModoEfeito.Orbita, p.Center, Vector2.Zero, (int)(dano * 0.4f), d, Main.rand.NextFloat(MathHelper.TwoPi));
                break;
            case 17: // servo temporário
                if (p.whoAmI == Main.myPlayer)
                {
                    int tipo = Registro.Itens.Count > 0 ? (ItemLoader.GetItem(p.HeldItem.type) is ItemGerado ? p.HeldItem.type : Registro.Itens[0].Type) : 0;
                    int i = Projectile.NewProjectile(p.GetSource_FromThis(), p.Center, Vector2.Zero, ModContent.ProjectileType<ProjServo>(),
                        Math.Max(1, dano / 2), 2f, p.whoAmI, 0, tipo, 1);
                    if (i >= 0 && i < Main.maxProjectiles) Main.projectile[i].DamageType = c;
                }
                if (!Main.dedServ) { Vfx.Choque(p.Center, cor, 20f, 22, 2); Vfx.Soltar(Vfx.PEstrela, p.Center, Vector2.Zero, cor, 14f, 24, 0f, 1f, 0f, 0.08f); }
                break;
            case 18: // roubo de vida: a vida vem do alvo até o jogador
                p.Heal(Math.Clamp(dano / 20, 1, 6));
                Linha(em, p.Center, Visual.Corrompido, new Color(255, 60, 80), 2.4f);
                break;
            case 19: // escudo curto
                p.GetModPlayer<GeradosPlayer>().Escudo = 180;
                if (!Main.dedServ) { Vfx.Choque(p.Center, cor, 14f, 20, 2); Vfx.Soltar(Vfx.PGlow, p.Center, Vector2.Zero, cor * 0.5f, 18f, 30); }
                break;
            case 20: // troca de lugar
                if (tem && comum && alvo.width <= 60 && !Collision.SolidCollision(alvo.position, p.width, p.height))
                {
                    Vector2 a = p.position, b = alvo.Center - new Vector2(p.width / 2f, p.height / 2f);
                    Fx(p.Center, Visual.Abissal, cor, 7f, sem);
                    p.Teleport(b, TeleportationStyleID.RodOfDiscord);
                    alvo.Center = a + new Vector2(p.width / 2f, p.height / 2f);
                    Fx(alvo.Center, Visual.Abissal, cor, 7f, sem + 1);
                }
                break;
            case 21: if (tem) alvo.AddBuff(BuffID.Slow, 180); Fx(em, Visual.Glacial, cor, 5f, sem); break;
            case 22: if (tem) alvo.AddBuff(d.Estagio >= 3 ? BuffID.Venom : BuffID.Poisoned, 240); Fx(em, Visual.Venenoso, cor, 6f, sem); break;
            case 23: if (tem) alvo.AddBuff(Queimadura(d), 240); Fx(em, Visual.Igneo, cor, 6f, sem); break;
            case 24: // congelar
                if (tem) { alvo.AddBuff(BuffID.Frostburn, 180); if (gn != null) gn.Parado = alvo.boss ? 10 : 30; }
                Fx(em, Visual.Glacial, cor, 9f, sem);
                break;
            case 25: // empurrão forte
                if (comum) alvo.velocity += (alvo.Center - p.Center).SafeNormalize(Vector2.UnitX) * 9f * alvo.knockBackResist;
                if (!Main.dedServ) Vfx.Choque(em, cor, 26f, 18, 2);
                break;
            case 26: // puxão
                if (comum) alvo.velocity = (p.Center - alvo.Center).SafeNormalize(Vector2.UnitX) * 9f;
                Linha(em, p.Center, Visual.Abissal, cor, 2f);
                break;
            case 27: // chuva de estilhaços
                for (int i = 0; i < 5; i++)
                    Tiro(p, d, em + new Vector2(Main.rand.NextFloat(-200, 200), -460f), new Vector2(Main.rand.NextFloat(-1, 1), 13f), dano / 3, ProjDisparo.Atravessa, c);
                Fx(em + new Vector2(0f, -460f), Visual.Cosmico, cor, 8f, sem);
                break;
            case 28: // clone que repete o golpe
                if (gn != null) gn.Agendar(p.whoAmI, 20, (int)(dano * 0.6f), c, DustID.Shadowflame, true);
                Fx(em, Visual.Corrompido, cor, 6f, sem);
                break;
            case 29: // mais rápido
                p.GetModPlayer<GeradosPlayer>().Pressa = 180;
                if (!Main.dedServ) for (int i = 0; i < 8; i++) FxTema.Rastro(p.Center + Main.rand.NextVector2Circular(30f, 30f), new Vector2(-p.direction * 6f, 0f), Visual.Eletrico, cor, 3f);
                break;
            case 30: // ataca mais rápido
                p.GetModPlayer<GeradosPlayer>().Ritmo = 180;
                if (!Main.dedServ) for (int i = 0; i < 2; i++) Vfx.Soltar(Vfx.PAnelFino, p.Center, Vector2.Zero, cor, 8f, 16 + i * 8, 1.4f);
                break;
            case 31: // onda de choque no chão
                for (int s = -1; s <= 1; s += 2)
                    Efeito(p, ModoEfeito.Onda, Chao(em) - new Vector2(0, 44), new Vector2(s * 9f, 0), dano / 2, d);
                break;
            case 32: // lâmina que volta
                Tiro(p, d, p.Center, (em - p.Center).SafeNormalize(Vector2.UnitX) * 13f, dano / 2, ProjDisparo.Volta | ProjDisparo.Atravessa, c);
                break;
            case 33: p.GetModPlayer<GeradosPlayer>().Rastro = 120; p.GetModPlayer<GeradosPlayer>().RastroDef = d; break;
            case 34: // marca que explode depois
                if (gn != null) gn.Agendar(p.whoAmI, 60, (int)(dano * 0.8f), c, t.Poeira, false, explode: true);
                if (!Main.dedServ) { Vfx.Soltar(Vfx.PAnel, em, Vector2.Zero, cor, 30f, 60, -0.3f); Vfx.Soltar(Vfx.PEstrela, em, Vector2.Zero, cor, 12f, 60, 0f, 1f, 0f, 0.1f); }
                break;
            case 35: // cura aliados
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player a = Main.player[i];
                    if (a.active && !a.dead && Vector2.Distance(a.Center, p.Center) < 600f && (a.team == p.team || a == p))
                        a.Heal(3 + d.Estagio * 2);
                }
                Fx(p.Center, Visual.Sagrado, cor, 10f, sem);
                break;
            case 36: // rouba as melhorias do alvo
                if (tem)
                {
                    for (int i = alvo.buffType.Length - 1; i >= 0; i--)
                        if (alvo.buffType[i] > 0 && !Main.debuff[alvo.buffType[i]]) alvo.DelBuff(i);
                    p.GetModPlayer<GeradosPlayer>().Furia = 180;
                }
                Linha(em, p.Center, Visual.Sagrado, new Color(255, 215, 90), 2f);
                Fx(em, Visual.Corrompido, cor, 6f, sem);
                break;
            case 37: // atravessa paredes
                Tiro(p, d, p.Center, (em - p.Center).SafeNormalize(Vector2.UnitX) * 11f, dano / 2, ProjDisparo.Atravessa | ProjDisparo.Teleguiado, c);
                break;
            case 38: // bumerangue
                Tiro(p, d, p.Center, (em - p.Center).SafeNormalize(Vector2.UnitX) * 12f, dano / 2, ProjDisparo.Volta, c);
                break;
            case 39: // tiro carregado extra
                Tiro(p, d, p.Center, (em - p.Center).SafeNormalize(Vector2.UnitX) * 14f, dano, ProjDisparo.Grande, c);
                if (!Main.dedServ) Vfx.Carga(p.Center, cor, 18f, 6);
                break;
        }
    }

    // a queimadura acompanha o tema e a fase do jogo: geada nos temas de gelo, chama amaldiçoada, fogo infernal no hardmode
    static int Queimadura(DefItem d)
    {
        int b = d.Tema.Debuff;
        if (b is BuffID.Frostburn or BuffID.Frostburn2 or BuffID.CursedInferno or BuffID.ShadowFlame or BuffID.OnFire3) return b;
        return d.Estagio >= 6 ? BuffID.OnFire3 : BuffID.OnFire;
    }

    static Vector2 Chao(Vector2 de)
    {
        int x = (int)(de.X / 16f), y = (int)(de.Y / 16f);
        for (int i = 0; i < 25 && y < Main.maxTilesY - 10; i++, y++)
            if (WorldGen.SolidTile(x, y)) return new Vector2(de.X, y * 16f - 12f);
        return de;
    }
}

// Estado do jogador para gatilhos e efeitos.
public class GeradosPlayer : ModPlayer
{
    public readonly List<DefItem> Acessorios = new();
    public int Mascote;
    public int ConjuntoOrigem = -1;
    public int UsoContinuo, TempoDesdeTroca = 999, TempoDesdePocao = 999, TempoDesdeColeta = 999, TempoDesdePuloDuplo = 999;
    public int Escudo, Pressa, Ritmo, Furia, Rastro;
    public DefItem RastroDef;

    // ---- 0.7.0: estilos de uso
    public int Combo, TempoDesdeGolpe = 999;
    public float Calor;
    public int Superaquecida;
    int usoItem = -1, usos;
    // poderes dos acessórios (o mais forte de cada família) e o guardião do conjunto de armadura
    public DefItem AmuletoDef, AnelDef, EmblemaDef, BotasDef, AsasDef, EscudoDef, BerloqueDef, GuardiaoDef;
    public int AmuletoTipo, AnelTipo, EmblemaTipo, BotasTipo, AsasTipo, EscudoTipo, BerloqueTipo, GuardiaoTipo;
    public int AnelQtd, HitsEmblema, EscudoCd, BerloqueCd, AsasCd;
    // 0.7.2: passivas dos escudos
    public readonly HashSet<string> EscudosFeitos = new();
    public DefItem EscudoTiroDef, EscudoContraDef;
    public int EscudoTiroCd;

    // passo do combo de golpes: 0, 1, 2 (finalizador); recomeça depois de quase 1 s sem golpear
    public int ProximoPasso()
    {
        if (TempoDesdeGolpe > 50) Combo = 0;
        int passo = Combo % 3;
        Combo++;
        TempoDesdeGolpe = 0;
        return passo;
    }

    // conta os usos seguidos do mesmo item (a cada N usos sai o especial)
    public int ContarUso(int tipo)
    {
        if (tipo != usoItem) { usoItem = tipo; usos = 0; }
        return ++usos;
    }

    static int Forca(DefItem d) => d.Estagio * 3 + d.Nivel;

    public void Poder(DefItem d, int tipo)
    {
        switch (d.Familia)
        {
            case Familia.Amuleto: if (AmuletoDef == null || Forca(d) > Forca(AmuletoDef)) { AmuletoDef = d; AmuletoTipo = tipo; } break;
            case Familia.Anel: if (AnelDef == null || Forca(d) > Forca(AnelDef)) { AnelDef = d; AnelTipo = tipo; AnelQtd = 1 + d.Nivel; } break;
            case Familia.Emblema: if (EmblemaDef == null || Forca(d) > Forca(EmblemaDef)) { EmblemaDef = d; EmblemaTipo = tipo; } break;
            case Familia.Botas: if (BotasDef == null || Forca(d) > Forca(BotasDef)) { BotasDef = d; BotasTipo = tipo; } break;
            case Familia.Asas: if (AsasDef == null || Forca(d) > Forca(AsasDef)) { AsasDef = d; AsasTipo = tipo; } break;
            case Familia.EscudoAcc: if (EscudoDef == null || Forca(d) > Forca(EscudoDef)) { EscudoDef = d; EscudoTipo = tipo; } break;
            case Familia.Berloque: if (BerloqueDef == null || Forca(d) > Forca(BerloqueDef)) { BerloqueDef = d; BerloqueTipo = tipo; } break;
        }
    }

    readonly Dictionary<string, uint> recarga = new();
    readonly Dictionary<string, int> contagem = new();
    int itemAnterior = -1;
    float velYAnterior;
    int efeitosNoSegundo;
    uint segundo;

    public override void ResetEffects()
    {
        Acessorios.Clear();
        ConjuntoOrigem = -1;
        AmuletoDef = AnelDef = EmblemaDef = BotasDef = AsasDef = EscudoDef = BerloqueDef = GuardiaoDef = null;
        AnelQtd = 0;
        EscudosFeitos.Clear();
        EscudoTiroDef = EscudoContraDef = null;
    }

    public override void UpdateDead()
    {
        Escudo = Pressa = Ritmo = Furia = Rastro = 0;
        Calor = 0f; Superaquecida = 0; Combo = 0;
    }

    // Berloque: escapa uma vez da morte (recarga de 5 min; 4 e 3 min nos raros e de assinatura)
    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref Terraria.DataStructures.PlayerDeathReason damageSource)
    {
        if (BerloqueDef == null || BerloqueCd > 0) return true;
        BerloqueCd = 18000 - 3600 * BerloqueDef.Nivel;
        Player.statLife = Math.Max(1, Player.statLifeMax2 / 5);
        Player.SetImmuneTimeForAllTypes(120);
        if (!Main.dedServ)
        {
            Vfx.Estouro(Player.Center, BerloqueDef.Tema.Cor, 60f, 18);
            Vfx.Clarao(BerloqueDef.Tema.Cor, 0.35f);
            SonsItens.Classe("aparar_perfeito", Player.Center, 0.9f, -0.2f);
        }
        if (Player.whoAmI == Main.myPlayer)
            CombatText.NewText(Player.getRect(), BerloqueDef.Tema.Cor, Terraria.Localization.Language.ActiveCulture.Name.StartsWith("pt") ? "Escapou da morte!" : "Cheated death!", true);
        return false;
    }

    // limite de efeitos por segundo (celular)
    public bool PodeEfeito()
    {
        uint s = Main.GameUpdateCount / 60;
        if (s != segundo) { segundo = s; efeitosNoSegundo = 0; }
        return ++efeitosNoSegundo <= 10;
    }

    public bool Livre(string chave, int ticks)
    {
        uint agora = Main.GameUpdateCount;
        if (recarga.TryGetValue(chave, out uint ate) && agora < ate) return false;
        recarga[chave] = agora + (uint)ticks;
        return true;
    }

    public int Conta(string chave)
    {
        contagem.TryGetValue(chave, out int n);
        contagem[chave] = ++n;
        return n;
    }

    public override void PostUpdateEquips()
    {
        if (Superaquecida > 0) Player.GetAttackSpeed(DamageClass.Ranged) += 0.25f;
        if (Escudo > 0) Player.statDefense += 6;
        if (Pressa > 0) Player.moveSpeed += 0.2f;
        if (Ritmo > 0) Player.GetAttackSpeed(DamageClass.Generic) += 0.15f;
        if (Furia > 0) Player.GetDamage(DamageClass.Generic) += 0.08f;
    }

    public override void PostUpdate()
    {
        if (Escudo > 0) Escudo--;
        if (Pressa > 0) Pressa--;
        if (Ritmo > 0) Ritmo--;
        if (Furia > 0) Furia--;
        TempoDesdeTroca++; TempoDesdePocao++; TempoDesdeColeta++; TempoDesdePuloDuplo++;
        if (TempoDesdeGolpe < 999) TempoDesdeGolpe++;
        if (Superaquecida > 0)
        {
            Superaquecida--;
            if (Superaquecida == 0) Calor = 0f;
            if (Main.rand.NextBool(4)) Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.Smoke, 0f, -1.5f, 100, default, 1.1f).noGravity = true;
        }
        else if (Player.itemAnimation <= 0 && Calor > 0f) Calor = Math.Max(0f, Calor - 0.6f);
        if (EscudoCd > 0) EscudoCd--;
        if (EscudoTiroCd > 0) EscudoTiroCd--;
        Escudos.DesfazerTiro(Player, this);
        if (BerloqueCd > 0) BerloqueCd--;
        if (AsasCd > 0) AsasCd--;
        Poderes070();
        UsouAgora();
        if (Player.HeldItem.type != itemAnterior) { itemAnterior = Player.HeldItem.type; TempoDesdeTroca = 0; }
        UsoContinuo = Player.itemAnimation > 0 ? UsoContinuo + 1 : 0;
        bool noAr = Player.velocity.Y != 0f;
        if (noAr && velYAnterior > -2f && Player.velocity.Y < -5f && Player.jump > 0 && Player.controlJump) TempoDesdePuloDuplo = 0;
        velYAnterior = Player.velocity.Y;
        if (Rastro > 0)
        {
            Rastro--;
            if (Rastro % 8 == 0 && RastroDef != null && Player.whoAmI == Main.myPlayer)
                Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Bottom - new Vector2(0, 8), Vector2.Zero,
                    ModContent.ProjectileType<ProjEfeito>(), 6 + RastroDef.Estagio * 4, 0f, Player.whoAmI, (int)ModoEfeito.Rastro, (int)RastroDef.Origem);
        }
        // cosméticos no espaço de vaidade soltam a poeira da origem
        for (int i = 13; i < 20 && i < Player.armor.Length; i++)
            if (Player.armor[i].ModItem is CosmeticoGerado cg && Main.rand.NextBool(6))
            {
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, cg.D.Tema.Poeira, 0, 0, 150, default, 0.8f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
    }


    // 0.7.2: ao começar um uso (o contador da animação sobe), dispara os poderes "ao usar" da arma e dos acessórios
    int animAnterior;
    void UsouAgora()
    {
        Player p = Player;
        int anim = p.itemAnimation;
        bool comecou = anim > animAnterior && anim > 0;
        animAnterior = anim;
        if (!comecou || p.whoAmI != Main.myPlayer) return;
        Item it = p.HeldItem;
        if (it.IsNull || it.damage <= 0) return;
        int dano = Math.Max(1, p.GetWeaponDamage(it));
        if (it.ModItem is ItemGerado g && g.D.Tipo == Tipo.Arma)
        {
            Motor.AoUsar(p, g.D, dano);
            Motor.Assinatura(p, g.D, dano);
        }
        foreach (DefItem a in Acessorios)
            Motor.AoUsar(p, a, Math.Max(dano, 8 + a.Estagio * 5));
    }

    // ---------------------------------------------------------------- 0.7.0: poderes dos acessórios, todo tick
    void Poderes070()
    {
        Player p = Player;
        bool meu = p.whoAmI == Main.myPlayer;
        uint g = Main.GameUpdateCount;
        // Anel: estilhaços da origem orbitam em perspectiva (passam por trás e pela frente)
        if (AnelDef != null && meu)
        {
            int tem = 0;
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.type == Estilo.TipoEfeito && (int)q.ai[0] == EstiloProj.Orbita && ((int)q.ai[2] >> 4) == 0) tem++;
            for (int i = tem; i < AnelQtd; i++)
                Estilo.Novo(p, EstiloProj.Orbita, p.Center, Vector2.Zero, Estilo.DanoPoder(AnelDef, 0.45f), AnelTipo, i, ItemGerado.Classe(AnelDef.Grupo));
        }
        // guardião do conjunto de armadura
        if (GuardiaoDef != null && meu && g % 30 == 0)
        {
            bool tem = false;
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.type == Estilo.TipoEfeito && (int)q.ai[0] == EstiloProj.Orbita && ((int)q.ai[2] >> 4) == 2) tem = true;
            if (!tem) Estilo.Novo(p, EstiloProj.Orbita, p.Center, Vector2.Zero, Estilo.DanoPoder(GuardiaoDef, 0.8f), GuardiaoTipo, 32, ItemGerado.Classe(GuardiaoDef.Grupo));
        }
        // Amuleto: aura que passa o mal da origem para quem chega perto
        if (AmuletoDef != null)
        {
            float raio = 150f + 30f * AmuletoDef.Nivel;
            if (g % 30 == 0)
                foreach (NPC n in Main.ActiveNPCs)
                    if (!n.friendly && n.lifeMax > 5 && !n.dontTakeDamage && Vector2.Distance(n.Center, p.Center) < raio)
                        n.AddBuff(AmuletoDef.Tema.Debuff, 90);
            if (!Main.dedServ && g % 6 == 0)
            {
                float a = g * 0.07f;
                Vector2 q = p.Center + new Vector2(MathF.Cos(a) * raio, MathF.Sin(a) * raio * 0.35f);
                Vfx.Soltar(Vfx.PGlow, q, Vector2.Zero, AmuletoDef.Tema.Cor * 0.35f, 10f, 16);
            }
        }
        // Botas: correndo rápido, deixa um rastro da origem que fere
        if (BotasDef != null && Math.Abs(p.velocity.X) > 5.5f && g % 7 == 0 && meu)
            Projectile.NewProjectile(p.GetSource_FromThis(), p.Bottom - new Vector2(0, 8), Vector2.Zero, Estilo.TipoEfeito,
                Estilo.DanoPoder(BotasDef, 0.3f), 0f, p.whoAmI, (int)ModoEfeito.Rastro, (int)BotasDef.Origem);
        // Asas: voando, solta penas/estilhaços teleguiados para baixo
        if (AsasDef != null && AsasCd <= 0 && p.velocity.Y != 0f && p.controlJump && meu)
        {
            AsasCd = 75 - AsasDef.Nivel * 12;
            for (int i = -1; i <= 1; i++)
                Estilo.Tiro(p, AsasDef, p.Center, new Vector2(i * 4f, 6f), Estilo.DanoPoder(AsasDef, 0.4f), ProjDisparo.Teleguiado);
        }
    }

    // Escudo (acessório), 0.7.2: ao levar dano, solta a habilidade própria dele na direção do inimigo mais perto
    void EscudoReage()
    {
        if (EscudoDef == null || EscudoCd > 0) return;
        EscudoCd = 900 - 180 * EscudoDef.Nivel;
        Player p = Player;
        int dano = Estilo.DanoPoder(EscudoDef, 1.2f);
        NPC alvo = Motor.MaisPerto(p.Center, Regua.P(14f), -1);
        Vector2 mira = !alvo.IsNull ? (alvo.Center - p.Center).SafeNormalize(new Vector2(p.direction, 0f)) : new Vector2(p.direction, 0f);
        Escudos.Bater(p, EscudoDef, EscudoTipo, p.Center + mira * 24f, mira, dano, ItemGerado.Classe(EscudoDef.Grupo), false);
        p.SetImmuneTimeForAllTypes(Math.Max(p.immuneTime, 50));
        if (!Main.dedServ) SonsItens.Classe("aura_fe", p.Center, 0.7f, 0.2f);
    }

    // estilos que dependem do acerto: Bruxo amaldiçoa, Necromante ergue espectros, chicote estala, emblema chama o céu
    void Estilos070(DefItem arma, NPC alvo, NPC.HitInfo hit, int dano, bool matou)
    {
        Player p = Player;
        if (p.whoAmI != Main.myPlayer) return;
        GeradosNPC gn = alvo.GetGlobalNPC<GeradosNPC>();
        if (arma != null)
        {
            switch (arma.Familia)
            {
                case Familia.TomoMaldito: case Familia.Totem: case Familia.Talisma:
                    gn.Amaldicoar(p, alvo, arma, dano);
                    break;
                case Familia.CajadoOsso: case Familia.GrimorioOsso: case Familia.Foice:
                    if (matou && Estilo.Contar(p, EstiloProj.Espectro) < 3 && Main.rand.NextBool(arma.Familia == Familia.Foice ? 3 : 2))
                    {
                        int tipo = p.HeldItem.type;
                        Estilo.Novo(p, EstiloProj.Espectro, alvo.Center, new Vector2(0f, -3f), Math.Max(1, (int)(dano * 0.6f)), tipo, Main.rand.Next(3), ItemGerado.Classe(arma.Grupo));
                        SonsItens.Classe("servo_erguido", alvo.Center, 0.55f, 0.2f);
                    }
                    break;
                // chicote (0.7.2): o poder sai no estalo de cada chicotada (ProjChicote), sem contar acertos
            }
        }
        if (EmblemaDef != null && ++HitsEmblema >= 10 - 2 * EmblemaDef.Nivel)
        {
            HitsEmblema = 0;
            Estilo.DoCeu(p, EmblemaDef, EmblemaTipo, alvo.Center, Estilo.DanoPoder(EmblemaDef, 1.6f));
        }
    }

    DefItem DefDe(Item item) => !item.IsNull && item.ModItem is ItemGerado g ? g.D : null;

    // armas e ferramentas na mão disparam o gatilho delas (picaretas, machados, martelos e brocas também batem)
    static bool EhArma(DefItem d) => d != null && d.Tipo is Tipo.Arma or Tipo.Picareta or Tipo.Machado or Tipo.Martelo or Tipo.Broca;

    void Acertou(DefItem arma, NPC alvo, NPC.HitInfo hit, int dano)
    {
        bool matou = alvo.life <= 0;
        Estilos070(arma, alvo, hit, dano, matou);
        if (EhArma(arma)) Motor.AoAcertar(Player, arma, alvo, dano, hit.Crit, matou);
        foreach (DefItem a in Acessorios)
            Motor.AoAcertar(Player, a, alvo, Math.Max(dano, 8 + a.Estagio * 5), hit.Crit, matou);
        // conjunto completo: às vezes solta o poder da origem
        if (ConjuntoOrigem >= 0 && Main.rand.NextBool(7) && PodeEfeito())
        {
            Tema t = Tema.De((Origem)ConjuntoOrigem);
            alvo.AddBuff(t.Debuff, 180);
            for (int i = 0; i < 8; i++) Dust.NewDustPerfect(alvo.Center, t.Poeira, Main.rand.NextVector2Circular(3, 3)).noGravity = true;
        }
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Acertou(DefDe(item), target, hit, damageDone);

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        GeradosProjetil gp = proj.GetGlobalProjectile<GeradosProjetil>();
        if (gp.DeEfeito) return;   // efeitos não disparam efeitos
        Acertou(gp.Arma, target, hit, damageDone);
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        EscudoReage();
        Escudos.ContraAtacar(Player, this);
        DefItem arma = DefDe(Player.HeldItem);
        if (EhArma(arma)) Motor.AoTomarDano(Player, arma, info.Damage);
        foreach (DefItem a in Acessorios) Motor.AoTomarDano(Player, a, info.Damage);
    }

    public void Aparou()
    {
        DefItem arma = DefDe(Player.HeldItem);
        if (EhArma(arma)) Motor.AoAparar(Player, arma);
        foreach (DefItem a in Acessorios) Motor.AoAparar(Player, a);
    }

    public void BebeuPocao() => TempoDesdePocao = 0;
    public void Coletou() => TempoDesdeColeta = 0;
}

// Marca em cada projétil de qual item ele veio (e se é de um efeito, para não encadear sem fim).
public class GeradosProjetil : GlobalProjectile
{
    public override bool InstancePerEntity => true;

    public DefItem Arma;
    public bool DeEfeito;
    public int Mitico = -1;     // número do item mítico que disparou (Content/Miticos)

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        // a arma é marcada por quem dispara (ArmaGerada.Shoot); aqui só os efeitos
        if (projectile.type == ModContent.ProjectileType<ProjDisparo>() && ((int)projectile.ai[1] & ProjDisparo.Efeito) != 0)
            DeEfeito = true;
        if (projectile.type == ModContent.ProjectileType<ProjEfeito>())
            DeEfeito = true;
    }
}

// Estados dos inimigos: marcado, parado no tempo, ecos e marcas agendadas.
public class GeradosNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;

    public int Marcado, Parado, MarcaChicote;
    // 0.7.0: sangria (machados), maldição (Bruxo), perfuração (lanças de arremesso), facas presas e estalos de chicote
    public int Sangria, SangriaDps, Hex, HexT, Perfurado, PerfuradoT, Facas, FacasT, Estalos, EstalosT;
    int hexDono = -1;

    public void Sangrar(int tempo, int dps)
    {
        Sangria = Math.Max(Sangria, tempo);
        SangriaDps = Math.Max(SangriaDps, dps);
    }

    // cada acerto do Bruxo soma uma marca; na quinta, a maldição estoura e devolve um pouco de vida
    public void Amaldicoar(Player p, NPC npc, DefItem d, int dano)
    {
        if (hexDono != p.whoAmI) { hexDono = p.whoAmI; Hex = 0; }
        Hex++;
        HexT = 300;
        if (Hex < 5) return;
        Hex = 0;
        Motor.Area(p, npc.Center, 90f, dano * 3, ItemGerado.Classe(d.Grupo, d.Familia), d.Tema.Poeira);
        npc.AddBuff(d.Tema.Debuff, 300);
        p.Heal(Math.Max(1, p.statLifeMax2 / 50));
        if (!Main.dedServ)
        {
            Vfx.Choque(npc.Center, d.Tema.Cor, 90f, 20, 2);
            Vfx.Estouro(npc.Center, Color.Lerp(d.Tema.Cor, Color.Black, 0.4f), 46f, 12);
            SonsItens.Classe("pacto_pagar", npc.Center, 0.8f, -0.1f);
        }
    }

    public bool Estalar(int jogador)
    {
        Estalos = EstalosT > 0 ? Estalos + 1 : 1;
        EstalosT = 180;
        if (Estalos < 4) return false;
        Estalos = 0;
        return true;
    }

    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (Sangria <= 0) return;
        if (npc.lifeRegen > 0) npc.lifeRegen = 0;
        npc.lifeRegen -= SangriaDps * 2;
        damage = Math.Max(damage, Math.Max(1, SangriaDps / 4));
    }
    int tocadoPor;   // bit por jogador: já levou o primeiro golpe

    struct Agendado { public int Jogador, Tempo, Dano, Poeira; public DamageClass Classe; public bool Clone, Explode; }
    readonly List<Agendado> fila = new();

    public bool PrimeiroGolpe(int jogador)
    {
        int bit = 1 << (jogador & 31);
        if ((tocadoPor & bit) != 0) return false;
        tocadoPor |= bit;
        return true;
    }

    public void Agendar(int jogador, int tempo, int dano, DamageClass classe, int poeira, bool clone, bool explode = false)
    {
        if (fila.Count < 6)
            fila.Add(new Agendado { Jogador = jogador, Tempo = tempo, Dano = dano, Classe = classe, Poeira = poeira, Clone = clone, Explode = explode });
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (Marcado > 0) modifiers.FinalDamage *= 1.15f;
        if (Perfurado > 0) modifiers.Defense.Flat -= 6 * Perfurado;
    }

    public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (MarcaChicote > 0 && projectile.minion) modifiers.FlatBonusDamage += 4;
    }

    public override bool PreAI(NPC npc)
    {
        if (Parado > 0)
        {
            Parado--;
            npc.velocity *= npc.boss ? 0.6f : 0f;
            if (!npc.boss) return false;
        }
        return true;
    }

    public override void PostAI(NPC npc)
    {
        if (Marcado > 0)
        {
            Marcado--;
            if (Main.rand.NextBool(10)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GoldFlame, 0, -1f).noGravity = true;
        }
        if (MarcaChicote > 0) MarcaChicote--;
        if (Sangria > 0)
        {
            if (--Sangria == 0) SangriaDps = 0;
            if (Main.rand.NextBool(5)) Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Blood, 0f, 1.5f, 0, default, 1.1f);
        }
        if (HexT > 0)
        {
            if (--HexT == 0) Hex = 0;
            // runas da maldição girando em volta, uma por marca
            if (Hex > 0 && !Main.dedServ && Main.GameUpdateCount % 5 == 0)
                for (int i = 0; i < Hex; i++)
                {
                    float a = Main.GameUpdateCount * 0.06f + i * MathHelper.TwoPi / Hex;
                    Vector2 q = npc.Center + new Vector2(MathF.Cos(a) * (npc.width * 0.6f + 14f), MathF.Sin(a) * 10f - npc.height * 0.5f - 8f);
                    Vfx.Soltar(Vfx.PEstrela, q, Vector2.Zero, new Color(170, 60, 200), 9f, 6);
                }
        }
        if (PerfuradoT > 0 && --PerfuradoT == 0) Perfurado = 0;
        if (FacasT > 0 && --FacasT == 0) Facas = 0;
        if (EstalosT > 0 && --EstalosT == 0) Estalos = 0;
        for (int i = fila.Count - 1; i >= 0; i--)
        {
            Agendado a = fila[i];
            a.Tempo--;
            if (a.Tempo > 0) { fila[i] = a; continue; }
            fila.RemoveAt(i);
            Player p = Main.player[a.Jogador];
            if (a.Jogador != Main.myPlayer || !npc.active) continue;
            if (a.Explode)
                Motor.Area(p, npc.Center, 64f, a.Dano, a.Classe, a.Poeira);
            else
                Motor.Golpe(p, npc, a.Dano, a.Classe);
            for (int k = 0; k < 10; k++)
                Dust.NewDustPerfect(npc.Center, a.Poeira, Main.rand.NextVector2Circular(3, 3), 80, default, a.Clone ? 1.4f : 1f).noGravity = true;
        }
    }
}

// Gatilhos de poção e de coleta.
public class GeradosItemGlobal : GlobalItem
{
    public override void OnConsumeItem(Item item, Player player)
    {
        if (item.buffType > 0 || item.healLife > 0 || item.healMana > 0)
            player.GetModPlayer<GeradosPlayer>().BebeuPocao();
    }

    public override bool OnPickup(WorldItem item, Player player)
    {
        player.GetModPlayer<GeradosPlayer>().Coletou();
        return true;
    }
}
