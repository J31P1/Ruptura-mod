using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaSerpenteDeVidro;

namespace Ruptura.Content.NPCs.Chefes.SerpenteDeVidro;

// A Serpente de Vidro (chefe 24): no Consagrado subterrâneo, depois da Plantera. Um verme de cristal com trinta gomos que
// nada pelo ar. O golpe dela é a refração: ela para, acende prismas em volta do jogador e dispara um feixe em cada um; o
// prisma devolve o feixe na direção em que está virado. Bater num prisma gira o prisma: se o feixe refratado passar pela
// cabeça da serpente, ela leva o próprio laser, perde um pedaço da vida e fica atordoada.
// Fase 1: investidas e paredes de cacos. Fase 2: ela se enrola em volta do jogador. Fase 3: Lente: ela se enrola num anel
// em cima do jogador e concentra a luz num ponto que segue o jogador devagar; onde o ponto para, esquenta e queima.
// Entre os golpes ela caça como o Destruidor, só que mais brava: manobra à vontade dentro da rocha, pesa e cai em arco no ar
// aberto, volta por baixo e atravessa o jogador, e os gomos soltam dardos de cristal mirados enquanto ela passa. Na refração
// ela não fica mais parada num lugar só: troca de ponto a cada rajada, e o ponto seguinte aparece marcado antes.
[AutoloadBossHead]
public class SerpenteDeVidro : ChefeV4
{
    public const int Nadar = 0, Investida = 1, Cacos = 2, Refracao = 3, Enrolar = 4, ArcoIris = 5, Atordoada = 6;
    public const float Esc = Porte.Serpente;
    public const int Gomos = 30;
    public const float Passo = 42f * Esc;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaSerpenteDeVidro.Colunas;
    protected override bool GuardaFase => false;
    protected override int TotalFases => 3;
    protected override float[] Limiares => new[] { 0.66f, 0.33f };
    protected override Anim AnimTransicao(int deFase) => FolhaSerpenteDeVidro.Laser;
    protected override Anim AnimMorte => FolhaSerpenteDeVidro.Laser;
    protected override int DuracaoTransicao => 54;
    protected override int DuracaoMorte => 120;
    protected override int VidaBase => 96000;
    protected override int DanoBase => 110;
    protected override int DefesaBase => 36;
    protected override string NomeTrilha => "chefe24_serpente";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/SerpenteDeVidro/SerpenteDeVidro_Fundo";
    public override Color CorTema => new(170, 240, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraCeleste>();
    protected override int PoeiraTema => DustID.PinkCrystalShard;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override Color CorDesenho(Color luz) => NPC.GetAlpha(Color.Lerp(luz, Color.White, 0.6f));

    static readonly int Caco = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    int decimoVisto = -1;
    Vector2 Centro => new(NPC.localAI[0], NPC.localAI[1]);

    // Lente: o ponto de luz concentrada e o quanto ele já esquentou parado
    Vector2 foco;
    float focoCalor;
    const float RaioLente = 230f, CalorFoco = 26f;
    const int IniFoco = 50, FimFoco = 290;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = (int)(40 * Esc);
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.value = Item.buyPrice(gold: 28);
        NPC.behindTiles = true;
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? CabecaF1 : Fase == 2 ? CabecaF2 : CabecaF3;
        return (int)Estado switch
        {
            Refracao or ArcoIris => (FolhaSerpenteDeVidro.Laser, 5, true),
            Atordoada => (idle, 14, true),
            _ => (idle, 5, true),
        };
    }

    // ---- nado de verme: vira aos poucos na direção do alvo
    void Nado(Vector2 para, float vel, float curva)
    {
        float atual = NPC.velocity.LengthSquared() < 0.01f ? -MathHelper.PiOver2 : NPC.velocity.ToRotation();
        float quer = (para - NPC.Center).ToRotation();
        float novo = atual + MathHelper.Clamp(MathHelper.WrapAngle(quer - atual), -curva, curva);
        float v = MathHelper.Lerp(NPC.velocity.Length(), vel, 0.08f);
        NPC.velocity = novo.ToRotationVector2() * Math.Max(2f, v);
    }

