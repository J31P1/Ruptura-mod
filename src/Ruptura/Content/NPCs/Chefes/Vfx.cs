using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Content.NPCs.Chefes;

// Efeitos visuais comuns dos chefes: brilhos macios, feixes, anéis, faíscas, fumaça, chamas e clarão de tela.
// No Bunny Loader o BlendState do SpriteBatch não muda nada, então a soma de luz usa o truque do alfa pré-multiplicado:
// uma tinta com alfa 0 soma a cor ao que já está na tela. As texturas da pasta Vfx são brancas com alfa igual ao brilho.
public static class Vfx
{
    const string Pasta = "Ruptura/Content/NPCs/Chefes/Vfx/";
    static Texture2D T(string n) => ModContent.Request<Texture2D>(Pasta + n, AssetRequestMode.ImmediateLoad).Value;
    public static Texture2D BrilhoT => T("Brilho");
    public static Texture2D FeixeT => T("Feixe");
    public static Texture2D EstrelaT => T("Estrela");
    public static Texture2D AnelT => T("Anel");
    public static Texture2D AnelFinoT => T("AnelFino");
    public static Texture2D FumacaT => T("Fumaca");
    public static Texture2D FaiscaT => T("Faisca");
    public static Texture2D ChamaT => T("Chama");
    public static Texture2D ConeT => T("Cone");
    public static Texture2D LosangoT => T("Losango");

    public static readonly Color Fogo = new(255, 140, 50), Brasa = new(255, 90, 30), Gelo = new(140, 225, 255), Raio = new(255, 240, 140),
        Fuligem = new(150, 90, 200), Sangue = new(255, 60, 70), Latao = new(255, 200, 100), Agua = new(90, 200, 255), Ambar = new(255, 180, 60);

    public static Color Soma(Color c, float k = 1f) =>
        new Color((int)Math.Clamp(c.R * k, 0f, 255f), (int)Math.Clamp(c.G * k, 0f, 255f), (int)Math.Clamp(c.B * k, 0f, 255f), 0);

    // ---- escala dos efeitos dos itens (0.7.2): dentro de um escopo, tudo o que é desenhado ou solto fica Mult vezes maior.
    // Os chefes desenham sempre com Mult = 1; os itens abrem o escopo no AI/PreDraw dos projéteis deles (ver Regua.Abrir).
    // As partículas guardam o tamanho na hora em que nascem, então o escopo vale para elas mesmo depois que fecha.
    public static float Mult = 1f;
    static float VelMult => Mult <= 1f ? 1f : MathF.Sqrt(Mult);

    // ---- desenho direto (dentro de um PreDraw)
    public static void Glow(Vector2 mundo, Color c, float raio, float k = 1f)
    {
        Texture2D t = BrilhoT;
        Main.spriteBatch.Draw(t, mundo - Main.screenPosition, null, Soma(c, k), 0f, t.Size() / 2f, raio * Mult * 2f / t.Width, SpriteEffects.None, 0f);
    }

    public static void Tex(Texture2D t, Vector2 mundo, Color c, float largura, float altura, float rot = 0f, float k = 1f) =>
        TexR(t, mundo, c, largura * Mult, altura * Mult, rot, k);

    static void TexR(Texture2D t, Vector2 mundo, Color c, float largura, float altura, float rot, float k)
    {
        Main.spriteBatch.Draw(t, mundo - Main.screenPosition, null, Soma(c, k), rot, t.Size() / 2f,
            new Vector2(largura / t.Width, altura / t.Height), SpriteEffects.None, 0f);
    }

    public static void Estrela(Vector2 mundo, Color c, float raio, float rot = 0f, float k = 1f) => Tex(EstrelaT, mundo, c, raio * 2f, raio * 2f, rot, k);

    // anel com o raio exato pedido (a faixa do AnelFino fica a 90% da meia largura da textura)
    public static void Anel(Vector2 mundo, Color c, float raio, float k = 1f, bool fino = true)
    {
        float lado = raio * 2f / (fino ? 0.9f : 0.82f);
        Tex(fino ? AnelFinoT : AnelT, mundo, c, lado, lado, 0f, k);
    }

    // feixe macio de a até b, com largura em pixels
    public static void Feixe(Vector2 a, Vector2 b, Color c, float largura, float k = 1f) => FeixeR(a, b, c, largura * Mult, k);

    static void FeixeR(Vector2 a, Vector2 b, Color c, float largura, float k)
    {
        Texture2D t = FeixeT;
        Vector2 d = b - a;
        Main.spriteBatch.Draw(t, a - Main.screenPosition, null, Soma(c, k), d.ToRotation(), new Vector2(0f, t.Height / 2f),
            new Vector2(d.Length() / t.Width, largura / t.Height), SpriteEffects.None, 0f);
    }

