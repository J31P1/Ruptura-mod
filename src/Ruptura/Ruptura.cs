using System;
using Ruptura.Common.Musica;
using Ruptura.Content.Gerados;
using Terraria.ModLoader;

namespace Ruptura;

// Ruptura: mod original para o Bunny Loader. Versão de teste técnico.
public class Ruptura : Mod
{
    internal static Ruptura Instance;
    private const string PixelVazio = "Ruptura/Backgrounds/BlankPixel";

    public override void Load()
    {
        Instance = this;
        // Itens do catálogo (uma instância por linha de Dados).
        Registro.Carregar(this);
        // Itens míticos (três por chefe).
        global::Ruptura.Content.Miticos.Miticos.Carregar(this);
        // Cajados de invocação dos chefes (um por chefe, com o chefe em miniatura como lacaio).
        global::Ruptura.Content.Cajados.Cajados.Carregar(this);
        // Espadas mágicas (combo desenhado e um poder próprio cada).
        global::Ruptura.Content.Espadas.Espadas.Carregar(this);
        global::Ruptura.Content.Reliquias.Reliquias.Carregar(this);
        // Medidores de Almas, Feitiçaria e Fé: cristais, frutas e poções (12 itens e 3 blocos).
        global::Ruptura.Common.Medidores.MedidoresConteudo.Carregar(this);
        // Minérios de chefe (um bloco por linha de MineriosChefes.Todos).
        global::Ruptura.Content.Biomas.MineriosChefes.Carregar(this);
        // Blocos e móveis da V1 (uma instância de bloco ou objeto e o item de cada linha de DadosMoveis).
        global::Ruptura.Content.Tiles.Moveis.RegistroMoveis.Carregar(this);
        // Música do menu (OGG: o Android repete o arquivo inteiro) e o pixel vazio usado pelo fundo do menu.
        try { MusicLoader.AddMusic(this, "Assets/Musicas/menu_ruptura"); }
        catch (Exception e) { Logger.Warn("Música do menu: " + e.Message); }
        int slot = -1;
        try { slot = BackgroundTextureLoader.GetBackgroundSlot(PixelVazio); } catch { }
        if (slot < 0)
        {
            try { BackgroundTextureLoader.AddBackgroundTexture(this, PixelVazio); }
            catch (Exception e) { Logger.Warn("Fundo vazio do menu: " + e.Message); }
        }
    }

    // Com todos os mods carregados, registra as faixas do pacote de músicas (se estiver ativo).
    public override void PostSetupContent()
    {
        try { Trilha.RegistrarTodas(); }
        catch (Exception e) { Logger.Warn("Trilha: " + e.Message); }
    }

    public override void Unload()
    {
        Trilha.Limpar();
        Registro.Limpar();
        global::Ruptura.Content.NPCs.Cidade.MoradorBase.Limpar();
        global::Ruptura.Content.Miticos.Miticos.Limpar();
        global::Ruptura.Content.Cajados.Cajados.Limpar();
        global::Ruptura.Content.Espadas.Espadas.Limpar();
        global::Ruptura.Content.Reliquias.Reliquias.Limpar();
        global::Ruptura.Common.Medidores.MedidoresConteudo.Limpar();
        Instance = null;
    }
}
