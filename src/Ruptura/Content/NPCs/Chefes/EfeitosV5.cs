using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// ------------------------------------------------------------------ debuffs dos chefes da V5
// Desfiado (Tecelã e Primeiro Fio): um fio do jogador foi puxado. As asas rendem a metade e os golpes saem mais fracos.
public class Desfiado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV5Player>().Desfiado = true;
}

// Sentenciado (Juiz Sem Fio): culpado. Todo dano recebido aumenta.
public class Sentenciado : DebuffChefe
{
    public override void Update(Player player, ref int buffIndex) => player.GetModPlayer<EfeitosV5Player>().Sentenciado = true;
}

public class EfeitosV5Player : ModPlayer
{
    public bool Desfiado, Sentenciado;

    public override void ResetEffects() => Desfiado = Sentenciado = false;

    public override void PostUpdateEquips()
    {
        if (!Desfiado) return;
        Player.wingTimeMax /= 2;
        if (Player.wingTime > Player.wingTimeMax) Player.wingTime = Player.wingTimeMax;
        Player.GetDamage(DamageClass.Generic) -= 0.12f;
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Sentenciado) modifiers.FinalDamage *= 1.2f;
    }

    public override void PostUpdateBuffs()
    {
        if (Main.dedServ) return;
        if (Desfiado && Main.rand.NextBool(3))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.GoldFlame, 0, -2f, 0, default, 1f).noGravity = true;
        if (Sentenciado && Main.rand.NextBool(4))
            Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.PurpleTorch, 0, 1f, 0, default, 1.1f).noGravity = true;
    }
}

// ------------------------------------------------------------------ base dos chefes da V5
// Além dos atalhos da V4: folhas com mais de uma textura, fios de costura (o laser em modo fino) e os ecos, que são
// fantasmas dos chefes já vencidos refazendo um golpe de assinatura. O eco é só um desenho: os golpes saem dos projéteis
// de sempre, disparados por quem o chamou.
public abstract class ChefeV5 : ChefeV4
{
    protected override bool GuardaFase => false;

    protected Texture2D Tex(string sufixo) =>
        ModContent.Request<Texture2D>($"Ruptura/Content/NPCs/Chefes/{GetType().Name}/{GetType().Name}{sufixo}", AssetRequestMode.ImmediateLoad).Value;

    // a mesma folha, pedida uma vez só (Texture2D aqui é uma estrutura: vazio é IsNull, não null)
    protected Texture2D Tex(ref Texture2D guarda, string sufixo)
    {
        if (guarda.IsNull) guarda = Tex(sufixo);
        return guarda;
    }

