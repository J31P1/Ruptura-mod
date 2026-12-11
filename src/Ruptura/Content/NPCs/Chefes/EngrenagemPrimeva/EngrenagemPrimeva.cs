using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Ruptura.Content.NPCs.Chefes.FolhaEngrenagemPrimeva;

namespace Ruptura.Content.NPCs.Chefes.EngrenagemPrimeva;

// A Engrenagem Primeva (chefe 13): na Forja Sem Sol, depois do Colosso. Uma esfera de latão do tamanho de uma casa, a primeira
// máquina dos Tecelões, com quatro dentes de latão girando em volta, que disparam junto com ela; quebrar um dente desliga
// uma parte da máquina, mas o vapor escapa pelo buraco (Armas Lentas). O latão fechado segura boa parte do dano: o corpo
// só leva dano cheio enquanto a válvula está aberta, logo depois de soltar o vapor.
// Fase 1, pistões: sobem um a um embaixo do jogador, e a prensa. Fase 2, engrenagens: vira serra, e engrenagens soltas
// rolam pelas paredes, teto e chão. Fase 3, arco: feixes elétricos giram e o Piso elétrico acende placas do chão em
// padrões (pule na hora certa). Fase 4, sobrecarga: sem dentes, tudo de uma vez.
[AutoloadBossHead]
public class EngrenagemPrimeva : ChefeV4
{
    const int Pairar = 0, Pistoes = 1, Rajada = 2, Prensa = 3, Serra = 4, Vapor = 5, Arcos = 6, Tempestade = 7, Sobrecarga = 8;
    public const float Esc = Porte.Engrenagem;

    protected override int QL => L;
    protected override int QA => A;
    protected override int Colunas => FolhaEngrenagemPrimeva.Colunas;
    protected override int TotalFases => 4;
    protected override float[] Limiares => new[] { 0.75f, 0.5f, 0.25f };
    protected override Anim AnimTransicao(int deFase) => deFase == 1 ? Trans12 : deFase == 2 ? Trans23 : Trans34;
    protected override Anim AnimMorte => Morte;
    protected override int VidaBase => 120000;
    protected override int DanoBase => 130;
    protected override int DefesaBase => 56;
    protected override string NomeTrilha => "chefe13_engrenagem";
    protected override int MusicaReserva => MusicID.Boss3;
    public override string Fundo => "Ruptura/Content/NPCs/Chefes/EngrenagemPrimeva/EngrenagemPrimeva_Fundo";
    public override Color CorTema => new(255, 200, 90);
    protected override ModBossBar Barra => ModContent.GetInstance<BarraMecanico>();
    protected override int PoeiraTema => DustID.GoldFlame;
    protected override float EscalaArte => Esc;

    // a fornalha no meio da esfera, medida na folha em cada fase: é dela que saem engrenagens, arcos e a sobrecarga
    Vector2 Nucleo => Fase == 1 ? Ponto(-17, 7) : Fase == 2 ? Ponto(-5, 2) : Fase == 3 ? Ponto(-12, 4) : Ponto(-4, -8);
    public override Vector2 OrigemDoLaser => Nucleo;
    protected override Vector2[] PontosDeAtaque => new[] { Nucleo };

