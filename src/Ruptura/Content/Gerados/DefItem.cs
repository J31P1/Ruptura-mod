using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ID;

namespace Ruptura.Content.Gerados;

// Uma linha do catálogo de itens. Os números vêm prontos de tools/itens_gerar.py.
public sealed class DefItem
{
    public readonly string Id;
    public readonly Origem Origem;
    public readonly Grupo Grupo;
    public readonly Tipo Tipo;
    public readonly Familia Familia;
    public readonly int Nivel;          // 0 comum, 1 raro, 2 assinatura
    public readonly Gatilho Gatilho;
    public readonly Efeito Efeito;
    public readonly Efeito Efeito2;     // raros e assinaturas encadeiam um segundo efeito
    public readonly int Dano;
    public readonly int Uso;
    public readonly float Recuo;
    public readonly float Velocidade;
    public readonly int Custo;          // mana, ou vida para o Bruxo
    public readonly int Raridade;
    public readonly int Valor;
    public readonly int Defesa;
    public readonly int Poder;          // força de picareta/machado/martelo, alcance do gancho, índice da poção
    public readonly int Conjunto;       // peças com o mesmo número formam um conjunto
    public readonly string PecaBase;    // corpo/pernas do jogo base usados até o recolorido

    public DefItem(string id, int origem, int grupo, int tipo, int familia, int nivel, int gatilho, int efeito, int efeito2,
        int dano, int uso, float recuo, float velocidade, int custo, int raridade, int valor, int defesa, int poder, int conjunto, string pecaBase)
    {
        Id = id; Origem = (Origem)origem; Grupo = (Grupo)grupo; Tipo = (Tipo)tipo; Familia = (Familia)familia; Nivel = nivel;
        Gatilho = (Gatilho)gatilho; Efeito = (Efeito)efeito; Efeito2 = (Efeito)efeito2; Dano = dano; Uso = uso; Recuo = recuo;
        Velocidade = velocidade; Custo = custo; Raridade = raridade; Valor = valor; Defesa = defesa; Poder = poder;
        Conjunto = conjunto; PecaBase = pecaBase;
    }

    public int Estagio => Origem switch
    {
        Origem.Ferromandibula or Origem.PantanoDeFerrugem => 1,
        Origem.MariposaDaVelaMorta => 1,
        Origem.CoroDeQuartzo or Origem.GeodoUivante or Origem.EscaravelhoDasAreias => 2,
        Origem.SenhorDaLuaRestaurado => 12,
        Origem.Lanterneira or Origem.MasmorraESonhoPreHardmodeTardio or Origem.SineiroAfogado or Origem.MatriarcaDaGeada => 4,
        Origem.CavaleiroDoLimiar => 5,
        Origem.RainhaEspelho or Origem.HidraDeFuligem or Origem.CarcereiroDoVeu or Origem.CicatrizCeleste => 6,
        Origem.FerreiroCego or Origem.ForjaSemSol => 7,
        Origem.ChagaBifronte => 7,
        Origem.RainhaMicelia or Origem.ArautoDaCicatriz or Origem.EclipseVivo or Origem.SerpenteDeVidro or Origem.FlorestaPetrificada => 8,
        Origem.ColossoPetrificado or Origem.AlmiranteAfogado => 9,
        Origem.EngrenagemPrimeva => 10,
        Origem.Fiandeiros or Origem.TearVazio => 13,
        Origem.TeceloaSemRosto => 14,
        Origem.PrimeiroFio => 15,
        _ => 3,
    };

    public Tema Tema => Tema.De(Origem);
}

// O que cada origem traz para os efeitos: cor, poeira, debuff e os projéteis da folha da versão.
public sealed class Tema
{
    public Color Cor;
    public int Poeira;
    public int Debuff;
    public int[] Projeteis;   // índices em Content/Gerados/Projeteis/Pnn