    // ---- nado de Destruidor: dentro da rocha (ou da água) ela manobra à vontade; no ar aberto pesa, cai em arco e volta por
    // baixo. Mais agressiva que o original: no ar ainda manobra um pouco e, se cai muito abaixo do jogador ou se afasta demais
    // sem achar rocha, ganha fôlego para subir atrás dele.
    int folego;
    bool NaRocha()
    {
        int cx = (int)(NPC.Center.X / 16f), cy = (int)(NPC.Center.Y / 16f);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                int x = cx + dx, y = cy + dy;
                if (!WorldGen.InWorld(x, y, 5)) return true;
                Tile t = Main.tile[x, y];
                if (t.LiquidAmount > 64 || (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])) return true;
            }
        return false;
    }

    void NadoVerme(Vector2 para, float velMax, float acel)
    {
        Vector2 d = para - NPC.Center;
        float dist = d.Length();
        bool rocha = NaRocha();
        if (!rocha && folego <= 0 && (dist > 1400f || (d.Y < -520f && NPC.velocity.Y > 0f))) folego = 80;
        if (rocha || folego > 0)
        {
            if (folego > 0) folego--;
            Vector2 quer = d / Math.Max(1f, dist) * velMax;
            Vector2 dif = quer - NPC.velocity;
            float a = acel * (Vector2.Dot(NPC.velocity, d) < 0f ? 1.5f : 1f);      // de costas para o alvo, vira mais depressa
            NPC.velocity += dif.SafeNormalize(Vector2.Zero) * Math.Min(a, dif.Length());
        }
        else
        {
            NPC.velocity.Y = Math.Min(NPC.velocity.Y + 0.16f, velMax * 1.1f);
            NPC.velocity.X = MathHelper.Clamp(NPC.velocity.X + Math.Sign(d.X) * acel * 0.35f, -velMax, velMax);
        }
        if (NPC.velocity.LengthSquared() < 9f) NPC.velocity = NPC.velocity.SafeNormalize(-Vector2.UnitY) * 3f;
    }

    // como os lasers do Destruidor: alguns gomos perto do jogador soltam dardos de cristal mirados nele
    void DardosDosGomos(Player alvo, int quantos)
    {
        if (!Servidor) return;
        var perto = new List<int>();
        foreach (int i in ListaDeGomos())
        {
            float dg = Main.npc[i].Distance(alvo.Center);
            if (dg > 220f && dg < 1000f) perto.Add(i);
        }
        for (int k = 0; k < quantos && perto.Count > 0; k++)
        {
            int j = Main.rand.Next(perto.Count);
            NPC g = Main.npc[perto[j]];
            perto.RemoveAt(j);
            Vector2 mira = (alvo.Center + alvo.velocity * 12f - g.Center).SafeNormalize(Vector2.UnitY);
            Atirar(g.Center, mira * 9.5f * R, 28, (int)g.ai[1] % 2 == 0 ? 277 : 284, Caco, 1.2f);
        }
    }

    // ---- refração em movimento: um ponto de parada por rajada, em volta do centro, a um terço de volta do anterior
    int CicloRefracao => Fase == 1 ? 104 : 96;
    Vector2 PontoRefracao(int k)
    {
        float sinal = ((int)NPC.localAI[0] & 1) == 0 ? 1f : -1f;
        return Centro + (-MathHelper.PiOver2 + sinal * k * MathHelper.TwoPi / 3f).ToRotationVector2() * 640f;
    }
    // onde a cabeça vai estar quando os prismas refratarem: é para lá que o jogador vira os prismas
    public Vector2 PontoDeMira => Estado == Refracao && Timer >= 1 ? PontoRefracao(Math.Max(0, ((int)Timer - 20) / CicloRefracao)) : NPC.Center;

    // gomos vivos, da cabeça para a cauda
    List<int> ListaDeGomos()
    {
        var r = new List<int>();
        int tipo = ModContent.NPCType<GomoDeVidro>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI) r.Add(i);
        }
        r.Sort((a, b) => Main.npc[a].ai[1].CompareTo(Main.npc[b].ai[1]));
        return r;
    }

    void ChamarCorpo()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<GomoDeVidro>();
        int anterior = NPC.whoAmI;
        for (int g = 1; g <= Gomos + 1; g++)
        {
            int id = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y + g * 8, tipo, 0, NPC.whoAmI, g, anterior);
            if (id < 0 || id >= Main.maxNPCs) break;
            Main.npc[id].realLife = NPC.whoAmI;
            anterior = id;
        }
    }

    void ChamarPrismas(Vector2 centro)
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<PrismaDeVidro>();
        LimparTipo(tipo);
        int n = Fase == 3 ? 4 : 3;
        float giro = Main.rand.NextFloat(MathHelper.TwoPi);
        for (int i = 0; i < n; i++)
        {
            Vector2 p = centro + (giro + MathHelper.TwoPi * i / n).ToRotationVector2() * 440f;
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, 0, NPC.whoAmI, i, Main.rand.Next(8));
        }
    }

    // chamado pelo prisma quando o feixe refratado acerta a cabeça
    public void Refletida()
    {
        if (Estado == Morrendo || Estado == Transicao || Estado == Atordoada) return;
        int dano = (int)(NPC.lifeMax * 0.035f);
        NPC.life = Math.Max(1, NPC.life - dano);
        if (!Main.dedServ) CombatText.NewText(NPC.getRect(), new Color(255, 240, 150), dano, true);
        Tocar("dano", 1.4f, -0.2f);
        Tremor(16f);
        Mudar(Atordoada);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Estado == Atordoada) modifiers.FinalDamage *= 1.6f;
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(12f);
        if (nova == 3) NPC.defense = DefesaBase - 8;
        for (int k = 0; k < 3; k++) Chamar(ModContent.NPCType<CacoVivo>(), 6, Main.rand.NextFloat(MathHelper.TwoPi));
    }

    protected override void AoTransicionar(int t)
    {
        Nado(Alvo.Center + new Vector2(0f, -500f), 10f, 0.04f);
        NPC.rotation = NPC.velocity.ToRotation();
        if (t == 1) { Tocar("golpe3", 1.2f, 0.2f); LimparTipo(ModContent.NPCType<PrismaDeVidro>()); }
        if (t == DuracaoTransicao / 2)
            foreach (int i in ListaDeGomos())
                if ((int)Main.npc[i].ai[1] % 3 == 0)
                    Anel(Main.npc[i].Center, 4, 6f, 30, 320 + i % 8, Caco, Main.npc[i].rotation, 1.3f);
    }

    protected override void AoMorrerAnim(int t)
    {
        NPC.rotation = NPC.velocity.ToRotation();
        if (t == 1) LimparTipo(ModContent.NPCType<PrismaDeVidro>(), ModContent.NPCType<CacoVivo>());
        // os gomos estilhaçam da cauda para a cabeça
        if (t % 3 == 0 && Servidor)
        {
            var g = ListaDeGomos();
            if (g.Count > 0)
            {
                NPC ultimo = Main.npc[g[g.Count - 1]];
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item27, ultimo.Center);
                    for (int i = 0; i < 16; i++)
                        Dust.NewDustDirect(ultimo.position, ultimo.width, ultimo.height, i % 2 == 0 ? DustID.PinkCrystalShard : DustID.BlueCrystalShard, 0f, 0f, 0, default, 1.6f).velocity *= 2.5f;
                }
                ultimo.active = false;
            }
        }
        if (t == DuracaoMorte - 6) { Tremor(18f); Anel(NPC.Center, 24, 10f, 0, 320, Caco, 0f, 1.5f); }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        if (Aux == 0 && Servidor)
        {
            Aux = 1;
            NPC.velocity = new Vector2(0f, -8f);
            ChamarCorpo();
            NPC.netUpdate = true;
        }
        Lighting.AddLight(NPC.Center, 0.7f, 0.9f, 1f);
        float vel = (Fase == 1 ? 17f : Fase == 2 ? 19.5f : 22f) * R;
        // como as sondas do Destruidor: a cada décimo de vida perdido, cacos vivos se soltam do corpo
        int decimo = (int)(NPC.life * 10L / Math.Max(1, NPC.lifeMax));
        if (decimoVisto < 0) decimoVisto = decimo;
        if (decimo < decimoVisto)
        {
            decimoVisto = decimo;
            if (Servidor && Estado != Atordoada)
                for (int k = 0; k < Fase; k++) Chamar(ModContent.NPCType<CacoVivo>(), 6, Main.rand.NextFloat(MathHelper.TwoPi));
        }

        switch ((int)Estado)
        {
            case Nadar:
            {
                // caça de Destruidor: atravessa o jogador, faz a volta larga e vem de novo, com os gomos atirando
                float acel = Fase == 1 ? 0.7f : Fase == 2 ? 0.9f : 1.15f;
                // perto demais ela passa direto em vez de dar voltas apertadas em cima do jogador
                if (NPC.Distance(alvo.Center) < 260f) acel *= 0.25f;
                NadoVerme(alvo.Center + alvo.velocity * 16f, vel, acel * R);
                int cadencia = Fase == 1 ? 44 : Fase == 2 ? 34 : 26;
                if (t > 20 && t % cadencia == 0) DardosDosGomos(alvo, Fase >= 2 ? 2 : 1);
                int espera = Fase == 1 ? 95 : Fase == 2 ? 78 : 62;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    Mudar(Fase switch
                    {
                        1 => Sortear(Investida, Cacos, Refracao),
                        2 => Sortear(Investida, Enrolar, Refracao, Cacos),
                        _ => Sortear(ArcoIris, Refracao, Enrolar, Investida, Cacos),
                    });
                }
                break;
            }
            case Investida:
            {
                // mira, avisa a linha e atravessa a arena soltando cacos para os lados
                if (t < 24)
                {
                    Nado(alvo.Center, 6f, 0.12f);
                    if (t == 8)
                    {
                        Aviso(NPC.Center, 1700f, (alvo.Center - NPC.Center).ToRotation(), 2);
                        Tocar("golpe1", 1f, 0.1f);
                    }
                }
                else if (t == 24)
                {
                    NPC.velocity = (alvo.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 31f * R;
                    NPC.netUpdate = true;
                }
                else if (t < 58)
                {
                    if (t % 5 == 0)
                    {
                        Vector2 lado = NPC.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                        Atirar(NPC.Center, lado * 6f, 30, 320 + t % 8, Caco, 1.3f);
                        Atirar(NPC.Center, -lado * 6f, 30, 320 + (t + 3) % 8, Caco, 1.3f);
                    }
                }
                else
                {
                    NPC.localAI[2]++;
                    if (NPC.localAI[2] <= Fase && Servidor) Mudar(Investida, 4);
                    else Mudar(Nadar);
                }
                break;
            }
            case Cacos:
            {
                // um gomo em cada três dispara dardos de cristal para os dois lados: paredes que atravessam a arena
                // passadas largas por cima do jogador, de um lado para o outro, em vez de pairar no mesmo lugar
                Nado(alvo.Center + new Vector2((t / 46 % 2 == 0 ? 1f : -1f) * 640f, -250f), vel * 0.9f, 0.05f);
                if (t == 20 || t == 52 || t == 84 || (Fase == 3 && t == 116))
                {
                    Tocar("golpe2", 0.9f, t / 300f);
                    int onda = t / 32;
                    foreach (int i in ListaDeGomos())
                    {
                        NPC g = Main.npc[i];
                        if (((int)g.ai[1] + onda) % 3 != 0) continue;
                        Vector2 lado = g.rotation.ToRotationVector2().RotatedBy(MathHelper.PiOver2);
                        int spr = (int)g.ai[1] % 2 == 0 ? 277 : 284;
                        Atirar(g.Center, lado * 7f * R, 30, spr, Caco, 1.4f);
                        Atirar(g.Center, -lado * 7f * R, 30, spr + 1, Caco, 1.4f);
                    }
                }
                if (t > (Fase == 3 ? 140 : 108)) Mudar(Nadar);
                break;
            }
            case Refracao:
            {
                // acende os prismas em volta do jogador e dispara um feixe em cada um; cada prisma devolve o feixe para onde aponta.
                // A cada rajada ela vai para um ponto diferente em volta da arena: o ponto aparece marcado desde o começo do
                // percurso, para dar tempo de virar os prismas para lá.
                if (t == 1)
                {
                    NPC.localAI[0] = alvo.Center.X;
                    NPC.localAI[1] = alvo.Center.Y;
                    ChamarPrismas(alvo.Center);
                    Tocar("golpe3", 1f, 0.3f);
                    NPC.netUpdate = true;
                }
                int rajadas = Fase == 1 ? 2 : 3;
                int ciclo = CicloRefracao;
                int k = Math.Max(0, (t - 20) / ciclo), tc = t < 20 ? -1 : (t - 20) % ciclo;
                if (k >= rajadas)
                {
                    LimparTipo(ModContent.NPCType<PrismaDeVidro>());
                    Mudar(Nadar);
                    break;
                }
                Vector2 ponto = PontoRefracao(k);
                if (tc < 50 && NPC.Distance(ponto) > 130f) Nado(ponto, 28f * R, 0.15f);
                else NPC.velocity *= 0.84f;
                // a marca do ponto de parada: um alvo de luz que fecha até a hora do feixe
                if (!Main.dedServ && tc < 84 && t % 6 == 0)
                {
                    Vfx.Soltar(Vfx.PAnelFino, ponto, Vector2.Zero, new Color(255, 240, 150), 150f, 12, -8f);
                    Vfx.Soltar(Vfx.PGlow, ponto, Vector2.Zero, new Color(170, 240, 255) * 0.5f, 90f, 8);
                }
                if (tc == 50)
                {
                    Tocar("golpe1", 1.1f, 0.4f);
                    int tipo = ModContent.NPCType<PrismaDeVidro>();
                    for (int i = 0; i < Main.maxNPCs; i++)
                    {
                        NPC p = Main.npc[i];
                        if (!p.active || p.type != tipo || (int)p.ai[0] != NPC.whoAmI) continue;
                        Vector2 d = p.Center - Focinho;
                        Laser(Focinho, d.ToRotation(), 0f, 30, 0, 26, -1, d.Length(), 38);
                        p.ai[3] = 34;   // o prisma refrata quando a contagem zerar
                        p.netUpdate = true;
                    }
                }
                // enquanto vai de um ponto ao outro, os gomos atiram como na caça
                if (tc >= 0 && tc < 40 && tc % 20 == 10) DardosDosGomos(alvo, 1);
                break;
            }
            case Enrolar:
            {
                // dá voltas em volta do jogador, fechando um anel de vidro, e os gomos atiram para dentro em ondas
                if (t == 1)
                {
                    NPC.localAI[0] = alvo.Center.X;
                    NPC.localAI[1] = alvo.Center.Y;
                    Tocar("golpe2", 1f, -0.3f);
                    NPC.netUpdate = true;
                }
                float ang = (NPC.Center - Centro).ToRotation() + 0.4f;
                Nado(Centro + ang.ToRotationVector2() * 640f, 23f * R, 0.1f);
                if (t >= 70 && t < 230 && t % 26 == 0)
                {
                    int onda = t / 26;
                    Tocar("golpe1", 0.7f, 0.5f);
                    foreach (int i in ListaDeGomos())
                    {
                        NPC g = Main.npc[i];
                        if (((int)g.ai[1] + onda) % 4 != 0) continue;
                        Atirar(g.Center, (Centro - g.Center).SafeNormalize(Vector2.UnitY) * 5.5f * R, 30, 320 + i % 8, Caco, 1.3f);
                    }
                }
                if (t > 250) Mudar(Nadar);
                break;
            }
            case ArcoIris:
            {
                // Lente: ela se enrola num anel bem acima do jogador e o anel vira uma lente. A luz se junta num ponto que
                // desce e segue o jogador mais devagar do que ele corre; onde o ponto para (porque o jogador parou ou foi
                // alcançado), ele esquenta e queima: estoura e o chão embaixo pega fogo. Encostar no ponto também queima.
                if (t == 1)
                {
                    NPC.localAI[0] = alvo.Center.X;
                    NPC.localAI[1] = alvo.Center.Y - 430f;
                    Tocar("golpe3", 1.2f, 0f);
                    NPC.netUpdate = true;
                }
                Vector2 c = Centro;
                c += (alvo.Center + new Vector2(0f, -430f) - c) * 0.02f;
                NPC.localAI[0] = c.X;
                NPC.localAI[1] = c.Y;
                float ang = (NPC.Center - c).ToRotation() + 0.35f;
                Nado(c + ang.ToRotationVector2() * RaioLente, 20f * R, 0.2f);
                if (t == IniFoco) { foco = c + new Vector2(0f, 60f); focoCalor = 0f; Tocar("golpe4", 0.9f, 0.4f); }
                if (t >= IniFoco && t < FimFoco)
                {
                    float velFoco = 5.2f * R;
                    Vector2 d = alvo.Center - foco;
                    Vector2 passo = d.Length() > velFoco ? d.SafeNormalize(Vector2.Zero) * velFoco : d;
                    foco += passo;
                    focoCalor = passo.Length() < 1.6f ? focoCalor + 1f : Math.Max(0f, focoCalor - 0.5f);
                    if (focoCalor >= CalorFoco)
                    {
                        focoCalor = 0f;
                        Explosao(foco, 80f, 40);
                        Coluna(foco.X, foco.Y, 170f, 10, 0, 34);
                        Tremor(5f);
                        Tocar("golpe1", 1f, -0.3f);
                        if (!Main.dedServ) Vfx.Estouro(foco, Color.White, 120f, 14);
                    }
                    if (!Main.dedServ)
                    {
                        Player lp = Main.LocalPlayer;
                        if (lp.active && !lp.dead && Vector2.Distance(lp.Center, foco) < 40f) lp.AddBuff(BuffID.OnFire3, 40);
                        if (t % 3 == 0) Vfx.Soltar(Vfx.PFaisca, foco, Main.rand.NextVector2Circular(2f, 2f), Color.Lerp(Color.White, new Color(255, 160, 60), focoCalor / CalorFoco), 12f, 16);
                    }
                    if (t % 40 == 20) Debuff(ModContent.BuffType<Refratado>(), 240, 520f);
                    if (t % 50 == 0) DardosDosGomos(alvo, 1);
                }
                if (t > FimFoco + 10) Mudar(Nadar);
                break;
            }
            case Atordoada:
            {
                // levou o próprio laser: fica à deriva e leva mais dano
                NPC.velocity *= 0.94f;
                if (t == 1) LimparTipo(ModContent.NPCType<PrismaDeVidro>());
                if (!Main.dedServ && t % 4 == 0)
                    Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.RainbowMk2, 0f, -2f, 0, Main.DiscoColor, 1.5f).noGravity = true;
                if (t > 150) Mudar(Nadar);
                break;
            }
        }
        if (NPC.velocity.LengthSquared() > 0.3f) NPC.rotation = NPC.velocity.ToRotation();
    }

    // a ponta do focinho, medida na folha: os lasers e os cacos cuspidos saem da boca, não do meio da cabeça
    Vector2 Focinho => NPC.Center + NPC.rotation.ToRotationVector2() * (24f * Esc);
    public override Vector2 OrigemDoLaser => Focinho;
    protected override Vector2[] PontosDeAtaque => new[] { Focinho };

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D tex = TextureAssets.Npc[Type].Value;
        SpriteEffects fx = Math.Cos(NPC.rotation) < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        // na folha, os quadros da fase 1 e do laser olham para a esquerda e os das fases 2 e 3 para a direita
        int quadro = NPC.frame.Y / A * FolhaSerpenteDeVidro.Colunas + NPC.frame.X / L;
        if (quadro < CabecaF2.Ini || quadro >= FolhaSerpenteDeVidro.Laser.Ini) fx |= SpriteEffects.FlipHorizontally;
        spriteBatch.Draw(tex, NPC.Center - screenPos, NPC.frame, CorDesenho(drawColor), NPC.rotation, new Vector2(L / 2f, A / 2f), Esc, fx, 0f);
        DesenharLente();
        return false;
    }

    // Lente: raios saem da borda do anel e se juntam no ponto; o ponto brilha mais e fica laranja conforme esquenta
    void DesenharLente()
    {
        int t = (int)Timer;
        if (Estado != ArcoIris || t < IniFoco || t >= FimFoco) return;
        float k = Math.Min(1f, (t - IniFoco) / 20f) * MathHelper.Clamp((FimFoco - t) / 12f, 0f, 1f);
        float q = focoCalor / CalorFoco;
        Vfx.Glow(Centro, CorTema, RaioLente * 1.1f, 0.12f * k);
        Vfx.Anel(Centro, CorTema, RaioLente, 0.35f * k);
        for (int i = 0; i < 8; i++)
        {
            Vector2 borda = Centro + (MathHelper.TwoPi * i / 8f + t * 0.01f).ToRotationVector2() * RaioLente;
            Color cor = Main.hslToRgb((i / 8f + t * 0.004f) % 1f, 0.8f, 0.75f);
            ArteChefe.Linha(borda, foco, cor * (0.22f * k), 2f);
        }
        Color quente = Color.Lerp(Color.White, new Color(255, 150, 50), q);
        Vfx.Glow(foco, quente, 34f + 30f * q, (0.6f + 0.5f * q) * k);
        Vfx.Anel(foco, quente, 46f - 26f * q, 0.7f * k);
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaSerpente>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Serpente(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(SerpenteDeVidro));
}