    protected override float EscalaTiro => Porte.Tiro(Esc);
    protected override float NucleoContato => 0.55f;
    protected override float Folga => NPC.height * 0.5f + 170f;
    protected override bool GolpeDeCorpo => NPC.velocity.Length() > 17f;
    protected override float Rastro => Estado == Serra || Estado == Prensa ? 0.7f : 0f;
    public override float PulsoFundo => Estado == Sobrecarga ? 0.6f : 0f;
    public override float PulsoBarra => Fase == 4 ? 0.5f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.25f) : 0f;

    static readonly int Engr = ProjChefe.Gira | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Fumo = ProjChefe.Fumaca | ProjChefe.Atravessa | ProjChefe.Cor(0);
    static readonly int Faisca = ProjChefe.Acelera | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0);

    // ---- máquina fixa (pedido do jogador): ela não sai do lugar onde foi ligada. Na Forja Sem Sol é o meio da câmara
    // dela; fora da Forja fica onde foi invocada. Quem se afasta demais não consegue ferir a máquina.
    Vector2 ancora;
    bool ancorado;
    float miraSerra;
    const float Alcance = 2100f;

    void Ancorar(Player alvo)
    {
        if (ancorado) return;
        ancorado = true;
        ancora = Biomas.BiomasV3.NaForja() ? global::Ruptura.Content.Subworlds.ForjaSemSol.CentroEngrenagem
            : alvo.Center + new Vector2(0f, -(NPC.height * 0.5f + 140f));
        NPC.Center = ancora;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    void Parado(float balanco = 6f)
    {
        Vector2 quer = ancora + new Vector2(0f, (float)Math.Sin(Main.GameUpdateCount * 0.03f) * balanco);
        Vector2 v = (quer - NPC.Center) * 0.12f;
        if (v.Length() > 9f) v = v.SafeNormalize(Vector2.Zero) * 9f;   // volta devagar depois da prensa
        NPC.velocity = v;
        Olhar(Alvo.Center);
    }

    protected override void PoseDeApresentacao(Player alvo)
    {
        Ancorar(alvo);
        Parado(3f);
    }

    public override void SendExtraAI(System.IO.BinaryWriter writer) { writer.Write(ancorado); writer.Write(ancora.X); writer.Write(ancora.Y); }
    public override void ReceiveExtraAI(System.IO.BinaryReader reader) { ancorado = reader.ReadBoolean(); ancora = new Vector2(reader.ReadSingle(), reader.ReadSingle()); }

    public float RaioOrbita => NPC.width * 0.5f + 150f;
    public Vector2 PontoDoDente(int vaga) => NPC.Center + (NPC.localAI[1] + MathHelper.PiOver2 * vaga).ToRotationVector2() * RaioOrbita;

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = (int)(CaixaL1 * 0.6f * Esc);
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.value = Item.buyPrice(gold: 40);
    }

    protected override (Anim anim, int ticks, bool loop) AnimEstado()
    {
        Anim idle = Fase == 1 ? F1Idle : Fase == 2 ? F2Idle : Fase == 3 ? F3Idle : F4Idle;
        Anim golpe = Fase == 1 ? F1Pistao : Fase == 2 ? F2Engrenagens : Fase == 3 ? F3Arco : F4Sobrecarga;
        return (int)Estado switch
        {
            Pistoes or Prensa => (Fase == 1 ? F1Pistao : golpe, 4, true),
            Rajada or Vapor => (golpe, 4, false),
            Serra => (Fase >= 2 ? F2Engrenagens : idle, 2, true),
            Arcos or Tempestade => (Fase >= 3 ? F3Arco : golpe, 5, true),
            Sobrecarga => (F4Sobrecarga, 4, true),
            _ => (idle, 6, true),
        };
    }

    // ---- dentes
    List<int> DentesVivos()
    {
        var r = new List<int>();
        int tipo = ModContent.NPCType<DenteDeLatao>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (n.active && n.type == tipo && (int)n.ai[0] == NPC.whoAmI) r.Add(i);
        }
        return r;
    }

    void ChamarDentes()
    {
        if (!Servidor) return;
        int tipo = ModContent.NPCType<DenteDeLatao>();
        LimparTipo(tipo);
        for (int v = 0; v < 4; v++)
        {
            Vector2 p = PontoDoDente(v);
            NPC.NewNPC(NPC.GetSource_FromAI(), (int)p.X, (int)p.Y, tipo, 0, NPC.whoAmI, v);
        }
    }

    // chamado pelo dente quando quebra: a máquina engasga e solta vapor pelo buraco
    public void DenteQuebrou(Vector2 onde)
    {
        if (Estado == Morrendo) return;
        Tocar("dano", 1.2f, 0.2f);
        Tremor(10f);
        for (int i = 0; i < 10; i++)
        {
            Vector2 o = (MathHelper.TwoPi * i / 10f).ToRotationVector2();
            Atirar(onde, o * 6f, 28, 208 + i % 8, Fumo, 1.5f);
        }
        Debuff(ModContent.BuffType<Emperrado>(), 180, RaioOrbita + 380f);
    }

    bool ForaDeAlcance(Player p) => ancorado && Vector2.Distance(p.Center, ancora) > Alcance;

    // ---- a válvula: abre quando a máquina termina de soltar o vapor e fica aberta alguns segundos
    uint valvulaAte;
    int golpesSemVapor;
    const int TempoValvula = 320;
    bool ValvulaAberta => Main.GameUpdateCount < valvulaAte;

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // os dentes não protegem mais: o latão fechado segura boa parte do dano; com a válvula aberta o golpe entra inteiro
        if (!ValvulaAberta) modifiers.FinalDamage *= 0.4f;
        // de longe demais os tiros só riscam o latão
        if (ForaDeAlcance(Alvo)) modifiers.FinalDamage *= 0.05f;
    }

    // ---- engrenagens que rolam pelas paredes, teto e chão: saem do corpo em linha reta e, ao encostar num bloco, rolam
    // grudadas na superfície, contornando as quinas. Todos acompanham pela mesma conta; cada cliente cuida do próprio jogador.
    struct Roda { public Vector2 Pos, Dir, Normal; public uint Nasce; public bool Rolando; public float Giro, Ignora; public int Sprite; }
    readonly List<Roda> rodas = new();
    const float RaioRoda = 24f;

    static bool Solido(Vector2 w)
    {
        int x = (int)(w.X / 16f), y = (int)(w.Y / 16f);
        if (!WorldGen.InWorld(x, y, 5)) return true;
        Tile tl = Main.tile[x, y];
        return tl.HasTile && Main.tileSolid[tl.TileType] && !Main.tileSolidTop[tl.TileType];
    }

    void LancarRoda(Vector2 de, Vector2 dir)
    {
        if (rodas.Count >= 14) return;
        rodas.Add(new Roda { Pos = de, Dir = dir.SafeNormalize(Vector2.UnitY), Nasce = Main.GameUpdateCount, Sprite = 288 + rodas.Count * 5 % 16 });
        if (!Main.dedServ) Vfx.Estouro(de, new Color(255, 200, 90), 70f, 6, false);
    }

    void CuidarDasRodas(Player alvo)
    {
        if (rodas.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        float vel = (6.5f + Fase * 0.5f) * R;
        for (int i = rodas.Count - 1; i >= 0; i--)
        {
            Roda r = rodas[i];
            uint idade = agora - r.Nasce;
            if (idade > 660 || (!r.Rolando && idade > 150)) { rodas.RemoveAt(i); continue; }
            if (!r.Rolando)
            {
                Vector2 prox = r.Pos + r.Dir * 12f;
                if (Solido(prox + r.Dir * RaioRoda))
                {
                    // encostou: gruda na superfície e rola na direção do jogador
                    if (Math.Abs(r.Dir.X) > Math.Abs(r.Dir.Y))
                    {
                        r.Normal = new Vector2(-Math.Sign(r.Dir.X), 0f);
                        r.Dir = new Vector2(0f, alvo.Center.Y > r.Pos.Y ? 1f : -1f);
                    }
                    else
                    {
                        r.Normal = new Vector2(0f, -Math.Sign(r.Dir.Y));
                        r.Dir = new Vector2(alvo.Center.X > r.Pos.X ? 1f : -1f, 0f);
                    }
                    r.Rolando = true;
                    Tocar("golpe1", 0.5f, 0.6f);
                }
                else r.Pos = prox;
                r.Giro += 0.3f;
            }
            else
            {
                float resta = vel;
                int guarda = 0;
                while (resta > 0f && guarda++ < 10)
                {
                    float passo = Math.Min(4f, resta);
                    resta -= passo;
                    if (Solido(r.Pos + r.Dir * (RaioRoda + 2f)))
                    {
                        // canto de dentro: sobe pela parede da frente
                        (r.Dir, r.Normal) = (r.Normal, -r.Dir);
                        continue;
                    }
                    r.Pos += r.Dir * passo;
                    r.Giro += passo / RaioRoda * (r.Normal.X * r.Dir.Y - r.Normal.Y * r.Dir.X);
                    if (r.Ignora > 0f) { r.Ignora -= passo; continue; }
                    Vector2 contato = r.Pos - r.Normal * (RaioRoda + 6f);
                    if (!Solido(contato) && !Solido(contato - r.Dir * RaioRoda * 0.8f))
                    {
                        // canto de fora: dá a volta na quina
                        (r.Dir, r.Normal) = (-r.Normal, r.Dir);
                        r.Ignora = RaioRoda * 2f;
                    }
                }
                if (!Main.dedServ && (agora & 3) == 0)
                    Vfx.Soltar(Vfx.PFaisca, r.Pos - r.Normal * RaioRoda, -r.Dir * 3f + r.Normal * 2f + Main.rand.NextVector2Circular(1f, 1f), new Color(255, 200, 90), 12f, 12);
            }
            if (!Main.dedServ)
            {
                Player lp = Main.LocalPlayer;
                if (lp.active && !lp.dead && !lp.immune && Vector2.Distance(lp.Center, r.Pos) < RaioRoda + 14f)
                    lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(70, (int)(NPC.damage * 0.7f)), lp.Center.X < r.Pos.X ? -1 : 1);
            }
            rodas[i] = r;
        }
    }

    // ---- Piso elétrico: placas do chão em volta do jogador acendem em padrões. Quem estiver pisando numa placa acesa
    // leva o choque; quem estiver no ar escapa.
    struct Placa { public float X0, X1, Y; public uint Liga; public bool Primeira; }
    readonly List<Placa> placas = new();
    const int AtivaPlaca = 20;
    const float LarguraPlaca = 96f;

    // padrão 0 = pares, 1 = ímpares, 2 = onda que corre a partir de um lado, 3 = todas, 4 = duas em cada três
    void Eletrificar(Player alvo, int padrao, int aviso, int lado)
    {
        uint agora = Main.GameUpdateCount;
        float x0 = alvo.Center.X - 9.5f * LarguraPlaca;
        bool primeira = true;
        for (int i = 0; i < 19; i++)
        {
            bool liga = padrao switch { 0 => i % 2 == 0, 1 => i % 2 == 1, 4 => i % 3 != 1, _ => true };
            if (!liga) continue;
            float cx = x0 + (i + 0.5f) * LarguraPlaca;
            float y = UtilV2.Chao(new Vector2(cx, alvo.Center.Y - 60f), 30);
            int atraso = padrao == 2 ? (lado > 0 ? i : 18 - i) * 4 : 0;
            placas.Add(new Placa { X0 = cx - LarguraPlaca * 0.5f + 3f, X1 = cx + LarguraPlaca * 0.5f - 3f, Y = y, Liga = agora + (uint)(aviso + atraso), Primeira = primeira });
            primeira = false;
        }
        Tocar("golpe3", 0.7f, 0.5f);
    }

    void CuidarDasPlacas()
    {
        if (placas.Count == 0) return;
        uint agora = Main.GameUpdateCount;
        for (int i = placas.Count - 1; i >= 0; i--)
        {
            Placa pl = placas[i];
            if (agora > pl.Liga + AtivaPlaca) { placas.RemoveAt(i); continue; }
            if (agora < pl.Liga) continue;
            if (agora == pl.Liga && pl.Primeira) { Tocar("golpe2", 0.8f, 0.6f); Tremor(4f); }
            Lighting.AddLight(new Vector2((pl.X0 + pl.X1) * 0.5f, pl.Y - 10f), 0.4f, 0.7f, 1f);
            if (Main.dedServ) continue;
            if (Main.rand.NextBool(3))
                Dust.NewDustPerfect(new Vector2(Main.rand.NextFloat(pl.X0, pl.X1), pl.Y - 4f), DustID.Electric, new Vector2(0f, -Main.rand.NextFloat(1f, 4f)), 0, default, 1f).noGravity = true;
            Player lp = Main.LocalPlayer;
            if (lp.active && !lp.dead && !lp.immune && lp.velocity.Y == 0f && lp.Center.X >= pl.X0 && lp.Center.X <= pl.X1 && Math.Abs(lp.Bottom.Y - pl.Y) < 20f)
            {
                lp.Hurt(PlayerDeathReason.ByNPC(NPC.whoAmI), Math.Max(70, (int)(NPC.damage * 0.65f)), lp.Center.X < NPC.Center.X ? -1 : 1);
                lp.AddBuff(BuffID.Electrified, 90);
            }
        }
    }

    protected override void DesenharPorCima(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        uint agora = Main.GameUpdateCount;
        // a válvula aberta: o núcleo brilha e pulsa (é a hora de bater)
        if (ValvulaAberta)
        {
            float resta = Math.Min(1f, (valvulaAte - agora) / 40f);
            float pulso = 0.75f + 0.25f * (float)Math.Sin(agora * 0.3f);
            Vfx.Glow(Nucleo, new Color(255, 230, 150), NPC.width * 0.3f, 0.7f * resta * pulso);
            Vfx.Anel(Nucleo, new Color(255, 200, 90), NPC.width * 0.22f, 0.9f * resta);
        }
        foreach (var r in rodas)
        {
            Texture2D tex = ArteChefe.P(r.Sprite);
            float esc = RaioRoda * 2.3f / Math.Max(1, tex.Width);
            Vfx.Glow(r.Pos, new Color(255, 200, 90), RaioRoda * 1.8f, 0.35f);
            spriteBatch.Draw(tex, r.Pos - screenPos, null, Color.Lerp(Lighting.GetColor((int)(r.Pos.X / 16f), (int)(r.Pos.Y / 16f)), Color.White, 0.6f), r.Giro, tex.Size() / 2f, esc, SpriteEffects.None, 0f);
        }
        foreach (var pl in placas)
        {
            bool ativa = agora >= pl.Liga;
            float k = ativa ? 1f : MathHelper.Clamp(1f - (pl.Liga - agora) / 34f, 0f, 1f);
            Vector2 a = new(pl.X0, pl.Y - 3f), b = new(pl.X1, pl.Y - 3f);
            if (!ativa)
            {
                float pisca = 0.5f + 0.5f * (float)Math.Sin(agora * (0.3f + 0.5f * k));
                ArteChefe.Linha(a, b, Color.Lerp(new Color(120, 100, 60), new Color(255, 220, 90), k * pisca) * 0.75f, 4f);
                continue;
            }
            Color raio = new(170, 230, 255);
            ArteChefe.Linha(a, b, raio, 6f);
            Vector2 antes = a;
            for (int s = 1; s <= 6; s++)
            {
                Vector2 q = new(MathHelper.Lerp(pl.X0, pl.X1, s / 6f), pl.Y - 6f - (s == 6 ? 0f : Main.rand.NextFloat(4f, 22f)));
                ArteChefe.Linha(antes, q, Color.White * 0.8f, 2f);
                antes = q;
            }
            Vfx.Glow((a + b) * 0.5f, raio, 60f, 0.45f);
        }
    }

    protected override void AoMudarFase(int nova)
    {
        Tremor(18f);
        if (nova <= 3) ChamarDentes();
        else
        {
            LimparTipo(ModContent.NPCType<DenteDeLatao>());
            NPC.defense = DefesaBase - 14;
        }
        for (int k = 0; k < 2; k++) Chamar(ModContent.NPCType<AutomatoDeLatao>(), 4, Main.rand.NextFloat(MathHelper.TwoPi));
    }

    protected override void AoTransicionar(int t)
    {
        if (ancorado) Parado(0f);
        NPC.rotation = MathHelper.WrapAngle(NPC.rotation) * 0.88f;
        NPC.localAI[1] += 0.05f;
        if (t == 1) Tocar("golpe4", 1.2f, -0.3f);
        if (t % 16 == 0)
        {
            Tremor(6f);
            Anel(NPC.Center, 12, 7f, 30, 288 + t / 16 % 16, Engr, t * 0.05f, 1.3f);
        }
        Poeira(DustID.Smoke, 2, 6f, 2f);
        Poeira(DustID.GoldFlame, 1, 8f, 1.6f);
    }

    protected override void AoMorrerAnim(int t)
    {
        if (t == 1) { LimparTipo(ModContent.NPCType<DenteDeLatao>(), ModContent.NPCType<AutomatoDeLatao>()); rodas.Clear(); placas.Clear(); }
        Poeira(DustID.Smoke, 3, 8f, 2.2f);
        Poeira(DustID.Electric, 2, 10f, 1.4f);
        if (t % 12 == 0) { Tocar("dano", 0.9f, -0.4f + t / 150f); Tremor(7f); }
        if (t == DuracaoMorte - 8) { Tremor(26f); Explosao(NPC.Center, NPC.width * 0.9f, 0); Anel(NPC.Center, 30, 12f, 0, 288, Engr, 0f, 1.6f); }
    }

    protected override void IA(Player alvo)
    {
        int t = (int)Timer;
        Ancorar(alvo);
        if (Aux == 0 && Servidor)
        {
            Aux = 1;
            ChamarDentes();
            NPC.netUpdate = true;
        }
        if (ForaDeAlcance(alvo) && !Main.dedServ && Main.GameUpdateCount % 20 == 0)
            Vfx.Choque(NPC.Center, new Color(255, 200, 90), RaioOrbita + 120f, 22);   // escudo de vapor: aviso de que está fora de alcance
        var dentes = DentesVivos();
        int vivos = dentes.Count;
        // a órbita acelera a cada fase e a cada dente perdido
        NPC.localAI[1] += (0.016f + 0.004f * Fase + 0.003f * (4 - vivos)) * R * (Estado == Sobrecarga ? 2f : 1f);
        Lighting.AddLight(NPC.Center, 1.1f, 0.8f, 0.35f);
        if (Estado != Serra) NPC.rotation = MathHelper.WrapAngle(NPC.rotation) * 0.88f;
        CuidarDasRodas(alvo);
        CuidarDasPlacas();

        switch ((int)Estado)
        {
            case Pairar:
            {
                Parado();
                int espera = Fase == 1 ? 54 : Fase == 2 ? 40 : Fase == 3 ? 30 : 22;
                if (Servidor && t > espera / R)
                {
                    var op = new List<int>();
                    switch (Fase)
                    {
                        case 1: op.AddRange(new[] { Pistoes, Prensa, Rajada, Vapor }); break;
                        case 2: op.AddRange(new[] { Serra, Rajada, Prensa, Pistoes, Vapor }); break;
                        case 3: op.AddRange(new[] { Arcos, Tempestade, Serra, Rajada, Vapor }); break;
                        default: op.AddRange(new[] { Sobrecarga, Arcos, Tempestade, Serra, Prensa, Vapor }); break;
                    }
                    if (Fase <= 3 && vivos < 4) op.Add(Vapor);
                    NPC.localAI[2] = 0;
                    // a caldeira não aguenta mais de três golpes sem aliviar a pressão
                    int escolha = ++golpesSemVapor >= 3 ? Vapor : Sortear(op.ToArray());
                    if (escolha == Vapor) golpesSemVapor = 0;
                    Mudar(escolha);
                }
                break;
            }
            case Pistoes:
            {
                // pistões sobem um a um embaixo do jogador: cada um mira onde ele está naquela hora; quem para leva o pistão
                Parado();
                int n = Fase == 1 ? 8 : Fase == 2 ? 10 : 12;
                int ritmo = Fase >= 3 ? 10 : 13;
                if (t >= 14 && (t - 14) % ritmo == 0 && (t - 14) / ritmo < n)
                {
                    int k = (t - 14) / ritmo;
                    Tocar("golpe1", 0.8f, 0.1f + k * 0.03f);
                    Coluna(alvo.Center.X + alvo.velocity.X * 6f, alvo.Center.Y, 420f, 24, 5, 38);
                }
                if (t >= 38 && (t - 38) % ritmo == 0 && (t - 38) / ritmo < n) Tremor(5f);
                if (t > 14 + n * ritmo + 40) Mudar(Pairar);
                break;
            }
            case Rajada:
            {
                // cada dente vivo dispara um leque de engrenagens; o corpo solta engrenagens que rolam pelas superfícies
                Parado();
                int ondas = 3 + Fase / 2;
                if (t >= 12 && (t - 12) % 20 == 0 && (t - 12) / 20 < ondas)
                {
                    int k = (t - 12) / 20;
                    Tocar("golpe2", 0.9f, k * 0.1f);
                    Vector2 mira = alvo.Center + alvo.velocity * 10f;
                    foreach (int i in dentes)
                        Leque(Main.npc[i].Center, mira, 3, 0.5f, 11f * R, 32, 288 + (k * 4 + i) % 16, Engr, 1.3f);
                    if (vivos < 4 || Fase >= 2)
                    {
                        // diagonais para baixo; da fase 3 em diante também para cima (teto)
                        bool cima = Fase >= 3 && k % 2 == 1;
                        for (int sd = -1; sd <= 1; sd += 2)
                            LancarRoda(NPC.Center + new Vector2(sd * NPC.width * 0.4f, cima ? -NPC.height * 0.3f : NPC.height * 0.3f), new Vector2(sd * 0.75f, cima ? -0.65f : 0.65f));
                    }
                }
                if (t > 20 + ondas * 20) Mudar(Pairar);
                break;
            }
            case Prensa:
            {
                // a prensa: a máquina solta os freios e despenca no chão debaixo dela. Explosão, onda de choque, engrenagens para
                // todo lado e fileiras de pistões correndo para as paredes; depois o guincho puxa ela de volta para o lugar.
                if (t < 30)
                {
                    Parado(0f);
                    NPC.position.X += (float)Math.Sin(t * 1.7f) * (t / 30f) * 5f;   // treme cada vez mais antes de cair
                    if (t == 8)
                    {
                        Aviso(NPC.Center, 1200f, MathHelper.PiOver2, 5);
                        Tocar("golpe3", 1f, -0.2f);
                    }
                }
                else if (t == 30)
                {
                    NPC.localAI[0] = UtilV2.Chao(new Vector2(NPC.Center.X, NPC.Center.Y), 90);
                    NPC.velocity = new Vector2(0f, 30f * R);
                    NPC.netUpdate = true;
                }
                else if (NPC.velocity.Y > 1f)
                {
                    if (NPC.Bottom.Y >= NPC.localAI[0] - 8f || t > 80)
                    {
                        NPC.velocity = Vector2.Zero;
                        Tocar("golpe1", 1.3f, -0.4f);
                        Tremor(24f);
                        Explosao(NPC.Bottom - new Vector2(0f, 60f), NPC.width * 0.7f, 60);
                        Onda(NPC.Bottom - new Vector2(0f, 20f), 7f, 24, 5, 34);
                        Anel(NPC.Bottom - new Vector2(0f, 80f), 10 + Fase * 2, 8f, 32, 288, Engr, Main.rand.NextFloat(), 1.4f);
                        for (int k = 1; k <= 7 + Fase; k++)
                            for (int sd = -1; sd <= 1; sd += 2)
                                Coluna(NPC.Center.X + sd * (NPC.width * 0.5f + k * 125f), NPC.Bottom.Y, 380f, 14 + k * 6, 5, 38);
                        NPC.localAI[2]++;
                    }
                }
                else
                {
                    // o guincho recolhe a máquina
                    if (t % 6 == 0) Poeira(DustID.Smoke, 2, 4f, 1.6f);
                    Parado(0f);
                    if (Vector2.Distance(NPC.Center, ancora) < 24f || t > 190)
                    {
                        int voltas = Fase == 1 ? 1 : Fase <= 3 ? 2 : 3;
                        if (NPC.localAI[2] < voltas && Servidor) Mudar(Prensa, 14);
                        else Mudar(Pairar);
                    }
                }
                break;
            }
            case Serra:
            {
                // gira como uma serra sem sair do eixo: solta engrenagens em espiral pelas bordas e, três vezes, arremessa duas
                // serras gigantes que quicam nas paredes da câmara
                Parado(0f);
                int ciclo = (int)(60 / R);
                int k = t % ciclo;
                float giro = Math.Min(1f, t / 30f);
                NPC.rotation += 0.42f * giro * (NPC.localAI[0] == 0f ? 1f : NPC.localAI[0]);
                if (t == 1) { NPC.localAI[0] = Main.rand.NextBool() ? 1f : -1f; NPC.netUpdate = true; Tocar("golpe2", 1f, 0.3f); }
                if (k == 8)
                {
                    Vector2 mira = alvo.Center + alvo.velocity * 20f;
                    miraSerra = (mira - NPC.Center).ToRotation();
                    Aviso(NPC.Center, 1700f, miraSerra - 0.22f, 5);
                    Aviso(NPC.Center, 1700f, miraSerra + 0.22f, 5);
                    NPC.netUpdate = true;
                }
                if (k == 26)
                {
                    Tocar("golpe1", 1f, 0.2f);
                    Tremor(8f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        Vector2 dir = (miraSerra + sd * 0.22f).ToRotationVector2();
                        int id = Atirar(NPC.Center + dir * NPC.width * 0.45f, dir * 15f * R, 38, 288 + (t / ciclo * 4) % 16,
                            ProjChefe.Gira | ProjChefe.Brilho | ProjChefe.Quica | ProjChefe.Cor(0), 3.4f);
                        if (id >= 0 && id < Main.maxProjectiles) { Main.projectile[id].timeLeft = 300; Main.projectile[id].netUpdate = true; }
                    }
                }
                if (t > 20 && t % 4 == 0)
                {
                    Vector2 borda = (t * 0.19f * (NPC.localAI[0] == 0f ? 1f : NPC.localAI[0])).ToRotationVector2();
                    Atirar(NPC.Center + borda * NPC.width * 0.46f, borda.RotatedBy(MathHelper.PiOver2 * 0.8f) * 6.5f * R, 30, 288 + (t / 4) % 16, Engr, 1.3f);
                    if (Fase >= 3) Atirar(NPC.Center - borda * NPC.width * 0.46f, -borda.RotatedBy(MathHelper.PiOver2 * 0.8f) * 6.5f * R, 30, 296 + (t / 4) % 8, Engr, 1.3f);
                }
                if (t >= ciclo * 3) Mudar(Pairar);
                break;
            }
            case Vapor:
            {
                // a máquina alivia a pressão: duas espirais de vapor e um sopro que deixa as armas lentas; depois a válvula abre
                Parado();
                if (t == 1) Tocar("golpe4", 1f, 0.4f);
                if (t >= 14 && t < 84 && t % 5 == 0)
                    for (int s = 0; s < 2; s++)
                    {
                        Vector2 o = (t * 0.21f + MathHelper.Pi * s).ToRotationVector2();
                        Atirar(NPC.Center + o * NPC.width * 0.45f, o * (6f + t % 3 * 1.5f) * R, 28, 208 + t % 8, Fumo, 1.6f);
                    }
                if (t == 40 || t == 72)
                {
                    Tremor(6f);
                    Debuff(ModContent.BuffType<Emperrado>(), 240, RaioOrbita + 460f);
                    Poeira(DustID.Smoke, 30, 14f, 2.4f);
                }
                if (t == 86)
                {
                    valvulaAte = Main.GameUpdateCount + TempoValvula;
                    Tocar("golpe3", 0.8f, 0.6f);
                    if (!Main.dedServ)
                    {
                        Vfx.Estouro(Nucleo, new Color(255, 230, 150), 160f, 16);
                        CombatText.NewText(NPC.getRect(), new Color(255, 220, 120), Gerados.Textos.Pt ? "Válvula aberta!" : "Valve open!", true);
                    }
                }
                if (t > 100) Mudar(Pairar);
                break;
            }
            case Arcos:
            {
                // feixes elétricos saem do corpo, um por dente vivo (dois no mínimo, seis na sobrecarga), e giram devagar
                Parado();
                if (t == 1) { Tocar("golpe3", 1.1f, 0.2f); NPC.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t == 12)
                {
                    int n = Fase == 4 ? 6 : Math.Max(2, vivos);
                    float giro = (Main.rand.NextBool() ? 1f : -1f) * 0.011f * R;
                    for (int i = 0; i < n; i++)
                        Laser(Nucleo, NPC.localAI[0] + MathHelper.TwoPi * i / n, giro, 40, 2, 150, NPC.whoAmI, 1900f, 44);
                }
                if (t >= 60 && t < 200 && t % 24 == 0)
                {
                    Tocar("golpe2", 0.7f, 0.5f);
                    Leque(Nucleo, alvo.Center, 5, 1f, 10f * R, 32, 176 + t / 24 % 8, Faisca, 1.3f);
                }
                if (t > 215) Mudar(Pairar);
                break;
            }
            case Tempestade:
            {
                // Piso elétrico: as placas do chão em volta do jogador acendem em padrões (pares, ímpares, uma onda que corre e
                // todas de uma vez). Esteja no ar quando a placa acender; faíscas do núcleo apertam quem pula cedo demais.
                Parado();
                if (t == 1) Tocar("golpe3", 1f, -0.2f);
                int aviso = Fase == 4 ? 24 : 30;
                if (t == 10) Eletrificar(alvo, 0, aviso, 1);
                if (t == 56) Eletrificar(alvo, 1, aviso, 1);
                if (t == 100) Eletrificar(alvo, 2, aviso, alvo.Center.X > NPC.Center.X ? 1 : -1);
                if (t == 196) Eletrificar(alvo, 3, aviso + 8, 1);
                if (t >= 30 && t < 220 && t % 26 == 0)
                    Leque(Nucleo, alvo.Center, 3, 0.5f, 9f * R, 30, 176 + t / 26 % 8, Faisca, 1.2f);
                if (t > 196 + aviso + 8 + AtivaPlaca + 10) Mudar(Pairar);
                break;
            }
            case Sobrecarga:
            {
                // tudo de uma vez: seis feixes girando para um lado, depois para o outro, vapor em espiral e engrenagens em anel,
                // e no fim a caldeira estoura
                Parado(0f);
                if (t == 1) { Tocar("golpe4", 1.3f, -0.4f); Tremor(16f); NPC.localAI[0] = Main.rand.NextFloat(MathHelper.TwoPi); NPC.netUpdate = true; }
                if (t == 20 || t == 150)
                {
                    float giro = (t == 20 ? 0.009f : -0.012f) * R;
                    for (int i = 0; i < 6; i++)
                        Laser(Nucleo, NPC.localAI[0] + MathHelper.TwoPi * i / 6f + (t == 150 ? 0.5f : 0f), giro, 36, i % 2 == 0 ? 5 : 2, 110, NPC.whoAmI, 1900f, 46);
                }
                if (t >= 30 && t < 270 && t % 6 == 0)
                {
                    Vector2 o = (t * 0.17f).ToRotationVector2();
                    Atirar(NPC.Center + o * NPC.width * 0.45f, o * 7f * R, 28, 208 + t % 8, Fumo, 1.6f);
                }
                if (t >= 45 && t < 270 && t % 45 == 0)
                {
                    Tocar("golpe2", 0.9f, 0.2f);
                    int k = t / 45;
                    bool cima = k % 2 == 1;
                    for (int sd = -1; sd <= 1; sd += 2)
                        LancarRoda(NPC.Center + new Vector2(sd * NPC.width * 0.4f, cima ? -NPC.height * 0.3f : NPC.height * 0.3f), new Vector2(sd * 0.75f, cima ? -0.65f : 0.65f));
                }
                if (t == 100) Eletrificar(alvo, 4, 30, 1);
                if (t % 60 == 30) Debuff(ModContent.BuffType<Emperrado>(), 150, RaioOrbita + 300f);
                if (t >= 250 && t < 290) Poeira(DustID.Torch, 5, 16f, 2.2f);
                if (t == 290)
                {
                    Tocar("golpe1", 1.4f, -0.5f);
                    Tremor(26f);
                    Explosao(Nucleo, NPC.width * 0.5f + 380f, 70);
                    Anel(Nucleo, 28, 10f * R, 34, 192, ProjChefe.Queima | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 0f, 1.6f);
                }
                if (t > 312) Mudar(Pairar);
                break;
            }
        }
    }

    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<Itens.BolsaEngrenagem>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (var r in Itens.SaqueChefes.Engrenagem(false)) normal.OnSuccess(r);
        npcLoot.Add(normal);
    }

    public override void OnKill() => RupturaWorldSystem.Marcar(nameof(EngrenagemPrimeva));
}