    // cone de sopro saindo de um ponto
    public static void Cone(Vector2 de, float ang, Color c, float comp, float largura, float k = 1f)
    {
        Texture2D t = ConeT;
        Main.spriteBatch.Draw(t, de - Main.screenPosition, null, Soma(c, k), ang, new Vector2(0f, t.Height / 2f),
            new Vector2(comp * Mult / t.Width, largura * Mult / t.Height), SpriteEffects.None, 0f);
    }

    // raio em zigue-zague macio
    public static void Relampago(Vector2 a, Vector2 b, Color c, float largura, int semente, int passos = 12, float k = 1f)
    {
        var rng = new Random(semente);
        Vector2 d = b - a;
        Vector2 n = new Vector2(-d.Y, d.X).SafeNormalize(Vector2.Zero);
        float amp = Math.Min(60f * Mult, d.Length() * 0.06f * Math.Max(1f, VelMult));
        Vector2 ant = a;
        for (int i = 1; i <= passos; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)passos);
            if (i < passos) p += n * (float)(rng.NextDouble() * 2 - 1) * amp;
            FeixeR(ant, p, c, largura * Mult, k);
            ant = p;
        }
    }

    // ---- partículas (só no cliente)
    public const int PGlow = 0, PFaisca = 1, PAnel = 2, PFumaca = 3, PEstrela = 4, PChama = 5, PAnelFino = 6, PFumacaEscura = 7;

    public static bool Perto(Vector2 p, float margem = 1500f) =>
        !Main.dedServ && Math.Abs(p.X - Main.LocalPlayer.Center.X) < margem && Math.Abs(p.Y - Main.LocalPlayer.Center.Y) < margem;

    // tam = largura em pixels do mundo; cresce = pixels a mais por tick
    public static void Soltar(int tipo, Vector2 pos, Vector2 vel, Color cor, float tam, int vida, float cresce = 0f, float arrasto = 0.95f,
        float grav = 0f, float giro = 0f)
    {
        float v = VelMult;
        SoltarR(tipo, pos, vel * v, cor, tam * Mult, vida, cresce * Mult, arrasto, grav * v, giro);
    }

    static void SoltarR(int tipo, Vector2 pos, Vector2 vel, Color cor, float tam, int vida, float cresce = 0f, float arrasto = 0.95f,
        float grav = 0f, float giro = 0f)
    {
        if (!Perto(pos)) return;
        VfxSistema.Nova(new VfxSistema.Part
        {
            tipo = (byte)tipo, pos = pos, vel = vel, cor = cor, tam = tam, vida = 0, max = Math.Max(2, vida), cresce = cresce,
            arrasto = arrasto, grav = grav, giro = giro, rot = tipo == PFaisca || tipo == PChama ? vel.ToRotation() : Main.rand.NextFloat(MathHelper.TwoPi),
        });
    }

    // estouro pronto: clarão macio, anel que abre, faíscas e um pouco de fumaça
    public static void Estouro(Vector2 c, Color cor, float raio, int faiscas = 14, bool fumaca = true)
    {
        if (!Perto(c)) return;
        raio *= Mult;
        SoltarR(PGlow, c, Vector2.Zero, cor, raio * 2.6f, 14, -raio * 0.05f);
        SoltarR(PGlow, c, Vector2.Zero, Color.White, raio * 1.1f, 8);
        SoltarR(PAnelFino, c, Vector2.Zero, cor, raio * 0.5f, 22, raio * 0.11f);
        SoltarR(PEstrela, c, Vector2.Zero, Color.Lerp(cor, Color.White, 0.5f), raio * 1.6f, 10, 0f, 1f, 0f, 0.05f);
        for (int i = 0; i < faiscas; i++)
        {
            Vector2 v = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(0.03f, 0.1f) * raio;
            SoltarR(PFaisca, c + v * 2f, v, Color.Lerp(cor, Color.White, Main.rand.NextFloat(0.5f)), Main.rand.NextFloat(0.25f, 0.5f) * raio, Main.rand.Next(14, 26), 0f, 0.92f);
        }
        if (fumaca)
            for (int i = 0; i < 5; i++)
                SoltarR(PFumaca, c + Main.rand.NextVector2Circular(raio, raio) * 0.4f, Main.rand.NextVector2Circular(2f, 2f) * VelMult + new Vector2(0, -1f),
                    cor * 0.35f, raio * Main.rand.NextFloat(0.6f, 1f), Main.rand.Next(30, 50), 1.5f * Mult, 0.96f);
    }

    // onda de choque: um ou mais anéis que abrem até o raio pedido
    public static void Choque(Vector2 c, Color cor, float raio, int vida = 26, int aneis = 1)
    {
        raio *= Mult;
        if (!Perto(c, raio + 1500f)) return;
        for (int i = 0; i < aneis; i++)
            SoltarR(i == 0 ? PAnel : PAnelFino, c, Vector2.Zero, cor, 40f * Mult, vida + i * 8, raio * 2f / (vida + i * 8));
    }

    // uma partícula de carga que converge para o ponto (chamar todo tick durante o aviso)
    public static void Carga(Vector2 c, Color cor, float raio, int n = 2)
    {
        if (!Perto(c)) return;
        raio *= Mult;
        for (int i = 0; i < n; i++)
        {
            Vector2 o = Main.rand.NextVector2CircularEdge(1f, 1f) * raio * Main.rand.NextFloat(0.6f, 1f);
            int vida = Main.rand.Next(12, 20);
            SoltarR(PFaisca, c + o, -o / vida, Color.Lerp(cor, Color.White, 0.3f), raio * 0.22f, vida, 0f, 1f);
        }
        if (Main.rand.NextBool(3)) SoltarR(PGlow, c, Vector2.Zero, cor, raio * 0.9f, 8);
    }

    // labareda: chamas que sobem (usar para fogo no chão, bocas acesas, rastros)
    public static void Labareda(Vector2 p, Vector2 vel, Color cor, float tam, int n = 1)
    {
        if (!Perto(p)) return;
        tam *= Mult;
        float vm = VelMult;
        for (int i = 0; i < n; i++)
        {
            Vector2 v = (vel + Main.rand.NextVector2Circular(1.2f, 1.2f)) * vm;
            SoltarR(PChama, p + Main.rand.NextVector2Circular(tam, tam) * 0.2f, v, Color.Lerp(cor, new Color(255, 230, 150), Main.rand.NextFloat(0.5f)),
                tam * Main.rand.NextFloat(0.7f, 1.2f), Main.rand.Next(12, 22), -tam * 0.02f, 0.94f, -0.05f * vm);
        }
    }

    public static void Clarao(Color cor, float forca) => VfxSistema.Clarear(cor, forca);

    // ---- depuração (comando /ruptura caixas): mostra caixas de acerto e de onde cada tiro saiu
    public static bool Depurar;
    public static void Marca(Vector2 p) { if (Depurar && !Main.dedServ) VfxSistema.Marcar(p); }
}

