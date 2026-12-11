using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace Ruptura.Content.Gerados;

// O servo de cada origem é o lacaio do próprio chefe (ou um bicho do bioma), em tamanho de jogador: quem invoca com um
// cajado da Hidra chama uma cria da Hidra, e assim por diante. As folhas têm 18 quadros: 9 andando e 9 atacando.
public static class Lacaios
{
    const string Chefes = "Ruptura/Content/NPCs/Chefes/", Inimigos = "Ruptura/Content/Biomas/Inimigos/";
    static string C(string n) => Chefes + n + "/" + n + "Lacaio";

    // mesma ordem do enum Origem
    static readonly string[] caminho =
    {
        Inimigos + "RastejadorEngrenagem", C("CoroDeQuartzo"), C("MaeDasMares"), Inimigos + "MoscaFerrugem", Inimigos + "MorcegoVidro",
        C("SineiroAfogado"), C("MariposaDaVelaMorta"), C("EscaravelhoDasAreias"), "Ruptura/Content/Gerados/Lacaios/OlhoDaLua",
        C("CavaleiroDoLimiar"), C("Lanterneira"), C("Lanterneira"), C("SineiroAfogado"), C("MatriarcaDaGeada"), C("LeviataDeCordas"),
        C("HidraDeFuligem"), C("FerreiroCego"), Inimigos + "AveEstelar", Inimigos + "DiabreteFornalha", C("RainhaEspelho"),
        C("CarcereiroDoVeu"), C("RainhaMicelia"), C("ArautoDaCicatriz"), C("EclipseVivo"), C("ColossoPetrificado"),
        Inimigos + "VespaAmbar", C("ChagaBifronte"), C("SerpenteDeVidro"), C("AlmiranteAfogado"), C("EngrenagemPrimeva"),
        C("Fiandeiros"), Inimigos + "MarioneteFio", C("TeceloaSemRosto"), C("PrimeiroFio"),
    };

    public static Texture2D Tex(Origem o) =>
        ModContent.Request<Texture2D>(caminho[Math.Clamp((int)o, 0, caminho.Length - 1)], AssetRequestMode.ImmediateLoad).Value;

    // tamanho: altura aproximada na tela, em pixels (o jogador tem 42)
    public static void Desenhar(Origem o, Vector2 mundo, int tique, bool atacando, int dir, Color cor, float tamanho = 40f, float rot = 0f)
    {
        Texture2D t = Tex(o);
        bool deitada = t.Width > t.Height;
        int l = deitada ? t.Width / 18 : t.Width, a = deitada ? t.Height : t.Height / 18;
        int q = tique / 5 % 9 + (atacando ? 9 : 0);
        Rectangle r = deitada ? new Rectangle(q * l, 0, l, a) : new Rectangle(0, q * a, l, a);
        // os lacaios dos chefes olham para a esquerda; os bichos dos biomas, para a direita
        SpriteEffects fx = (dir > 0) == deitada ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Main.EntitySpriteDraw(t, mundo - Main.screenPosition, r, cor, rot, new Vector2(l / 2f, a / 2f), tamanho * Regua.Lacaio / Math.Max(l, a), fx, 0);
    }
}