// Dente de latão: engrenagem que gira em volta do chefe. Machuca ao toque, protege o corpo e atira junto com ele.
// ai[0] = chefe, ai[1] = vaga na órbita (0 a 3).
public class DenteDeLatao : ModNPC
{
    public override string Texture => ArteChefe.Vazio;
    int Vaga => Math.Clamp((int)NPC.ai[1], 0, 3);

    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = NPC.height = (int)(24 * EngrenagemPrimeva.Esc);
        NPC.lifeMax = 7000;
        NPC.damage = 90;
        NPC.defense = 34;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
        NPC.aiStyle = -1;
        NPC.dontCountMe = true;
        NPC.npcSlots = 0f;
        NPC.value = 0;
        NPC.lavaImmune = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(7000 * Escala.Vida * 0.8f);
        NPC.damage = (int)(90 * Escala.Dano);
    }

    bool Pegar(out NPC c)
    {
        c = default;
        int i = (int)NPC.ai[0];
        if (i < 0 || i >= Main.maxNPCs) return false;
        c = Main.npc[i];
        return c.active && c.type == ModContent.NPCType<EngrenagemPrimeva>();
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.BossNoCheese;
        return !(Pegar(out NPC c) && ChefeBase.EmCena(c));
    }

    public override void AI()
    {
        if (!Pegar(out NPC c) || c.ModNPC is not EngrenagemPrimeva eng) { NPC.active = false; return; }
        NPC.Center = eng.PontoDoDente(Vaga);
        NPC.velocity = Vector2.Zero;
        NPC.dontTakeDamage = c.dontTakeDamage;
        NPC.rotation += 0.14f;
        Lighting.AddLight(NPC.Center, 0.9f, 0.7f, 0.3f);
    }

    public override void OnKill()
    {
        if (Pegar(out NPC c) && c.ModNPC is EngrenagemPrimeva eng) eng.DenteQuebrou(NPC.Center);
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < (NPC.life <= 0 ? 34 : 4); i++)
        {
            Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 3 == 0 ? DustID.Smoke : DustID.GoldFlame, hit.HitDirection * 3f, -2f, 0, default, NPC.life <= 0 ? 2f : 1.3f);
            d.noGravity = true;
        }
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D t = ArteChefe.P(288 + Vaga * 4);
        float escala = NPC.width * 1.25f / Math.Max(1, t.Width);
        UtilV2.Brilho(NPC.Center, NPC.width * 0.6f, new Color(255, 200, 90) * 0.5f);
        spriteBatch.Draw(t, NPC.Center - screenPos, null, Color.Lerp(drawColor, Color.White, 0.5f), NPC.rotation, t.Size() / 2f, escala, SpriteEffects.None, 0f);
        return false;
    }
}

