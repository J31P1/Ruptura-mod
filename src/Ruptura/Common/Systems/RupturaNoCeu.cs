using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Systems;

// A ruptura do céu. Depois da Parede de Carne, um rasgo animado aparece no alto do céu: o mesmo em todos os
// biomas (do jogo e do mod) e em todos os fundos de chefe. Fica preso ao topo da tela, como o sol e a lua.
// Os fundos que já têm uma ruptura pintada (Cicatriz, Arauto, Chuva de Estilhaços, Estrela Devoradora) não
// recebem esta: ganham só os quadros animados por cima da pintura (ver Animar e SobreFundoDoArauto).
// As imagens saem de tools/ruptura_ceu.py.
[Autoload(Side = ModSide.Client)]
public class RupturaNoCeu : ModSystem
{
    public const int Quadros = 24, Colunas = 6;
    public const int QL = 249, QA = 113;            // quadro da ruptura
    public const int ArautoX = 90, ArautoY = 0;     // onde esse quadro fica dentro do fundo do Arauto (344x192)
    public const int HaloMargem = 14;
    public const float Ritmo = 9f;                  // quadros por segundo

    const string Pasta = "Ruptura/Content/Biomas/Fundos/";

    static float abertura = -1f;   // -1: ainda não olhei o mundo; 0: fechada; 1: aberta
    static float clarao;
    static bool desenhou;

    public static bool Aberta => abertura > 0f;

    public override void Load() => On_Main.DrawSurfaceBG += AntesDoFundo;

    public override void OnWorldLoad() { abertura = -1f; clarao = 0f; }

    public override void OnWorldUnload() => abertura = -1f;

    public override void PostUpdateEverything()
    {
        if (Main.gameMenu)
        {
            abertura = -1f;   // no menu: o próximo mundo é olhado de novo, sem cerimônia
            return;
        }
        if (abertura < 0f)
        {
            // primeira olhada: mundo que já está no modo difícil entra com a ruptura aberta, sem cerimônia
            abertura = Main.hardMode ? 1f : 0f;
            return;
        }
        if (!Main.hardMode)
        {
            abertura = 0f;
            return;
        }
        if (abertura < 1f)
        {
            if (abertura == 0f)
            {
                // a Parede de Carne acabou de cair: o céu racha
                clarao = 1f;
                SoundEngine.PlaySound(SoundID.Shatter, Main.LocalPlayer.Center);
                TremorTela.Somar(9f);
            }
            abertura = Math.Min(1f, abertura + 1f / 300f);
        }
        clarao *= 0.975f;
    }

    public override void PostDrawTiles() => desenhou = false;

    // No céu do jogo a ruptura entra antes das montanhas e das nuvens, que passam na frente dela.
    // Se desenhar antes der erro neste aparelho, passa a desenhar depois (por cima das montanhas, mas aparece).
    static bool depois;

    static void AntesDoFundo(On_Main.orig_DrawSurfaceBG orig, Main self)
    {
        if (Main.gameMenu) abertura = -1f;   // o fundo do menu também passa aqui
        bool vez = !desenhou && !Main.gameMenu && abertura > 0f;
        if (vez && !depois)
        {
            desenhou = true;
            try { NoCeu(Main.spriteBatch, 1f); }
            catch (Exception) { depois = true; desenhou = false; }
        }
        orig(self);
        if (vez && depois && !desenhou)
        {
            desenhou = true;
            try { NoCeu(Main.spriteBatch, 1f); }
            catch (Exception) { }
        }
    }

    static Texture2D T(string caminho) => ModContent.Request<Texture2D>(caminho, AssetRequestMode.ImmediateLoad).Value;

    static float Suave(float x) => x * x * (3f - 2f * x);

    public static Rectangle Quadro(int i, int ql, int qa) => new((i % Colunas) * ql, (i / Colunas) * qa, ql, qa);

    // A ruptura presa ao topo da tela. "a" é a opacidade de quem chama (um fundo de bioma ou de chefe aparecendo).
    public static void NoCeu(SpriteBatch sb, float a)
    {
        if (abertura <= 0f || a <= 0.01f)
            return;
        float ab = Suave(abertura);
        float s = Math.Min(Main.screenWidth / 344f, Main.screenHeight / 192f) * 0.56f * (0.82f + 0.18f * ab);
        Vector2 topo = new(Main.screenWidth * 0.6f, -s);
        Fenda(sb, topo, new Vector2(QL / 2f, 0f), s, Math.Min(1f, a) * ab, clarao);
    }