    // fio esticado entre dois pontos: aviso fino, depois fere quem encostar enquanto durar (cor 0 a 7 da paleta)
    protected void Fio(Vector2 a, Vector2 b, int aviso, int duracao, int cor, int dano = 40)
    {
        if (!Servidor) return;
        Vector2 d = b - a;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), a, new Vector2(0f, aviso), ModContent.ProjectileType<ProjLaser>(),
            Escala.Proj(dano), 0f, Main.myPlayer, d.Length(), d.ToRotation(), AjudaV3.Pacote(8 + (cor & 7), -1, duracao));
    }

    // fio que atravessa um ponto num ângulo, com o comprimento dividido para os dois lados
    protected void FioPor(Vector2 centro, float ang, float comp, int aviso, int duracao, int cor, int dano = 40)
    {
        Vector2 d = ang.ToRotationVector2() * comp / 2f;
        Fio(centro - d, centro + d, aviso, duracao, cor, dano);
    }

    // fio que gira em volta da ponta de onde sai (os fios da urdidura, varrendo devagar)
    protected void FioGira(Vector2 de, float ang, float comp, float giro, int aviso, int duracao, int cor, int dano = 40)
    {
        if (!Servidor) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), de, new Vector2(giro, aviso), ModContent.ProjectileType<ProjLaser>(),
            Escala.Proj(dano), 0f, Main.myPlayer, comp, ang, AjudaV3.Pacote(8 + (cor & 7), -1, duracao));
    }

    // some com os projéteis hostis dos chefes do mod (troca de fase, fim de um golpe longo)
    protected void LimparTiros()
    {
        if (!Servidor) return;
        int a = ModContent.ProjectileType<ProjChefe>(), b = ModContent.ProjectileType<ProjLaser>();
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            if (p.active && p.hostile && (p.type == a || p.type == b)) p.Kill();
        }
    }

    // ---------------------------------------------------------------- ecos
    public readonly struct EcoDef
    {
        public readonly string Caminho; public readonly int L, A, Col, N;
        public EcoDef(string caminho, int l, int a, int col, int n = 9) { Caminho = caminho; L = l; A = a; Col = col; N = n; }
    }

    public const int EcoFerro = 0, EcoCoro = 1, EcoMae = 2, EcoMariposa = 3, EcoEscaravelho = 4, EcoSineiro = 5, EcoLanterneira = 6,
        EcoCavaleiro = 7, EcoMatriarca = 8, EcoHidra = 9, EcoFerreiro = 10, EcoMicelia = 11, EcoArauto = 12, EcoEclipse = 13,
        EcoColosso = 14, EcoEngrenagem = 15, EcoEspelho = 16, EcoSerpente = 17, EcoAlmirante = 18, EcoChaga = 19, TotalEcos = 20;

    const string C = "Ruptura/Content/NPCs/Chefes/";
    static readonly EcoDef[] Defs =
    {
        new("Ruptura/Content/NPCs/Ferromandibula/Ferromandibula", 252, 160, 8, 8),
        new(C + "CoroDeQuartzo/CoroDeQuartzo", FolhaCoroDeQuartzo.L, FolhaCoroDeQuartzo.A, FolhaCoroDeQuartzo.Colunas),
        new(C + "MaeDasMares/MaeDasMares", FolhaMaeDasMares.L, FolhaMaeDasMares.A, FolhaMaeDasMares.Colunas),
        new(C + "MariposaDaVelaMorta/MariposaDaVelaMorta", FolhaMariposaDaVelaMorta.L, FolhaMariposaDaVelaMorta.A, FolhaMariposaDaVelaMorta.Colunas),
        new(C + "EscaravelhoDasAreias/EscaravelhoDasAreias", FolhaEscaravelhoDasAreias.L, FolhaEscaravelhoDasAreias.A, FolhaEscaravelhoDasAreias.Colunas),
        new(C + "SineiroAfogado/SineiroAfogado", FolhaSineiroAfogado.L, FolhaSineiroAfogado.A, FolhaSineiroAfogado.Colunas),
        new(C + "Lanterneira/Lanterneira", FolhaLanterneira.L, FolhaLanterneira.A, FolhaLanterneira.Colunas),
        new(C + "CavaleiroDoLimiar/CavaleiroDoLimiar", FolhaCavaleiroDoLimiar.L, FolhaCavaleiroDoLimiar.A, FolhaCavaleiroDoLimiar.Colunas),
        new(C + "MatriarcaDaGeada/MatriarcaDaGeada", FolhaMatriarcaDaGeada.L, FolhaMatriarcaDaGeada.A, FolhaMatriarcaDaGeada.Colunas),
        new(C + "HidraDeFuligem/HidraDeFuligem", FolhaHidraDeFuligem.L, FolhaHidraDeFuligem.A, FolhaHidraDeFuligem.Colunas),
        new(C + "FerreiroCego/FerreiroCego", FolhaFerreiroCego.L, FolhaFerreiroCego.A, FolhaFerreiroCego.Colunas),
        new(C + "RainhaMicelia/RainhaMicelia", FolhaRainhaMicelia.L, FolhaRainhaMicelia.A, FolhaRainhaMicelia.Colunas),
        new(C + "ArautoDaCicatriz/ArautoDaCicatriz", FolhaArautoDaCicatriz.L, FolhaArautoDaCicatriz.A, FolhaArautoDaCicatriz.Colunas),
        new(C + "EclipseVivo/EclipseVivo", FolhaEclipseVivo.L, FolhaEclipseVivo.A, FolhaEclipseVivo.Colunas),
        new(C + "ColossoPetrificado/ColossoPetrificado", FolhaColossoPetrificado.L, FolhaColossoPetrificado.A, FolhaColossoPetrificado.Colunas),
        new(C + "EngrenagemPrimeva/EngrenagemPrimeva", FolhaEngrenagemPrimeva.L, FolhaEngrenagemPrimeva.A, FolhaEngrenagemPrimeva.Colunas),
        new(C + "RainhaEspelho/RainhaEspelho", FolhaRainhaEspelho.L, FolhaRainhaEspelho.A, FolhaRainhaEspelho.Colunas),
        new(C + "SerpenteDeVidro/SerpenteDeVidro", FolhaSerpenteDeVidro.L, FolhaSerpenteDeVidro.A, FolhaSerpenteDeVidro.Colunas),
        new(C + "AlmiranteAfogado/AlmiranteAfogado", FolhaAlmiranteAfogado.L, FolhaAlmiranteAfogado.A, FolhaAlmiranteAfogado.Colunas),
        new(C + "ChagaBifronte/ChagaBifronte", FolhaChagaBifronte.L, FolhaChagaBifronte.A, FolhaChagaBifronte.Colunas),
    };

    protected struct Eco
    {
        public int Qual, T, Dur;
        public Vector2 Pos, Vel;
        public float Giro;   // um número fixo por eco, para os padrões não saírem sempre iguais
    }

    protected readonly List<Eco> ecos = new(4);
    protected virtual int DanoEco => 56;
    protected virtual float AlturaEco => 330f;   // altura do fantasma em pixels do mundo
    protected virtual Color CorEco => CorTema;

    protected void AbrirEco(int qual, Vector2 pos, int dur = 130)
    {
        if (ecos.Count >= 4) return;
        qual = ((qual % TotalEcos) + TotalEcos) % TotalEcos;
        ecos.Add(new Eco { Qual = qual, Pos = pos, Dur = dur, Giro = (qual * 0.731f + pos.X * 0.013f) % MathHelper.TwoPi });
        if (Main.dedServ) return;
        Vfx.Estouro(pos, CorEco, 120f, 16, false);
        Vfx.Choque(pos, CorEco, 420f, 24);
        SoundEngine.PlaySound(SoundID.Item8, pos);
    }

    protected void FecharEcos() => ecos.Clear();

    // chamar uma vez por tick no IA de quem usa ecos
    protected void AtualizarEcos(Player alvo)
    {
        for (int i = ecos.Count - 1; i >= 0; i--)
        {
            Eco e = ecos[i];
            e.T++;
            e.Pos += e.Vel;
            if (e.T >= 26) GolpeEco(ref e, alvo, e.T - 26);
            if (!Main.dedServ)
            {
                Lighting.AddLight(e.Pos, CorEco.R / 500f, CorEco.G / 500f, CorEco.B / 500f);
                if (e.T % 4 == 0) Vfx.Soltar(Vfx.PEstrela, e.Pos + Main.rand.NextVector2Circular(AlturaEco, AlturaEco) * 0.4f, new Vector2(0f, -0.8f), CorEco, 18f, 22, 0f, 0.95f, 0f, 0.06f);
            }
            if (e.T >= e.Dur)
            {
                if (!Main.dedServ) Vfx.Estouro(e.Pos, CorEco, 90f, 10, false);
                ecos.RemoveAt(i);
            }
            else ecos[i] = e;
        }
    }

    // t conta a partir do fim do "aparecer" do fantasma
    void GolpeEco(ref Eco e, Player alvo, int t)
    {
        int d = DanoEco;
        Vector2 p = e.Pos;
        Vector2 mira = alvo.Center + alvo.velocity * 10f;
        float r = R;
        const int Luz = ProjChefe.Brilho | ProjChefe.Atravessa;
        switch (e.Qual)
        {
            case EcoFerro:
                // a investida de sucata: o fantasma atravessa a tela na altura do jogador, estourando o chão por onde passa
                if (t == 0) { e.Vel = Vector2.Zero; Aviso(p, 1900f, p.X < alvo.Center.X ? 0f : MathHelper.Pi, 4); }
                if (t == 22) { e.Vel = new Vector2(p.X < alvo.Center.X ? 26f : -26f, 0f) * r; if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Roar, p); }
                if (t > 22 && t < 76)
                {
                    if (t % 5 == 0) Explosao(p, 96f, d);
                    if (t % 4 == 0) Atirar(p, new Vector2(-Math.Sign(e.Vel.X) * 3f, -7f - t % 3), d - 14, t % 8, ProjChefe.Gravidade | ProjChefe.Cor(4), 1.2f);
                }
                if (t == 76) e.Vel = Vector2.Zero;
                break;
            case EcoCoro:
                // as ondas do Coro e um leque de notas a cada compasso
                if (t == 0 || t == 30 || t == 60) Onda(p, 9.5f * r, 22, 3, d - 8);
                if (t >= 10 && t <= 80 && t % 14 == 0) Leque(p, mira, 5, 0.9f, 9f * r, d - 12, 24 + t / 14 % 7, Luz | ProjChefe.Cor(3), 1.2f);
                break;
            case EcoMae:
                // pérolas que param no ar e depois partem para o jogador
                if (t == 0 || t == 44) Anel(p, 14, 10f, d - 10, 48 + t % 5, Luz | ProjChefe.Para | ProjChefe.Gela | ProjChefe.Cor(2), e.Giro + t * 0.02f, 1.25f);
                break;
            case EcoMariposa:
                // espiral de chamas de vela
                if (t <= 84 && t % 5 == 0)
                    for (int k = 0; k < 2; k++)
                        Atirar(p, (e.Giro + t * 0.09f + k * MathHelper.Pi).ToRotationVector2() * 7.5f * r, d - 14, 66 + t / 5 % 6, Luz | ProjChefe.Queima | ProjChefe.Cor(4), 1.2f);
                break;
            case EcoEscaravelho:
                // pedras arremessadas em arco sobre o jogador
                if (t == 0 || t == 22 || t == 44 || t == 66)
                    for (int k = -2; k <= 2; k++)
                        Atirar(p, Arco(p, mira + new Vector2(k * 130f, 0f), 46f), d - 10, 88 + (k + 2), ProjChefe.Gravidade | ProjChefe.Atravessa | ProjChefe.Cor(1), 1.3f);
                break;
            case EcoSineiro:
                // o sino que vira a gravidade
                if (t == 0)
                {
                    Onda(p, 11f * r, 26, 2, d - 8);
                    if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item35, p);
                    for (int i = 0; i < Main.maxPlayers; i++)
                    {
                        Player pl = Main.player[i];
                        if (pl.active && !pl.dead && pl.Distance(p) < 1100f) EfeitosChefesPlayer.Inverter(pl, 110);
                    }
                }
                if (t == 20 || t == 50 || t == 80) Anel(p, 12, 7.5f * r, d - 12, 113 + t / 30 % 5, Luz | ProjChefe.Onda | ProjChefe.Cor(2), e.Giro + t, 1.2f);
                break;
            case EcoLanterneira:
                // chamas fantasmas que perseguem devagar
                if (t == 0 || t == 30 || t == 60)
                    for (int k = -1; k <= 1; k++)
                        Atirar(p, (mira - p).SafeNormalize(Vector2.UnitY).RotatedBy(k * 0.7f) * 6.5f * r, d - 10, 97 + (t / 30 + k + 1) % 7, Luz | ProjChefe.Teleguiado | ProjChefe.Cor(4), 1.3f);
                break;
            case EcoCavaleiro:
                // três cortes largos e espadas arremessadas entre eles
                if (t == 0 || t == 26 || t == 52)
                {
                    float ang = (mira - p).ToRotation();
                    Corte(p, 360f, ang, 5, t % 52 == 0 ? 1 : -1, -1, d + 6);
                    Leque(p, mira, 3, 0.5f, 13f * r, d - 8, 128 + t / 26 % 8, Luz | ProjChefe.Cor(5), 1.2f);
                }
                break;
            case EcoMatriarca:
                // rajadas de agulhas de gelo
                if (t <= 72 && t % 12 == 0) Leque(p, mira, 5, 0.55f, 14f * r, d - 10, 144 + t / 12 % 8, Luz | ProjChefe.Gela | ProjChefe.Cor(2), 1.15f);
                break;
            case EcoHidra:
                // os três sopros de uma vez: fogo, gelo e raio
                if (t == 0)
                {
                    float ang = (mira - p).ToRotation();
                    Laser(p, ang, 0.005f * r, 34, 4, 56, -1, 1900f, d + 4);
                    Laser(p, ang - 0.45f, 0.011f * r, 34, 2, 56, -1, 1900f, d + 4);
                    Laser(p, ang + 0.45f, -0.011f * r, 34, 5, 56, -1, 1900f, d + 4);
                }
                break;
            case EcoFerreiro:
                // metal derretido chovendo em arco
                if (t == 0 || t == 24 || t == 48 || t == 72)
                    for (int k = 0; k < 6; k++)
                        Atirar(p, new Vector2((k - 2.5f) * 2.6f + (mira.X - p.X) * 0.012f, -11f - k % 2 * 2f), d - 8, 185 + k, ProjChefe.Gravidade | ProjChefe.Metal | ProjChefe.Atravessa, 1.3f);
                break;
            case EcoMicelia:
                // nuvens de esporos que ficam no ar
                if (t == 0 || t == 30 || t == 60)
                    for (int k = 0; k < 7; k++)
                        Atirar(p, (e.Giro + k * 0.9f + t * 0.05f).ToRotationVector2() * (3.5f + k % 3), d - 16, 228 + k % 4, ProjChefe.Fumaca | ProjChefe.Praga | ProjChefe.Atravessa | ProjChefe.Cor(7), 1.5f);
                break;
            case EcoArauto:
                // a fenda que puxa e as penas que saem dela
                if (t == 0) Fenda(p, 760f, 110, 0.5f, 6, 0, -1, d);
                if (t == 24 || t == 48 || t == 72) Leque(p, mira, 7, 1.2f, 10f * r, d - 12, 241 + t / 24 % 9, Luz | ProjChefe.Cor(6), 1.2f);
                break;
            case EcoEclipse:
                // anéis de labaredas com brechas que giram
                if (t == 0 || t == 24 || t == 48)
                {
                    int k = t / 24;
                    for (int i = 0; i < 22; i++)
                    {
                        if ((i + k * 2) % 5 == 0) continue;
                        Atirar(p, (e.Giro + k * 0.2f + MathHelper.TwoPi * i / 22f).ToRotationVector2() * (6.5f + k) * r, d - 12, 192 + i % 8, Luz | ProjChefe.Queima, 1.3f);
                    }
                }
                break;
            case EcoColosso:
                // o céu desaba: pedras caindo em volta do jogador
                if (t % 9 == 0 && t <= 81)
                {
                    float x = alvo.Center.X + (float)Math.Sin(e.Giro + t * 1.7f) * 520f;
                    Atirar(new Vector2(x, alvo.Center.Y - 720f), new Vector2(0f, 9f * r), d - 6, 272 + t / 9 % 3, ProjChefe.Atravessa | ProjChefe.Acelera | ProjChefe.Cor(1), 1.7f);
                    if (t % 27 == 0) Tremor(5f);
                }
                break;
            case EcoEngrenagem:
                // engrenagens girando para todos os lados, em duas levas com o giro trocado
                if (t == 0 || t == 40) Anel(p, 10, 7f * r, d - 10, 288 + t / 40 * 4, Luz | ProjChefe.Gira | ProjChefe.Onda | ProjChefe.Cor(4), e.Giro + t, 1.35f);
                break;
            case EcoEspelho:
                // estilhaços, e o reflexo deles vindo do outro lado do jogador
                if (t == 0 || t == 36)
                {
                    Leque(p, mira, 9, 1.1f, 10.5f * r, d - 10, 320 + t / 36 * 3, Luz | ProjChefe.Cor(2), 1.2f);
                    Vector2 espelho = alvo.Center * 2f - p;
                    Leque(espelho, mira, 9, 1.1f, 10.5f * r, d - 10, 324 + t / 36 * 2, Luz | ProjChefe.Cor(3), 1.2f);
                    if (!Main.dedServ) Vfx.Estouro(espelho, new Color(200, 240, 255), 90f, 10, false);
                }
                break;
            case EcoSerpente:
                // o feixe da lente varrendo o céu
                if (t == 0)
                {
                    float ang = (mira - p).ToRotation();
                    int lado = e.Giro > MathHelper.Pi ? 1 : -1;
                    Laser(p, ang - lado * 0.7f, lado * 0.02f * r, 36, 2, 80, -1, 2100f, d + 6);
                }
                break;
            case EcoAlmirante:
                // bordada de canhões e a âncora
                if (t == 0 || t == 22 || t == 44)
                    for (int k = -1; k <= 1; k++)
                        Atirar(p, Arco(p, mira + new Vector2(k * 190f, 0f), 50f), d - 4, 353, ProjChefe.Gravidade | ProjChefe.Atravessa | ProjChefe.Cor(7), 1.5f);
                if (t == 60) Atirar(new Vector2(alvo.Center.X, alvo.Center.Y - 700f), new Vector2(0f, 12f), d + 4, 352, ProjChefe.Atravessa | ProjChefe.Ancora | ProjChefe.Acelera | ProjChefe.Cor(7), 1.9f);
                break;
            case EcoChaga:
                // as duas bocas cospem para os dois lados
                if (t <= 75 && t % 15 == 0)
                {
                    Leque(p, mira, 3, 0.4f, 11f * r, d - 10, 216 + t / 15 % 4, Luz | ProjChefe.Praga | ProjChefe.Cor(7), 1.3f);
                    Leque(p, p * 2f - mira, 3, 0.4f, 11f * r, d - 10, 220 + t / 15 % 4, Luz | ProjChefe.Cor(6), 1.3f);
                }
                break;
        }
    }

    protected void DesenharEcos(SpriteBatch sb, Vector2 screenPos)
    {
        for (int i = 0; i < ecos.Count; i++)
        {
            Eco e = ecos[i];
            EcoDef d = Defs[e.Qual];
            Texture2D t;
            try { t = ModContent.Request<Texture2D>(d.Caminho, AssetRequestMode.ImmediateLoad).Value; }
            catch (Exception) { continue; }
            int q = e.T / 6 % d.N;
            Rectangle fr = new(q % d.Col * d.L, q / d.Col * d.A, d.L, d.A);
            float a = Math.Min(1f, e.T / 26f) * Math.Min(1f, (e.Dur - e.T) / 18f);
            float esc = AlturaEco / d.A * (0.9f + 0.1f * a);
            Vector2 pos = e.Pos - screenPos;
            bool esquerda = e.Vel.X != 0f ? e.Vel.X < 0f : Main.LocalPlayer.Center.X < e.Pos.X;
            SpriteEffects fx = esquerda ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origem = new(d.L / 2f, d.A / 2f);
            Color halo = CorEco * (0.28f * a);
            for (int k = 0; k < 4; k++)
                sb.Draw(t, pos + (k * MathHelper.PiOver2 + e.T * 0.05f).ToRotationVector2() * 6f, fr, halo, 0f, origem, esc, fx, 0f);
            sb.Draw(t, pos, fr, Color.Lerp(CorEco, Color.White, 0.55f) * (0.7f * a), 0f, origem, esc, fx, 0f);
        }
    }

    // sorteio de eco a partir de um número que o servidor sincroniza (Aux), para todos verem o mesmo fantasma
    protected static int EcoDe(float semente, int[] lista, int qual = 0)
    {
        int s = (int)Math.Abs(semente * 977f) + qual * 7;
        return lista[s % lista.Length];
    }
}