    static readonly Tema[] todos =
    {
        // Ferromandíbula: ferrugem e brocas
        new Tema { Cor = new Color(214, 120, 60), Poeira = DustID.Iron, Debuff = BuffID.Ichor, Projeteis = new[] { 0, 1, 2, 3, 16, 17, 18, 21 } },
        // Coro de Quartzo: notas e lascas rosadas
        new Tema { Cor = new Color(255, 150, 210), Poeira = DustID.PinkCrystalShard, Debuff = BuffID.Confused, Projeteis = new[] { 24, 25, 26, 27, 28, 29, 32, 33 } },
        // Mãe das Marés Paradas: gelo e pérolas
        new Tema { Cor = new Color(140, 230, 240), Poeira = DustID.IceTorch, Debuff = BuffID.Frostburn, Projeteis = new[] { 40, 41, 42, 45, 46, 48, 49, 53 } },
        // Pântano de Ferrugem: ácido
        new Tema { Cor = new Color(150, 230, 70), Poeira = DustID.CursedTorch, Debuff = BuffID.Poisoned, Projeteis = new[] { 8, 9, 10, 11, 12, 13, 14, 15 } },
        // Geodo Uivante: cristais violeta
        new Tema { Cor = new Color(180, 120, 255), Poeira = DustID.PurpleCrystalShard, Debuff = BuffID.Slow, Projeteis = new[] { 32, 34, 35, 36, 37, 38, 39, 31 } },
        // Sonho Afogado: brilhos do sonho
        new Tema { Cor = new Color(110, 160, 255), Poeira = DustID.BlueTorch, Debuff = BuffID.Wet, Projeteis = new[] { 56, 57, 58, 59, 60, 61, 62, 63 } },
        // Mariposa da Vela Morta: chamas de vela e pó de mariposa
        new Tema { Cor = new Color(255, 190, 100), Poeira = DustID.Torch, Debuff = BuffID.OnFire, Projeteis = new[] { 64, 65, 66, 67, 68, 69, 70, 71 } },
        // Escaravelho das Areias Tecidas: areia e pedra
        new Tema { Cor = new Color(235, 205, 130), Poeira = DustID.Sand, Debuff = BuffID.Slow, Projeteis = new[] { 80, 81, 82, 83, 88, 89, 90, 91 } },
        // Senhor da Lua Restaurado: estilhaços e orbes ciano-esverdeados, queimadura de geada
        new Tema { Cor = new Color(120, 255, 210), Poeira = DustID.Vortex, Debuff = BuffID.Frostburn2, Projeteis = new[] { 44, 45, 46, 47, 54, 55, 62, 63 } },
        // Cavaleiro do Limiar: espadas e chaves douradas
        new Tema { Cor = new Color(255, 210, 120), Poeira = DustID.GoldFlame, Debuff = BuffID.OnFire, Projeteis = new[] { 128, 129, 130, 131, 136, 137, 138, 139 } },
        // Lanterneira: chamas fantasmas e velas
        new Tema { Cor = new Color(255, 170, 80), Poeira = DustID.Torch, Debuff = BuffID.ShadowFlame, Projeteis = new[] { 97, 98, 99, 100, 101, 102, 104, 105 } },
        // Masmorra e Sonho: bolhas, ondas e algas
        new Tema { Cor = new Color(110, 200, 230), Poeira = DustID.BlueTorch, Debuff = BuffID.Wet, Projeteis = new[] { 358, 357, 356, 113, 114, 120, 121, 124 } },
        // Sineiro Afogado: ondas de som e sinos
        new Tema { Cor = new Color(120, 220, 230), Poeira = DustID.Water, Debuff = BuffID.Confused, Projeteis = new[] { 112, 113, 114, 115, 116, 117, 355, 119 } },
        // Matriarca da Geada Muda: agulhas de gelo
        new Tema { Cor = new Color(170, 230, 255), Poeira = DustID.IceTorch, Debuff = BuffID.Frostburn, Projeteis = new[] { 144, 145, 146, 147, 148, 149, 150, 151 } },
        // Leviatã de Cordas: orbes e fios roxos do Véu
        new Tema { Cor = new Color(190, 130, 255), Poeira = DustID.PurpleTorch, Debuff = BuffID.Slow, Projeteis = new[] { 124, 125, 126, 127, 155, 153, 157, 121 } },
        // Hidra de Fuligem: fogo, gelo, raio e fuligem
        new Tema { Cor = new Color(255, 120, 60), Poeira = DustID.Torch, Debuff = BuffID.OnFire3, Projeteis = new[] { 160, 162, 168, 170, 176, 179, 192, 194 } },
        // Ferreiro Cego: metal derretido e fagulhas
        new Tema { Cor = new Color(255, 150, 60), Poeira = DustID.Torch, Debuff = BuffID.OnFire3, Projeteis = new[] { 184, 185, 186, 187, 192, 193, 196, 198 } },
        // Cicatriz Celeste: estrelas do céu rachado e raios
        new Tema { Cor = new Color(170, 140, 255), Poeira = DustID.PurpleCrystalShard, Debuff = BuffID.Electrified, Projeteis = new[] { 200, 201, 202, 203, 204, 205, 177, 181 } },
        // Forja Sem Sol: metal derretido e vapor
        new Tema { Cor = new Color(255, 170, 70), Poeira = DustID.Torch, Debuff = BuffID.OnFire3, Projeteis = new[] { 184, 188, 189, 190, 191, 208, 209, 197 } },
        // Rainha Espelho: cacos de vidro e luz
        new Tema { Cor = new Color(220, 230, 255), Poeira = DustID.HallowedTorch, Debuff = BuffID.Confused, Projeteis = new[] { 320, 321, 322, 323, 324, 325, 326, 327 } },
        // Carcereiro do Véu: chaves e chamas fantasmas
        new Tema { Cor = new Color(140, 220, 255), Poeira = DustID.BlueTorch, Debuff = BuffID.Slow, Projeteis = new[] { 136, 137, 138, 139, 140, 141, 97, 98 } },
        // Rainha Micélia: esporos e cogumelos
        new Tema { Cor = new Color(110, 200, 255), Poeira = DustID.GlowingMushroom, Debuff = BuffID.Poisoned, Projeteis = new[] { 228, 229, 230, 231, 232, 233, 238, 239 } },
        // Arauto da Cicatriz: penas e estrelas do céu rachado
        new Tema { Cor = new Color(120, 190, 255), Poeira = DustID.BlueCrystalShard, Debuff = BuffID.Electrified, Projeteis = new[] { 241, 249, 250, 251, 252, 200, 204, 248 } },
        // Eclipse Vivo: sol negro e brasas
        new Tema { Cor = new Color(255, 110, 60), Poeira = DustID.Torch, Debuff = BuffID.OnFire3, Projeteis = new[] { 256, 257, 258, 259, 265, 266, 192, 198 } },
        // Colosso Petrificado: pedra, runas e âmbar
        new Tema { Cor = new Color(240, 180, 80), Poeira = DustID.Stone, Debuff = BuffID.Slow, Projeteis = new[] { 272, 273, 274, 280, 275, 261, 262, 279 } },
        // Floresta Petrificada: âmbar fóssil e lascas de pedra
        new Tema { Cor = new Color(230, 170, 70), Poeira = DustID.GemAmber, Debuff = BuffID.Slow, Projeteis = new[] { 275, 276, 272, 273, 274, 280, 285, 278 } },
        // Chaga Bifronte: chama amaldiçoada e icor
        new Tema { Cor = new Color(200, 90, 200), Poeira = DustID.Demonite, Debuff = BuffID.CursedInferno, Projeteis = new[] { 216, 217, 218, 219, 221, 222, 185, 240 } },
        // Serpente de Vidro: cacos e dardos de cristal
        new Tema { Cor = new Color(200, 240, 255), Poeira = DustID.RainbowMk2, Debuff = BuffID.Confused, Projeteis = new[] { 277, 278, 284, 285, 320, 322, 324, 281 } },
        // Almirante Afogado: fogo fantasma e balas de canhão
        new Tema { Cor = new Color(110, 255, 190), Poeira = DustID.GreenTorch, Debuff = BuffID.Slow, Projeteis = new[] { 216, 217, 220, 353, 354, 352, 356, 357 } },
        // A Engrenagem Primeva: engrenagens de latão
        new Tema { Cor = new Color(235, 185, 90), Poeira = DustID.GoldFlame, Debuff = BuffID.Electrified, Projeteis = new[] { 288, 289, 290, 291, 296, 297, 298, 299 } },
        // Os Fiandeiros: agulhas e fios de seda
        new Tema { Cor = new Color(200, 170, 255), Poeira = DustID.PurpleTorch, Debuff = BuffID.Slow, Projeteis = new[] { 304, 305, 306, 307, 308, 309, 310, 311 } },
        // Tear Vazio: orbes do vazio
        new Tema { Cor = new Color(130, 115, 225), Poeira = DustID.Vortex, Debuff = BuffID.ShadowFlame, Projeteis = new[] { 336, 337, 338, 339, 340, 341, 342, 343 } },
        // A Tecelã Sem Rosto: cacos de porcelana e agulhas
        new Tema { Cor = new Color(235, 235, 255), Poeira = DustID.HallowedTorch, Debuff = BuffID.Confused, Projeteis = new[] { 320, 321, 322, 323, 312, 313, 314, 315 } },
        // O Primeiro Fio: clarões dourados
        new Tema { Cor = new Color(255, 235, 170), Poeira = DustID.GoldFlame, Debuff = BuffID.OnFire3, Projeteis = new[] { 328, 329, 330, 331, 332, 333, 334, 335 } },
    };

    public static Tema De(Origem o) => todos[Math.Clamp((int)o, 0, todos.Length - 1)];

    public int Projetil(int semente) => Projeteis[(semente & 0x7fffffff) % Projeteis.Length];
}
