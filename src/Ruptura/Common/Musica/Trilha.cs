using System;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace Ruptura.Common.Musica;

// As músicas ficam no pacote separado "RupturaMusica" (Ruptura: Trilha Sonora), como o Calamity faz.
// Sem o pacote, Slot devolve a música de reserva do jogo e nada quebra.
public static class Trilha
{
    public const string Pacote = "RupturaMusica";

    // Todas as faixas do pacote. Registradas de uma vez no PostSetupContent.
    public static readonly string[] Faixas =
    {
        "bioma_pantano", "bioma_geodo", "bioma_cicatriz", "bioma_floresta", "bioma_tear",
        "dim_sonho", "dim_forja", "modo_ruptura", "modo_impossivel",
        "evento_noite_ruptura", "evento_chuva_ascendente", "evento_tempestade_fuligem", "evento_chuva_estilhacos",
        "chefe01_ferromandibula", "chefe02_coro", "chefe03_mae", "chefe04_lanterneira", "chefe05_sineiro", "chefe06_cavaleiro",
        "chefe07_hidra", "chefe08_ferreiro", "chefe09_micelia", "chefe10_arauto", "chefe11_eclipse",
        "chefe12_colosso", "chefe13_engrenagem", "chefe14_fiandeiros", "chefe15_tecela_a", "chefe15_tecela_b",
        "chefe16_fio_a", "chefe16_fio_b", "chefe17_mariposa", "chefe18_escaravelho", "chefe19_matriarca",
        "chefe20_leviata", "chefe21_rainha_espelho", "chefe22_carcereiro", "chefe23_chaga", "chefe24_serpente",
        "chefe25_almirante", "chefe26_estrela", "chefe27_juiz", "chefe_lua_restaurada",
    };

    static Mod pacote;
    static bool procurou;
    static readonly Dictionary<string, int> slots = new();

    public static bool Ativa
    {
        get { Procurar(); return pacote != null; }
    }

    static void Procurar()
    {
        if (procurou)
            return;
        procurou = true;
        try { ModLoader.TryGetMod(Pacote, out pacote); } catch { pacote = null; }
    }

    // Slot da faixa, ou a reserva (MusicID do jogo, ou -1 para não mudar nada) se faltar o pacote ou a faixa.
    public static int Slot(string nome, int reserva = -1)
    {
        Procurar();
        if (pacote == null)
            return reserva;
        if (!slots.TryGetValue(nome, out int s))
        {
            s = 0;
            try
            {
                if (MusicLoader.MusicExists(pacote, "Musicas/" + nome))
                    s = MusicLoader.GetMusicSlot(pacote, "Musicas/" + nome);
            }
            catch (Exception e) { Ruptura.Instance?.Logger.Warn($"Trilha {nome}: {e.Message}"); }
            slots[nome] = s;
        }
        return s > 0 ? s : reserva;
    }

    public static void RegistrarTodas()
    {
        procurou = false;
        slots.Clear();
        Procurar();
        if (pacote == null)
        {
            Ruptura.Instance?.Logger.Info("Trilha: pacote RupturaMusica não está ativo, usando as músicas do jogo.");
            return;
        }
        int ok = 0;
        foreach (string f in Faixas)
            if (Slot(f) > 0)
                ok++;
        Ruptura.Instance?.Logger.Info($"Trilha: {ok} de {Faixas.Length} faixas registradas.");
    }

    public static void Limpar()
    {
        pacote = null;
        procurou = false;
        slots.Clear();
    }
}