// Gomo do corpo (e a cauda, que é o último). Segue o gomo da frente e divide a vida com a cabeça.
// ai[0] = cabeça, ai[1] = posição no corpo (1 em diante), ai[2] = gomo da frente.
public class GomoDeVidro : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    const string Pasta = "Ruptura/Content/NPCs/Chefes/SerpenteDeVidro/";
    bool Cauda => (int)NPC.ai[1] > SerpenteDeVidro.Gomos;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = (int)(34 * SerpenteDeVidro.Esc);
        NPC.lifeMax = 96000;
        NPC.damage = 95;
        NPC.defense = 44;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit5;
        NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
        NPC.behindTiles = true;
        NPC.lavaImmune = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.damage = (int)(95 * Escala.Dano);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        int cab = (int)NPC.ai[0];
        return !(cab >= 0 && cab < Main.maxNPCs && ChefeBase.EmCena(Main.npc[cab]));
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // armas que atravessam acertam vários gomos de uma vez: cada gomo passa só parte do dano
        int c = (int)NPC.ai[0];
        bool tonta = c >= 0 && c < Main.maxNPCs && Main.npc[c].active && (int)Main.npc[c].ai[0] == SerpenteDeVidro.Atordoada;
        modifiers.FinalDamage *= tonta ? 1.1f : 0.65f;
    }

    public override void AI()
    {
        int c = (int)NPC.ai[0], f = (int)NPC.ai[2];
        if (c < 0 || c >= Main.maxNPCs || f < 0 || f >= Main.maxNPCs) { NPC.active = false; return; }
        NPC cab = Main.npc[c], frente = Main.npc[f];
        if (!cab.active || cab.type != ModContent.NPCType<SerpenteDeVidro>() || !frente.active) { NPC.active = false; return; }
        NPC.realLife = c;
        NPC.lifeMax = cab.lifeMax;
        NPC.life = cab.life;
        NPC.defense = cab.defense + 8;
        NPC.dontTakeDamage = cab.dontTakeDamage;
        Vector2 d = frente.Center - NPC.Center;
        float l = d.Length();
        if (l > 0.01f)
        {
            NPC.rotation = d.ToRotation();
            NPC.Center = frente.Center - d / l * SerpenteDeVidro.Passo;
        }
        NPC.velocity = Vector2.Zero;
        if ((int)NPC.ai[1] % 4 == 0) Lighting.AddLight(NPC.Center, 0.5f, 0.6f, 0.75f);
    }

    public override bool CheckActive() => false;

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 3; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.PinkCrystalShard, hit.HitDirection * 2f, -1f).noGravity = true;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Color cor = NPC.GetAlpha(Color.Lerp(drawColor, Color.White, 0.6f));
        bool esq = Math.Cos(NPC.rotation) < 0;
        if (Cauda)
        {
            // a ponta da cauda está desenhada para cima e para a direita; aqui ela aponta para trás
            Texture2D tc = ModContent.Request<Texture2D>(Pasta + "SerpenteDeVidroCauda", AssetRequestMode.ImmediateLoad).Value;
            spriteBatch.Draw(tc, NPC.Center - screenPos, null, cor, NPC.rotation + MathHelper.Pi + MathHelper.PiOver4, tc.Size() / 2f, SerpenteDeVidro.Esc, SpriteEffects.None, 0f);
            return false;
        }
        Texture2D t = ModContent.Request<Texture2D>(Pasta + "SerpenteDeVidroCorpo", AssetRequestMode.ImmediateLoad).Value;
        Rectangle q = new((int)NPC.ai[1] % 16 * 64, 0, 64, 64);
        spriteBatch.Draw(t, NPC.Center - screenPos, q, cor, NPC.rotation, new Vector2(32f, 32f), SerpenteDeVidro.Esc,
            esq ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
        return false;
    }
}

