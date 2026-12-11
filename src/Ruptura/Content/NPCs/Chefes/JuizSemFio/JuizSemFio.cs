using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Classes;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.Chat;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaJuizSemFio;

namespace Ruptura.Content.NPCs.Chefes.JuizSemFio;

// O Juiz Sem Fio (chefe 27): no Tear Vazio, depois dos Fiandeiros. Ilvane o fez de porcelana para decidir quem merece
// o mundo novo, e até hoje ninguém mereceu. Ele testa o jogador classe por classe: em cada fase só uma família de armas vale
// como prova (aço, tiro, magia ou servos), e a família muda de uma fase para a outra, escolhida entre as que o jogador
// mais usou. As outras ferem bem menos. Os jurados de porcelana votam nos golpes: cada jurado vivo põe um golpe na
// roda, e sem júri o Juiz perde a compostura (sofre mais dano) até convocar outro.
[AutoloadBossHead]
public class JuizSemFio : ChefeV5
{
    const int Pairar = 0, Martelo = 1, Balanca = 2, Armas = 3, Veredito = 4, Juri = 5;
    public const int Aco = 0, Tiro = 1, Magia = 2, Servo = 3;
    public const float Esc = Porte.Juiz;

    int julgando = -1, anterior = -1, audiencia, semJuri, juriCd = 9999;
    bool teveJuri;
    readonly int[] usos = new int[4];
    Vector2 marca;