    // A mesma ruptura por cima da que está pintada no fundo do Arauto (de onde ela foi tirada): c e s são o
    // centro e a escala com que o fundo de 344x192 foi desenhado.
    public static void SobreFundoDoArauto(SpriteBatch sb, Vector2 c, float s, float a)
        => Fenda(sb, c, new Vector2(172f - ArautoX, 96f - ArautoY), s, Math.Min(1f, a), 0f);

    static void Fenda(SpriteBatch sb, Vector2 pos, Vector2 origem, float s, float a, float flash)
    {
        Texture2D folha = T(Pasta + "RupturaCeu"), halo = T(Pasta + "RupturaCeuHalo");
        float relogio = Main.GlobalTimeWrappedHourly;
        float pulso = 0.5f + 0.5f * MathF.Sin(relogio * 1.7f);
        Vector2 oh = origem + new Vector2(HaloMargem, 0f);
        Color brilho = new Color(255, 255, 255, 0) * (a * (0.5f + 0.3f * pulso));
        sb.Draw(halo, pos, null, brilho, 0f, oh, s, SpriteEffects.None, 0f);
        if (flash > 0.02f)
        {
            // o clarão de quando ela abre
            Color forte = new Color(255, 235, 255, 0) * Math.Min(1f, flash * 1.4f);
            sb.Draw(halo, pos, null, forte, 0f, oh, s * (1f + 0.5f * flash), SpriteEffects.None, 0f);
            sb.Draw(halo, pos, null, forte, 0f, oh, s, SpriteEffects.None, 0f);
        }
        float tempo = relogio * Ritmo;
        int q = (int)tempo % Quadros;
        float f = tempo - MathF.Floor(tempo);
        sb.Draw(folha, pos, Quadro(q, QL, QA), Color.White * a, 0f, origem, s, SpriteEffects.None, 0f);
        sb.Draw(folha, pos, Quadro((q + 1) % Quadros, QL, QA), Color.White * (a * f), 0f, origem, s, SpriteEffects.None, 0f);
    }

    // Quadros animados por cima de um fundo de 344x192 desenhado com centro c e escala s. (ox, oy) é o canto do
    // quadro dentro do fundo. Um quadro entra por cima do outro aos poucos, para não dar tranco.
    public static void Animar(SpriteBatch sb, string caminho, int ql, int qa, int ox, int oy, Vector2 c, float s, float a, float ritmo = Ritmo)
    {
        if (a <= 0.01f)
            return;
        Texture2D folha = T(caminho);
        float tempo = Main.GlobalTimeWrappedHourly * ritmo;
        int q = (int)tempo % Quadros;
        float f = tempo - MathF.Floor(tempo);
        Vector2 o = new(172f - ox, 96f - oy);
        a = Math.Min(1f, a);
        sb.Draw(folha, c, Quadro(q, ql, qa), Color.White * a, 0f, o, s, SpriteEffects.None, 0f);
        sb.Draw(folha, c, Quadro((q + 1) % Quadros, ql, qa), Color.White * (a * f), 0f, o, s, SpriteEffects.None, 0f);
    }

    // Os raios da Chuva de Estilhaços piscando por cima da pintura: as duas metades do céu relampejam cada uma no seu tempo.
    public static void Raios(SpriteBatch sb, Vector2 c, float s, float a)
    {
        if (a <= 0.01f)
            return;
        Texture2D raios = T(Pasta + "EventoChuvaEstilhacos_Raios");
        float t = Main.GlobalTimeWrappedHourly;
        for (int lado = 0; lado < 2; lado++)
        {
            float n = MathF.Sin(t * (7.3f + lado * 2.1f)) * MathF.Sin(t * (3.1f + lado) + 1f + lado * 2f) * MathF.Sin(t * 13.7f + lado);
            float forca = 0.1f + 0.18f * (0.5f + 0.5f * MathF.Sin(t * 2f + lado * 3f)) + (n > 0.4f ? (n - 0.4f) * 1.7f : 0f);
            Rectangle src = new(lado * 172, 0, 172, 192);
            sb.Draw(raios, c, src, new Color(255, 255, 255, 0) * (Math.Min(1f, forca) * Math.Min(1f, a)), 0f,
                new Vector2(172f - lado * 172f, 96f), s, SpriteEffects.None, 0f);
        }
    }

#if RUPTURA_TESTE
    public static string Diagnostico() => "abertura " + abertura.ToString("0.00") + (depois ? ", desenhando depois do fundo" : ", desenhando antes do fundo");
#endif
}