// Prisma de vidro: devolve o feixe da serpente na direção em que está virado (e na oposta). Cada golpe gira o prisma um passo.
// ai[0] = serpente, ai[1] = vaga, ai[2] = direção (0 a 7, passos de 22,5 graus), ai[3] = contagem até refratar.
public class PrismaDeVidro : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    float Angulo => (int)NPC.ai[2] % 8 * MathHelper.Pi / 8f;

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = 70;
        NPC.lifeMax = 9999;
        NPC.damage = 0;
        NPC.defense = 0;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.Item27;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
        NPC.chaseable = false;
        NPC.lavaImmune = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) => NPC.lifeMax = 9999;

    bool Pegar(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<SerpenteDeVidro>();
    }

    // o feixe (reta que passa pelo prisma no ângulo dele) passa pela cabeça da serpente?
    bool Mirando(NPC cab) => Mirando(cab.Center) || (cab.ModNPC is SerpenteDeVidro s && Mirando(s.PontoDeMira));

    bool Mirando(Vector2 ponto)
    {
        Vector2 d = ponto - NPC.Center;
        Vector2 dir = Angulo.ToRotationVector2();
        float fora = Math.Abs(d.X * dir.Y - d.Y * dir.X);
        return fora < 80f && d.Length() < 1700f;
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        modifiers.SetMaxDamage(1);
        modifiers.HideCombatText();
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (NPC.localAI[0] > 0) return;
        NPC.localAI[0] = 9;
        NPC.ai[2] = ((int)NPC.ai[2] + 1) % 8;
        NPC.netUpdate = true;
        if (Main.dedServ) return;
        for (int i = 0; i < 5; i++)
            Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.RainbowMk2, 0f, 0f, 0, Main.DiscoColor, 1.2f).noGravity = true;
    }

    public override bool CheckDead()
    {
        NPC.life = NPC.lifeMax;
        return false;
    }

    public override void AI()
    {
        if (!Pegar(out NPC cab)) { NPC.active = false; return; }
        NPC.velocity = Vector2.Zero;
        NPC.life = NPC.lifeMax;
        NPC.localAI[1]++;
        if (NPC.localAI[0] > 0) NPC.localAI[0]--;
        Lighting.AddLight(NPC.Center, 0.8f, 0.8f, 0.9f);
        if (NPC.ai[3] > 0)
        {
            NPC.ai[3]--;
            if (NPC.ai[3] == 0 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int fase = Math.Max(1, (int)cab.ai[3]);
                int cor = 1 + (int)NPC.ai[1] % 7;
                int feixes = fase == 3 ? 4 : 2;
                for (int i = 0; i < feixes; i++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, new Vector2(0f, 12f), ModContent.ProjectileType<ProjLaser>(),
                        Escala.Proj(40), 0f, Main.myPlayer, 1700f, Angulo + MathHelper.TwoPi * i / feixes, AjudaV3.Pacote(cor, -1, 30));
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item67, NPC.Center);
                for (int p = 0; p < Main.maxPlayers; p++)
                    if (Main.player[p].active && !Main.player[p].dead && Main.player[p].Distance(NPC.Center) < 150f)
                        Main.player[p].AddBuff(ModContent.BuffType<Refratado>(), 240);
                if (Mirando(cab) && cab.ModNPC is SerpenteDeVidro s)
                {
                    s.Refletida();
                    NPC.active = false;
                }
            }
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        bool mira = Pegar(out NPC cab) && Mirando(cab);
        Color linha = mira ? new Color(120, 255, 140) : AjudaV3.Cor(1 + (int)NPC.ai[1] % 7);
        Vector2 dir = Angulo.ToRotationVector2();
        // a linha mostra para onde o feixe vai sair; verde quando está apontada para a cabeça da serpente
        float comp = mira ? 1700f : 260f;
        float forca = NPC.ai[3] > 0 ? 0.9f : 0.45f;
        ArteChefe.Linha(NPC.Center - dir * comp, NPC.Center + dir * comp, linha * forca, mira ? 5f : 3f);
        float pulso = 1f + 0.1f * (float)Math.Sin(NPC.localAI[1] * 0.15f);
        UtilV2.Brilho(NPC.Center, 54f * pulso, linha * 0.6f);
        Texture2D t = ArteChefe.P(320 + (int)NPC.ai[1] % 8);
        float escala = 78f / Math.Max(1, Math.Max(t.Width, t.Height)) * pulso;
        spriteBatch.Draw(t, NPC.Center - screenPos, null, Color.White, Angulo, t.Size() / 2f, escala, SpriteEffects.None, 0f);
        return false;
    }
}