    public int Julgando => julgando;
    static readonly Color[] CoresFamilia = { new(255, 170, 80), new(120, 255, 190), new(190, 130, 255), new(140, 235, 255) };
    static readonly int[] IconeFamilia = { 128, 154, 218, 97 };

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaJuizSemFio.Colunas;
    protected override int TotalFases => 4;
    // ele voa a luta toda: a barra da toga balança e fica para trás (na morte ele cai inteiro)
    protected override int BarraSolta => Estado == Morrendo ? 0 : 90;
    protected override float[] Limiares => new[] { 0.75f, 0.5f, 0.25f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : deFase == 2 ? Trans23 : Trans34;
    protected override Anim AnimMorte => Morte;
    protected override Anim IdleDaFase(int f) => f == 1 ? F1Idle : f == 2 ? F2Idle : f == 3 ? F3Idle : F4Idle;
    Anim Golpe => Fase == 1 ? F1Martelo : Fase == 2 ? F2Balanca : Fase == 3 ? F3Armas : F4Veredito;
    protected override int VidaBase => 2400000;
    protected override int DanoBase => 165;
    protected override int DefesaBase => 70;
    protected override string NomeTrilha => "chefe27_juiz";
    protected override int MusicaReserva => MusicID.MoonLord;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/JuizSemFio/JuizSemFio_Fundo";
    public override Color CorTema => julgando >= 0 ? CoresFamilia[julgando] : new Color(230, 200, 255);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraVeu>();
    protected override int PoeiraTema => DustID.PurpleTorch;
    protected override float EscalaArte => Esc;
    protected override float EscalaTiro => 1.6f;
    protected override float NucleoContato => 0.5f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => Estado == Martelo && NPC.velocity.Y > 14f;

    Vector2 Mao => Ponto(-38f, -44f);    // o martelo
    Vector2 Pratos => Ponto(44f, -8f);   // a balança
    protected override Vector2[] PontosDeAtaque => new[] { Mao, Pratos };

    static readonly int Caco = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Ouro = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(5);
    static readonly int Roxo = ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(6);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = (int)(CaixaL1 * 0.45f * Esc);
        NPC.height = (int)(CaixaA1 * 0.78f * Esc);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
        NPC.value = Item.buyPrice(platinum: 1, gold: 50);
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer) { writer.Write((sbyte)julgando); writer.Write((sbyte)anterior); }
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) { julgando = reader.ReadSByte(); anterior = reader.ReadSByte(); }

    // ---------------------------------------------------------------- o julgamento
    public static int Familia(DamageClass c)
    {
        if (c == null) return -1;
        if (c is NecromanteDamageClass || c == DamageClass.Summon || c == DamageClass.SummonMeleeSpeed || c.CountsAsClass(DamageClass.Summon)) return Servo;
        if (c is BruxoDamageClass || c == DamageClass.Magic || c.CountsAsClass(DamageClass.Magic)) return Magia;
        if (c is LadinoDamageClass || c == DamageClass.Ranged || c == DamageClass.Throwing || c.CountsAsClass(DamageClass.Ranged) || c.CountsAsClass(DamageClass.Throwing)) return Tiro;
        if (c is PaladinoDamageClass || c == DamageClass.Melee || c == DamageClass.MeleeNoSpeed || c.CountsAsClass(DamageClass.Melee)) return Aco;
        return -1;
    }

    float ForaDaLei => Escala.Modo == 2 ? 0.15f : 0.3f;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        int f = Familia(modifiers.DamageType);
        if (f >= 0 && usos[f] < 100000) usos[f]++;
        if (teveJuri && Jurados() == 0) modifiers.FinalDamage *= 1.2f;
        if (julgando < 0 || f < 0) return;
        if (f != julgando) modifiers.FinalDamage *= ForaDaLei;
    }

    void Sentenciar()
    {
        if (!Servidor) return;
        int melhor = -1;
        for (int f = 0; f < 4; f++)
        {
            if (f == anterior) continue;
            if (melhor < 0 || usos[f] > usos[melhor]) melhor = f;
        }
        julgando = anterior = melhor;
        NPC.netUpdate = true;
        string chave = "Mods.Ruptura.Efeitos.Juiz" + (melhor == Aco ? "Aco" : melhor == Tiro ? "Tiro" : melhor == Magia ? "Magia" : "Servo");
        Color cor = CoresFamilia[melhor];
        try
        {
            if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(chave), cor);
            else Main.NewText(Language.GetTextValue(chave), cor);
        }
        catch (Exception) { }
        if (!Main.dedServ)
        {
            Vfx.Choque(NPC.Center, cor, NPC.width + 600f, 30, 2);
            Vfx.Clarao(cor, 0.2f);
        }
        Tocar("golpe3", 1.2f, -0.2f);
    }

    int Jurados()
    {
        int tipo = ModContent.NPCType<JuradoDePorcelana>(), n = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
            if (Main.npc[i].active && Main.npc[i].type == tipo && (int)Main.npc[i].ai[0] == NPC.whoAmI) n++;
        return n;
    }

    bool Jurado(int cadeira, out NPC j)
    {
        int tipo = ModContent.NPCType<JuradoDePorcelana>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI && (int)n.ai[1] == cadeira) { j = n; return true; }
        }
        j = default;
        return false;
    }

    // os jurados vivos votam no próximo golpe; o que ganhou se levanta e aponta
    int Votar()
    {
        var op = new List<int>(5);
        int[] daCadeira = { Martelo, Balanca, Armas };
        for (int c = 0; c < 3; c++)
            if (Jurado(c, out _)) op.Add(daCadeira[c]);
        if (Fase >= 4) op.Add(Veredito);
        if (Fase >= 2 && op.Count > 0 && op.Count < 3) op.Add(Martelo);
        if (op.Count == 0) op.Add(Martelo);
        int e = Sortear(op.ToArray());
        int cadeira = Array.IndexOf(daCadeira, e);
        if (cadeira >= 0 && Jurado(cadeira, out NPC j))
        {
            j.ai[3] = 50f;
            j.netUpdate = true;
        }
        return e;
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado() => (int)Estado switch
    {
        Pairar => (IdleDaFase(Fase), 6, true),
        Martelo => (Golpe, 3, true),
        _ => (Golpe, 5, true),
    };

    protected override void AoMudarFase(int nova)
    {
        Tremor(14f);
        LimparTiros();
        Sentenciar();
        juriCd = 9999;   // júri novo a cada sessão
    }

    protected override void AoTransicionar(int t)
    {
        if (t == 1) Tocar("golpe2", 1.2f, -0.4f);
        if (t == DuracaoTransicao / 2)
        {
            Tremor(10f);
            Anel(NPC.Center, 22, 7f, 40, 320, Caco, Main.rand.NextFloat(), 1.3f);
        }
        Poeira(DustID.PurpleTorch, 2, 7f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        if (t == 1) LimparTipo(ModContent.NPCType<JuradoDePorcelana>());
        Poeira(DustID.GoldFlame, 3, 8f, 1.8f);
        if (t % 16 == 0) { Tocar("dano", 0.8f, t / 120f); Tremor(4f); }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Lighting.AddLight(NPC.Center, 0.6f, 0.45f, 0.8f);
        juriCd++;
        if (Jurados() == 0) semJuri++; else { semJuri = 0; teveJuri = true; }

        // a audiência: no começo todas as provas valem; depois de uns segundos sai a primeira sentença
        if (julgando < 0)
        {
            audiencia++;
            int total = usos[0] + usos[1] + usos[2] + usos[3];
            if (audiencia > 420 || total >= 60) Sentenciar();
        }

        switch ((int)Estado)
        {
            case Pairar:
            {
                Pairando(alvo, 300f, Fase >= 3 ? 12f : 10f, 340f);
                int espera = Fase == 1 ? 54 : Fase == 2 ? 46 : Fase == 3 ? 38 : 30;
                if (Servidor && t > espera / R)
                {
                    NPC.localAI[2] = 0;
                    if (juriCd > 1200 && Jurados() < 3) Mudar(Juri);
                    else Mudar(Votar());
                }
                break;
            }
            case Juri:
            {
                // convoca os jurados que faltam: cada um ocupa a sua cadeira acima do Juiz
                NPC.velocity *= 0.9f;
                if (t == 1) Tocar("golpe1", 1.1f, 0.2f);
                if (t == 20)
                {
                    juriCd = 0;
                    for (int c = 0; c < 3; c++)
                        if (!Jurado(c, out _)) Chamar(ModContent.NPCType<JuradoDePorcelana>(), 3, c);
                    Tremor(6f);
                }
                if (t > 54) Mudar(Pairar);
                break;
            }
            case Martelo:
            {
                // ordem no tribunal: sobe, mira e desce o martelo onde o jogador está. O golpe abre uma onda e espalha cacos.
                int ciclo = 58;
                int vezes = Fase == 1 ? 3 : Fase == 2 ? 3 : 4;
                int tt = t % ciclo;
                if (tt < 26)
                {
                    Voar(alvo.Center + new Vector2(alvo.velocity.X * 14f, -430f), 28f, 0.18f);
                    Olhar(alvo.Center);
                    if (tt == 8) Aviso(NPC.Center, 900f, MathHelper.PiOver2, 5);
                    if (tt == 25) { Aux = alvo.Center.Y + 40f; NPC.netUpdate = true; }
                }
                else if (tt < 50)
                {
                    if (tt == 26) { NPC.velocity = new Vector2(0f, 30f * R); Tocar("golpe1", 1.2f, -0.2f); }
                    if (NPC.velocity.Y > 1f && (NPC.Center.Y >= Aux || tt == 49))
                    {
                        NPC.velocity = Vector2.Zero;
                        Tremor(14f);
                        Vector2 chao = new(NPC.Center.X, NPC.Center.Y + NPC.height * 0.35f);
                        Onda(chao, 11f * R, 22, 5, 50);
                        Explosao(chao, 230f, 60);
                        int n = Fase >= 3 ? 14 : 10;
                        for (int i = 0; i < n; i++)
                        {
                            float ang = -MathHelper.Pi * (i + 0.5f) / n;
                            Atirar(chao, ang.ToRotationVector2() * (9f + i % 3 * 2f), 44, 320 + i % 8, Caco | ProjChefe.Gravidade, 1.25f);
                        }
                    }
                }
                else NPC.velocity *= 0.8f;
                if (t >= ciclo * vezes - 1) Mudar(Pairar);
                break;
            }
            case Balanca:
            {
                // a balança: feixes descem primeiro de um lado, depois do outro, e por fim nos dois com o meio livre
                Pairando(alvo, 340f, 5f, 200f);
                if (t == 1) { Aux = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; Tocar("golpe2", 1.1f, 0.2f); }
                int n = Fase >= 3 ? 6 : 5;
                for (int leva = 0; leva < 3; leva++)
                {
                    if (t != 16 + leva * 58) continue;
                    float lado = leva == 0 ? Aux : -Aux;
                    Tocar("golpe2", 0.9f, leva * 0.15f);
                    for (int i = 0; i < n; i++)
                    {
                        float dx = 110f + i * 185f;
                        if (leva < 2) Laser(new Vector2(alvo.Center.X + lado * dx, alvo.Center.Y - 900f), MathHelper.PiOver2, 0f, 46, 5, 36, -1, 1800f, 52);
                        else if (i >= 1)
                        {
                            Laser(new Vector2(alvo.Center.X + dx, alvo.Center.Y - 900f), MathHelper.PiOver2, 0f, 46, 5, 36, -1, 1800f, 52);
                            Laser(new Vector2(alvo.Center.X - dx, alvo.Center.Y - 900f), MathHelper.PiOver2, 0f, 46, 5, 36, -1, 1800f, 52);
                        }
                    }
                    if (Fase >= 3 && leva < 2)
                        Laser(new Vector2(alvo.Center.X - 1000f, alvo.Center.Y - lado * 150f), 0f, 0f, 46, 6, 36, -1, 2000f, 52);
                }
                if (t % 30 == 10 && t < 170) Leque(Pratos, alvo.Center, 3, 0.5f, 8f * R, 42, 320 + t / 30 % 8, Caco, 1.2f);
                if (t > 220) Mudar(Pairar);
                break;
            }
            case Armas:
            {
                // as provas: as armas das quatro famílias, uma depois da outra
                Pairando(alvo, 280f, 6f, 260f);
                int passo = Fase >= 3 ? 26 : 34;
                int k = t / passo;
                if (t % passo == 8 && k < 4)
                {
                    int arma = (k + (int)(NPC.whoAmI + NPC.ai[3])) % 4;
                    Tocar("golpe3", 1f, arma * 0.12f);
                    Vector2 mira = alvo.Center + alvo.velocity * 10f;
                    switch (arma)
                    {
                        case Aco:
                        {
                            float ang = (mira - NPC.Center).ToRotation();
                            Corte(NPC.Center, NPC.width * 0.5f + 330f, ang, 4, 1, NPC.whoAmI, 56);
                            Leque(Mao, mira, 3, 0.5f, 14f * R, 46, 128 + k, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(4), 1.2f);
                            break;
                        }
                        case Tiro:
                            Leque(Mao, mira, Fase >= 3 ? 9 : 7, 0.7f, 13f * R, 44, 284, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Acelera | ProjChefe.Cor(7), 1.15f);
                            break;
                        case Magia:
                            for (int i = -1; i <= 1; i++)
                                Atirar(Pratos, (mira - Pratos).SafeNormalize(Vector2.UnitY).RotatedBy(i * 0.8f) * 7.5f * R, 44, 218 + (i + 1) * 2, Roxo | ProjChefe.Teleguiado, 1.35f);
                            break;
                        default:
                            Anel(NPC.Center, Fase >= 3 ? 8 : 6, 7f * R, 42, 97 + k, ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Para | ProjChefe.Cor(2), t * 0.1f, 1.25f);
                            break;
                    }
                }
                if (t > passo * 4 + 30) Mudar(Pairar);
                break;
            }
            case Veredito:
            {
                // o veredito: o martelo de ouro cai três vezes onde o réu está. Quem é pego sai sentenciado.
                NPC.velocity *= 0.9f;
                Olhar(alvo.Center);
                int ciclo = 50;
                int vezes = 4;
                int tt = t % ciclo, k = t / ciclo;
                if (k < vezes)
                {
                    if (tt == 4)
                    {
                        marca = alvo.Center + alvo.velocity * 16f;
                        Aviso(marca + new Vector2(0f, -700f), 1100f, MathHelper.PiOver2, 5);
                        Aviso(marca + new Vector2(-260f, 0f), 520f, 0f, 5);
                        Tocar("golpe1", 0.9f, 0.3f);
                    }
                    if (tt == 38 && marca != Vector2.Zero)
                    {
                        Tremor(16f);
                        Explosao(marca, 270f, 72);
                        Onda(marca, 12f * R, 20, 5, 50);
                        Anel(marca, 14, 8.5f * R, 44, 320 + k, Ouro, k * 0.4f, 1.3f);
                        for (int i = 0; i < Main.maxPlayers; i++)
                        {
                            Player p = Main.player[i];
                            if (p.active && !p.dead && p.Distance(marca) < 300f) p.AddBuff(ModContent.BuffType<Sentenciado>(), 600);
                        }
                    }
                }
                if (t == ciclo * vezes + 10)
                {
                    // culpado: o anel final, com duas brechas
                    Tocar("golpe3", 1.3f, -0.5f);
                    Tremor(18f);
                    for (int i = 0; i < 36; i++)
                    {
                        if (i % 9 < 2) continue;
                        Atirar(NPC.Center, (MathHelper.TwoPi * i / 36f).ToRotationVector2() * 9f * R, 46, 320 + i % 8, Ouro, 1.4f);
                    }
                }
                if (t > ciclo * vezes + 50) Mudar(Pairar);
                break;
            }
        }
    }

    // a família em julgamento, mostrada acima da cabeça: o ícone grande é a que vale, e os quatro pontos lembram a ordem
    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Estado == Morrendo) return;
        Vector2 topo = NPC.Center + new Vector2(0f, -NPC.height * 0.5f - 90f);
        float pulso = 0.85f + 0.15f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 5f);
        for (int f = 0; f < 4; f++)
        {
            Vector2 p = topo + new Vector2((f - 1.5f) * 54f, 64f);
            bool vale = julgando < 0 || f == julgando;
            Vfx.Glow(p, CoresFamilia[f], vale ? 30f * pulso : 14f, vale ? 0.9f : 0.3f);
        }
        if (julgando < 0) return;
        Color c = CoresFamilia[julgando];
        Vfx.Glow(topo, c, 90f * pulso, 0.7f);
        Vfx.Anel(topo, c, 62f, 0.9f);
        try
        {
            Texture2D t = ArteChefe.P(IconeFamilia[julgando]);
            float s = 64f / Math.Max(t.Width, t.Height);
            spriteBatch.Draw(t, topo - screenPos, null, Color.White, julgando == Aco ? 0f : -MathHelper.PiOver4, t.Size() / 2f, s, SpriteEffects.None, 0f);
        }
        catch (Exception) { }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaJuiz>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueV5.Juiz(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(JuizSemFio));
}