// Autômato de latão: ronda o jogador e atira engrenagens pequenas.
public class AutomatoDeLatao : LacaioBase
{
    public override string Texture => "Ruptura/Content/NPCs/Chefes/EngrenagemPrimeva/EngrenagemPrimevaLacaio";
    protected override int LL => LacL;
    protected override int LA => LacA;
    protected override int LCol => LacColunas;
    protected override Anim AMover => LacaioMover;
    protected override Anim AAtacar => LacaioAtacar;
    protected override int TipoChefe => ModContent.NPCType<EngrenagemPrimeva>();
    protected override int Poeira => DustID.GoldFlame;
    protected override float EscalaArte => Porte.Lacaio(EngrenagemPrimeva.Esc);

    public override void SetDefaults()
    {
        NPC.width = 52; NPC.height = 56;
        NPC.lifeMax = 3000; NPC.damage = 84; NPC.defense = 36;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = 0.15f;
        NPC.HitSound = SoundID.NPCHit4; NPC.DeathSound = SoundID.NPCDeath14;
        NPC.aiStyle = -1;
        NPC.lavaImmune = true;
    }

    public override void AI()
    {
        if (!ChefeVivo) { NPC.life = 0; NPC.HitEffect(); NPC.active = false; return; }
        NPC.TargetClosest(false);
        Player p = Main.player[NPC.target];
        NPC.ai[2]++;
        float ang = NPC.ai[1] + NPC.ai[2] * 0.016f;
        Vector2 quer = p.Center + ang.ToRotationVector2() * (340f + 50f * (float)Math.Sin(NPC.ai[2] * 0.05f));
        NPC.velocity = Vector2.Lerp(NPC.velocity, (quer - NPC.Center) * 0.05f, 0.12f);
        NPC.spriteDirection = p.Center.X > NPC.Center.X ? -1 : 1;
        if ((NPC.ai[2] + (int)(NPC.ai[1] * 30)) % 110 == 0)
        {
            Atacando = true;
            quadroAtaque = 0;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY) * 10f * Escala.Ritmo,
                    ModContent.ProjectileType<ProjChefe>(), Escala.Proj(30), 0f, Main.myPlayer, 288 + Main.rand.Next(16),
                    ProjChefe.Gira | ProjChefe.Brilho | ProjChefe.Atravessa | ProjChefe.Cor(0), 1.2f);
        }
        Lighting.AddLight(NPC.Center, 0.6f, 0.45f, 0.2f);
    }
}
