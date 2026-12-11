using System;
using System.Diagnostics;
using Terraria;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Ruptura.Common.Systems;

// Geração de mundos maiores que o Grande: registra quanto tempo cada passo leva e impede que o passo dos vasos
// ("Pots") fique preso. No fim do passo o jogo tenta encaixar vasos só no submundo, e a quantidade cresce com a
// área do mundo enquanto o submundo cresce só com a largura; num mundo 2x mais alto os lugares acabam e cada vaso
// passa a custar milhares de tentativas. Aqui um vaso que falha demais é dado como colocado e o passo anda.
public class DiagnosticoGeracaoSystem : ModSystem
{
    // mostra os números na tela de geração (só na versão de teste)
#if RUPTURA_TESTE
    public static bool Teste = true;
#else
    public static bool Teste = false;
#endif
    private const int LimiteDeFalhas = 400;    // o jogo desiste de um vaso com 10000 tentativas

    private static string passo;
    private static Stopwatch relogio;
    private static GenerationProgress progresso;
    private static bool temProgresso;
    private static long tentativas, certos, pulados;
    private static int falhasSeguidas, ultimoX, ultimoY;
    private static string mensagemOriginal;

    public override void Load()
    {
        On_WorldGenerator.RunPass += AoRodarPasso;
        On_WorldGen.PlacePot += AoColocarVaso;
    }

    private static bool MundoMaior => Main.maxTilesX > WorldGen.WorldSizeLargeX || Main.maxTilesY > WorldGen.WorldSizeLargeY;

    private static GenPassResult AoRodarPasso(On_WorldGenerator.orig_RunPass orig, WorldGenerator gerador, BunnyLoader.Interop.WorldGen.GenPass pass)
    {
        string nome = null;
        try { nome = pass.Name; } catch (Exception) { }
        passo = nome;
        tentativas = certos = pulados = 0; falhasSeguidas = 0; mensagemOriginal = null;
        try { progresso = gerador._progress; temProgresso = !progresso.IsNull; } catch (Exception) { temProgresso = false; }
        relogio = Stopwatch.StartNew();
        try { return orig(gerador, pass); }
        finally
        {
            long ms = relogio.ElapsedMilliseconds;
            if (MundoMaior || ms > 20000)
            {
                string extra = nome == "Pots" ? $" (vasos: {certos} certos, {pulados} pulados, {tentativas} tentativas)" : "";
                try { Ruptura.Instance.Logger.Info($"geração: {nome} levou {ms} ms{extra}"); } catch (Exception) { }
            }
            passo = null; temProgresso = false;
        }
    }

    private static bool AoColocarVaso(On_WorldGen.orig_PlacePot orig, int x, int y, ushort type, int style)
    {
        if (passo != "Pots" || !MundoMaior) return orig(x, y, type, style);
        tentativas++;
        ultimoX = x; ultimoY = y;
        bool ok = orig(x, y, type, style);
        if (ok) { certos++; falhasSeguidas = 0; }
        else if (++falhasSeguidas >= LimiteDeFalhas)
        {
            // dá o vaso como colocado: o laço do jogo passa para o próximo em vez de tentar mais 9600 vezes
            falhasSeguidas = 0; pulados++; ok = true;
        }
        if (Teste && temProgresso && (tentativas & 0x3FFF) == 0)
        {
            try
            {
                mensagemOriginal ??= progresso.Message ?? "";
                progresso.Message = $"{mensagemOriginal} [{relogio.ElapsedMilliseconds / 1000}s t{tentativas} ok{certos} p{pulados} y{ultimoY}]";
            }
            catch (Exception) { }
        }
        return ok;
    }
}