// Jurado de porcelana: fica na sua cadeira acima do Juiz. Quando o voto dele ganha (ai[3] > 0), levanta e atira cacos.
// ai[0] = Juiz, ai[1] = cadeira (0 a 2), ai[3] = ticks do voto
public class JuradoDePorcelana : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/JuizSemFio/JuizSemFioLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<JuizSemFio>();
    protected override int Poeira => DustID.Platinum;
    protected override float EscalaArte => 3.4f;

    public override void SetDefaults()
    {
        NPC.width = 60; NPC.height = 84;
        NPC.lifeMax = 150000; NPC.damage = 90; NPC.defense = 50;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.Item27;
        NPC.aiStyle = -1;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC juiz = Main.npc[(int)NPC.ai[0]];
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        int cadeira = (int)NPC.ai[1];
        NPC.ai[2]++;
        Vector2 quer = juiz.Center + new Vector2((cadeira - 1) * 300f, -juiz.height * 0.5f - 210f + (float)Math.Sin(NPC.ai[2] * 0.04f + cadeira) * 14f);
        if (NPC.ai[3] > 0f) quer.Y -= 40f;
        NPC.velocity = (quer - NPC.Center) * 0.12f;
        if (NPC.velocity.Length() > 30f) NPC.velocity = NPC.velocity.SafeNormalize(Vector2.Zero) * 30f;
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        Lighting.AddLight(NPC.Center, 0.5f, 0.5f, 0.6f);
        if (NPC.ai[3] > 0f)
        {
            if (NPC.ai[3] == 50f) Atacando = true;
            if (!Main.dedServ && Main.rand.NextBool(2))
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.GoldFlame, 0f, -2f, 0, default, 1.3f).noGravity = true;
            if ((int)NPC.ai[3] == 30 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 d = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                for (int k = -1; k <= 1; k++)
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, d.RotatedBy(k * 0.22f) * 10f, ModContent.ProjectileType<ProjChefe>(), Escala.Proj(40), 0f,
                        Main.myPlayer, 320 + Main.rand.Next(8), ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.15f);
            }
            NPC.ai[3]--;
        }
    }
}