// Caco vivo: voa em zigue-zague até o jogador e estilhaça em seis cacos.
public class CacoVivo : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/SerpenteDeVidro/SerpenteDeVidroLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<SerpenteDeVidro>();
    protected override int Poeira => DustID.PinkCrystalShard;
    protected override float EscalaArte => 1.6f;

    public override void SetDefaults()
    {
        NPC.width = 40; NPC.height = 42;
        NPC.lifeMax = 1200; NPC.damage = 70; NPC.defense = 20;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.4f;
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        Vector2 d = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
        Vector2 quer = d.RotatedBy(Math.Sin(NPC.ai[2] * 0.1f + NPC.ai[1]) * 0.8f) * 8f * Escala.Ritmo;
        NPC.velocity = Vector2.Lerp(NPC.velocity, quer, 0.08f);
        NPC.spriteDirection = NPC.velocity.X > 0 ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.5f, 0.6f, 0.7f);
        if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.Distance(p.Center) < 46f || NPC.ai[2] > 480))
            NPC.StrikeInstantKill();
    }

    public override void OnKill()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        for (int i = 0; i < 6; i++)
            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (MathHelper.TwoPi * i / 6f).ToRotationVector2() * 6f, ModContent.ProjectileType<ProjChefe>(),
                Escala.Proj(26), 0f, Main.myPlayer, 320 + i, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.2f);
    }
}