public class VfxSistema : ModSystem
{
    public struct Part
    {
        public Vector2 pos, vel;
        public Color cor;
        public float tam, cresce, rot, giro, arrasto, grav;
        public int vida, max;
        public byte tipo;
    }

    const int Max = 1400;
    static readonly Part[] partes = new Part[Max];
    static int proxima, vivas, camada = -1;
    static Color corClarao;
    static float clarao;
    static readonly Vector2[] marcas = new Vector2[48];
    static readonly int[] marcaVida = new int[48];
    static int proximaMarca;

    public static void Nova(Part p)
    {
        partes[proxima] = p;
        proxima = (proxima + 1) % Max;
    }

    public static void Clarear(Color cor, float forca)
    {
        if (Main.dedServ) return;
        if (forca >= clarao) corClarao = cor;
        clarao = Math.Min(0.85f, Math.Max(clarao, forca));
    }

    // pedaços "apagados" do mundo (Tecelã Sem Rosto): retângulos de vazio com a borda costurada, por cima de tudo
    struct Apagado { public Rectangle r; public int vida, max; }
    static readonly Apagado[] apagados = new Apagado[8];

    public static void Apagar(Rectangle mundo, int vida)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < apagados.Length; i++)
            if (apagados[i].max <= 0) { apagados[i] = new Apagado { r = mundo, vida = 0, max = Math.Max(4, vida) }; return; }
    }

    public static void Marcar(Vector2 p)
    {
        marcas[proximaMarca] = p;
        marcaVida[proximaMarca] = 45;
        proximaMarca = (proximaMarca + 1) % marcas.Length;
    }

    public override void OnWorldUnload()
    {
        for (int i = 0; i < Max; i++) partes[i].max = 0;
        for (int i = 0; i < apagados.Length; i++) apagados[i].max = 0;
        clarao = 0f;
        camada = -1;
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        vivas = 0;
        for (int i = 0; i < Max; i++)
        {
            ref Part p = ref partes[i];
            if (p.max <= 0) continue;
            if (++p.vida >= p.max) { p.max = 0; continue; }
            vivas++;
            p.pos += p.vel;
            p.vel *= p.arrasto;
            p.vel.Y += p.grav;
            p.tam = Math.Max(0f, p.tam + p.cresce);
            if (p.tipo == Vfx.PFaisca || p.tipo == Vfx.PChama) { if (p.vel.LengthSquared() > 0.01f) p.rot = p.vel.ToRotation(); }
            else p.rot += p.giro;
        }
        clarao *= 0.88f;
        if (clarao < 0.01f) clarao = 0f;
        for (int i = 0; i < marcaVida.Length; i++) if (marcaVida[i] > 0) marcaVida[i]--;

        // a camada é um projétil sem dano preso ao jogador: o PreDraw dele desenha tudo por cima dos chefes.
        // Usa o ProjAviso no modo camada (ai[0] = ai[1] = -1) para não criar um tipo de projétil novo:
        // um tipo novo quebrou o carregamento no celular na 0.5.2.
        bool temApagado = false;
        for (int i = 0; i < apagados.Length; i++)
        {
            if (apagados[i].max <= 0) continue;
            if (++apagados[i].vida >= apagados[i].max) apagados[i].max = 0;
            else temApagado = true;
        }
        bool precisa = vivas > 0 || clarao > 0f || temApagado || Vfx.Depurar || global::Ruptura.Content.JogoBase.AnimJogoBase.TemMorte || global::Ruptura.Content.Eventos.EventosClima.TemRaio;
        if (!precisa || Main.gameMenu) return;
        int tipo = ModContent.ProjectileType<ProjAviso>();
        if (camada < 0 || camada >= Main.maxProjectiles || !Main.projectile[camada].active || Main.projectile[camada].type != tipo
            || Main.projectile[camada].owner != Main.myPlayer || !ProjAviso.EhCamada(Main.projectile[camada]))
        {
            Player eu = Main.LocalPlayer;
            if (eu.IsNull || !eu.active) return;
            camada = Projectile.NewProjectile(eu.GetSource_FromThis(), eu.Center, Vector2.Zero, tipo, 0, 0f, Main.myPlayer, -1f, -1f, 0f);
            if (camada >= 0 && camada < Main.maxProjectiles) Main.projectile[camada].timeLeft = 10;
        }
        else
            Main.projectile[camada].timeLeft = 10;
    }

    static float Curva(int tipo, float f) => tipo switch
    {
        Vfx.PAnel or Vfx.PAnelFino => (1f - f) * (1f - f),
        Vfx.PFumaca or Vfx.PFumacaEscura => Math.Min(1f, f * 6f) * (1f - f),
        _ => Math.Min(1f, f * 8f) * (float)Math.Pow(1f - f, 1.3f),
    };

    public static void Desenhar()
    {
        SpriteBatch sb = Main.spriteBatch;
        Vector2 tela = Main.screenPosition;
        // 0.8.0n: as mortes novas dos chefes do jogo base, por baixo das partículas
        try { global::Ruptura.Content.JogoBase.AnimJogoBase.DesenharMortes(sb, tela); } catch (Exception) { }
        try { global::Ruptura.Content.Eventos.EventosClima.DesenharRaios(sb, tela); } catch (Exception) { }
        for (int i = 0; i < apagados.Length; i++)
        {
            Apagado ap = apagados[i];
            if (ap.max <= 0) continue;
            float f = Math.Min(1f, Math.Min(ap.vida / 14f, (ap.max - ap.vida) / 14f));
            // abre do meio para as bordas, como um rasgo, e fecha costurando de volta
            Rectangle r = ap.r;
            int w = (int)(r.Width * f), h = (int)(r.Height * (0.3f + 0.7f * f));
            Rectangle d = new(r.Center.X - w / 2 - (int)tela.X, r.Center.Y - h / 2 - (int)tela.Y, w, h);
            sb.Draw(ArteChefe.Pixel, d, new Rectangle(0, 0, 1, 1), new Color(6, 4, 12) * Math.Min(1f, f * 1.4f));
            Color fio = new Color(255, 215, 90) * f;
            Vector2 a = new Vector2(d.Left, d.Top) + tela, b = new Vector2(d.Right, d.Top) + tela, c2 = new Vector2(d.Right, d.Bottom) + tela, e = new Vector2(d.Left, d.Bottom) + tela;
            ArteChefe.Linha(a, b, fio, 2f); ArteChefe.Linha(b, c2, fio, 2f); ArteChefe.Linha(c2, e, fio, 2f); ArteChefe.Linha(e, a, fio, 2f);
            for (int x = 12; x < d.Width - 6; x += 26)
            {
                ArteChefe.Linha(a + new Vector2(x - 5, -6), a + new Vector2(x + 5, 6), fio, 2f);
                ArteChefe.Linha(e + new Vector2(x - 5, -6), e + new Vector2(x + 5, 6), fio, 2f);
            }
            for (int y = 12; y < d.Height - 6; y += 26)
            {
                ArteChefe.Linha(a + new Vector2(-6, y - 5), a + new Vector2(6, y + 5), fio, 2f);
                ArteChefe.Linha(b + new Vector2(-6, y - 5), b + new Vector2(6, y + 5), fio, 2f);
            }
        }
        // fumaça escura primeiro (mistura normal), luz depois (soma)
        for (int passo = 0; passo < 2; passo++)
        {
            for (int i = 0; i < Max; i++)
            {
                ref Part p = ref partes[i];
                if (p.max <= 0) continue;
                bool escura = p.tipo == Vfx.PFumacaEscura;
                if (escura != (passo == 0)) continue;
                float a = Curva(p.tipo, p.vida / (float)p.max);
                if (a <= 0.01f || p.tam <= 0.5f) continue;
                Vector2 s = p.pos - tela;
                if (s.X < -p.tam || s.Y < -p.tam || s.X > Main.screenWidth + p.tam || s.Y > Main.screenHeight + p.tam) continue;
                Texture2D t;
                Vector2 esc;
                switch (p.tipo)
                {
                    case Vfx.PFaisca: t = Vfx.FaiscaT; esc = new Vector2(p.tam / t.Width, Math.Max(3f, p.tam * 0.16f) / t.Height); break;
                    case Vfx.PAnel: t = Vfx.AnelT; esc = new Vector2(p.tam / t.Width); break;
                    case Vfx.PAnelFino: t = Vfx.AnelFinoT; esc = new Vector2(p.tam / t.Width); break;
                    case Vfx.PFumaca: case Vfx.PFumacaEscura: t = Vfx.FumacaT; esc = new Vector2(p.tam / t.Width); break;
                    case Vfx.PEstrela: t = Vfx.EstrelaT; esc = new Vector2(p.tam / t.Width); break;
                    case Vfx.PChama: t = Vfx.ChamaT; esc = new Vector2(p.tam * 1.3f / t.Width, p.tam / t.Height); break;
                    default: t = Vfx.BrilhoT; esc = new Vector2(p.tam / t.Width); break;
                }
                Color c = escura ? p.cor * a : Vfx.Soma(p.cor, a);
                sb.Draw(t, s, null, c, p.rot, t.Size() / 2f, esc, SpriteEffects.None, 0f);
            }
        }
        if (clarao > 0f)
            sb.Draw(ArteChefe.Pixel, new Rectangle(-50, -50, Main.screenWidth + 100, Main.screenHeight + 100), new Rectangle(0, 0, 1, 1), Vfx.Soma(corClarao, clarao));
        if (Vfx.Depurar) Depuracao();
    }

    static void Moldura(Rectangle r, Color c)
    {
        Vector2 a = new(r.Left, r.Top), b = new(r.Right, r.Top), d = new(r.Right, r.Bottom), e = new(r.Left, r.Bottom);
        ArteChefe.Linha(a, b, c, 2f); ArteChefe.Linha(b, d, c, 2f); ArteChefe.Linha(d, e, c, 2f); ArteChefe.Linha(e, a, c, 2f);
    }

    static void Depuracao()
    {
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC n = Main.npc[i];
            if (!n.active || n.ModNPC == null) continue;
            Moldura(n.Hitbox, n.dontTakeDamage ? Color.Gray : n.damage > 0 ? Color.Red : Color.Lime);
            if (n.ModNPC is ChefeBase cb) cb.DesenharDepuracao();
        }
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile p = Main.projectile[i];
            if (p.active && p.hostile && p.ModProjectile != null) Moldura(p.Hitbox, Color.Yellow * 0.7f);
        }
        for (int i = 0; i < marcas.Length; i++)
        {
            if (marcaVida[i] <= 0) continue;
            Vector2 m = marcas[i];
            ArteChefe.Linha(m - new Vector2(10, 0), m + new Vector2(10, 0), Color.Cyan, 2f);
            ArteChefe.Linha(m - new Vector2(0, 10), m + new Vector2(0, 10), Color.Cyan, 2f);
        }
    }
}

