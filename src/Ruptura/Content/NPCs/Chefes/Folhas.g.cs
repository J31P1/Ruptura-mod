// Gerado por tools/chefe_folhas.py: não editar à mão.
namespace Ruptura.Content.NPCs.Chefes;

public readonly struct Anim
{
    public readonly int Ini, N;
    public Anim(int ini, int n) { Ini = ini; N = n; }
}

public readonly struct GeoBarra
{
    public readonly int W, H, SlotX, SlotY, SlotW, SlotH; public readonly float CircX, CircY, CircR;
    public GeoBarra(int w, int h, int sx, int sy, int sw, int sh, float cx, float cy, float cr)
    { W = w; H = h; SlotX = sx; SlotY = sy; SlotW = sw; SlotH = sh; CircX = cx; CircY = cy; CircR = cr; }
}

public static class GeoBarras
{
    public static readonly GeoBarra Carne = new(372, 130, 129, 44, 221, 41, 61.0f, 62.0f, 39.0f);
    public static readonly GeoBarra Celeste = new(378, 73, 58, 22, 296, 28, 37.5f, 36.0f, 25.0f);
    public static readonly GeoBarra MarGelo = new(384, 160, 126, 60, 220, 45, 68.0f, 80.0f, 43.0f);
    public static readonly GeoBarra Mecanico = new(382, 92, 81, 28, 286, 35, 45.0f, 45.5f, 29.5f);
    public static readonly GeoBarra Natureza = new(381, 107, 105, 41, 242, 25, 56.5f, 53.5f, 26.5f);
    public static readonly GeoBarra Veu = new(384, 104, 97, 28, 273, 47, 50.0f, 52.0f, 33.0f);
}

public static class FolhaCoroDeQuartzo
{
    public const int L = 154, A = 155, Colunas = 13;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Notas = new(9, 9);
    public static readonly Anim F1Onda = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Rugido = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Explosao = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 107, CaixaA1 = 137; public const float CaixaDx1 = -1.5f, CaixaDy1 = 0.0f;
    public const int CaixaL2 = 148, CaixaA2 = 141; public const float CaixaDx2 = 1.0f, CaixaDy2 = -3.0f;
    public const int CaixaL3 = 137, CaixaA3 = 140; public const float CaixaDx3 = -1.5f, CaixaDy3 = -3.5f;
    public const int LacL = 44, LacA = 39, LacColunas = 18;
    public static readonly Anim LacaioVoo = new(0, 9);
    public static readonly Anim LacaioCanto = new(9, 9);
    public const string Tema = "Celeste";
    public static readonly string[] Sons = { "canto_onda", "dano", "eco_lacaio", "explosao_nucleo", "morte", "nota", "quebra_fase", "rugido_orgao" };
}

public static class FolhaMaeDasMares
{
    public const int L = 128, A = 128, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Gotas = new(9, 9);
    public static readonly Anim F1Onda = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Tempo = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Investida = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 117, CaixaA1 = 115; public const float CaixaDx1 = -0.5f, CaixaDy1 = 2.5f;
    public const int CaixaL2 = 120, CaixaA2 = 114; public const float CaixaDx2 = 1.0f, CaixaDy2 = 1.0f;
    public const int CaixaL3 = 120, CaixaA3 = 115; public const float CaixaDx3 = -1.0f, CaixaDy3 = -0.5f;
    public const int LacL = 42, LacA = 33, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "MarGelo";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaMariposaDaVelaMorta
{
    public const int L = 125, A = 126, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Poeira = new(9, 14);
    public static readonly Anim Trans12 = new(23, 17);
    public static readonly Anim F2Idle = new(40, 9);
    public static readonly Anim F2Chamas = new(49, 17);
    public static readonly Anim Morte = new(66, 17);
    public const int CaixaL1 = 121, CaixaA1 = 117; public const float CaixaDx1 = 0.0f, CaixaDy1 = -0.5f;
    public const int CaixaL2 = 109, CaixaA2 = 119; public const float CaixaDx2 = -2.0f, CaixaDy2 = -1.5f;
    public const int LacL = 42, LacA = 34, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Natureza";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaEscaravelhoDasAreias
{
    public const int L = 128, A = 116, Colunas = 16;
    public static readonly Anim F1Andar = new(0, 9);
    public static readonly Anim F1Cavar = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Andar = new(43, 9);
    public static readonly Anim F2Fios = new(52, 17);
    public static readonly Anim Trans23 = new(69, 17);
    public static readonly Anim F3Andar = new(86, 9);
    public static readonly Anim F3Furia = new(95, 17);
    public static readonly Anim Morte = new(112, 17);
    public const int CaixaL1 = 127, CaixaA1 = 102; public const float CaixaDx1 = -0.5f, CaixaDy1 = 0.0f;
    public const int CaixaL2 = 119, CaixaA2 = 111; public const float CaixaDx2 = 1.5f, CaixaDy2 = -0.5f;
    public const int CaixaL3 = 119, CaixaA3 = 106; public const float CaixaDx3 = 0.5f, CaixaDy3 = -1.0f;
    public const int LacL = 48, LacA = 36, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Veu";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaLanterneira
{
    public const int L = 117, A = 128, Colunas = 17;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Lanternas = new(9, 17);
    public static readonly Anim F1Sumir = new(26, 9);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Garras = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Erupcao = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 111, CaixaA1 = 118; public const float CaixaDx1 = 0.0f, CaixaDy1 = 0.0f;
    public const int CaixaL2 = 107, CaixaA2 = 122; public const float CaixaDx2 = 0.0f, CaixaDy2 = 2.0f;
    public const int CaixaL3 = 93, CaixaA3 = 109; public const float CaixaDx3 = -3.0f, CaixaDy3 = -0.5f;
    public const int LacL = 41, LacA = 48, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Carne";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaSineiroAfogado
{
    public const int L = 119, A = 119, Colunas = 17;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Martelo = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Badalo = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Badalo = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 109, CaixaA1 = 106; public const float CaixaDx1 = -3.0f, CaixaDy1 = 3.5f;
    public const int CaixaL2 = 109, CaixaA2 = 97; public const float CaixaDx2 = 0.0f, CaixaDy2 = 5.0f;
    public const int CaixaL3 = 98, CaixaA3 = 103; public const float CaixaDx3 = 5.5f, CaixaDy3 = 4.0f;
    public const int LacL = 30, LacA = 40, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "MarGelo";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaCavaleiroDoLimiar
{
    public const int L = 128, A = 114, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Combo = new(18, 17);
    public static readonly Anim F1Estocada = new(35, 17);
    public static readonly Anim F1Aparar = new(52, 9);
    public static readonly Anim Trans12 = new(61, 17);
    public static readonly Anim F2Idle = new(78, 9);
    public static readonly Anim F2Chaves = new(87, 9);
    public static readonly Anim F2Investida = new(96, 17);
    public static readonly Anim Morte = new(113, 17);
    public const int CaixaL1 = 107, CaixaA1 = 103; public const float CaixaDx1 = -2.5f, CaixaDy1 = 1.5f;
    public const int CaixaL2 = 108, CaixaA2 = 107; public const float CaixaDx2 = -1.0f, CaixaDy2 = 0.5f;
    public const int LacL = 42, LacA = 43, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Veu";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaMatriarcaDaGeada
{
    public const int L = 128, A = 118, Colunas = 16;
    public static readonly Anim F1Correr = new(0, 9);
    public static readonly Anim F1Bote = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Idle = new(43, 5);
    public static readonly Anim F2Espinhos = new(48, 17);
    public static readonly Anim Trans23 = new(65, 17);
    public static readonly Anim F3Idle = new(82, 9);
    public static readonly Anim F3Tempestade = new(91, 17);
    public static readonly Anim Morte = new(108, 17);
    public const int CaixaL1 = 119, CaixaA1 = 108; public const float CaixaDx1 = -0.5f, CaixaDy1 = 0.0f;
    public const int CaixaL2 = 116, CaixaA2 = 93; public const float CaixaDx2 = -1.0f, CaixaDy2 = 3.5f;
    public const int CaixaL3 = 122, CaixaA3 = 111; public const float CaixaDx3 = 3.0f, CaixaDy3 = 1.5f;
    public const int LacL = 43, LacA = 38, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "MarGelo";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaLeviataDeCordas
{
    public const int L = 152, A = 146, Colunas = 13;
    public static readonly Anim F1Nadar = new(0, 9);
    public static readonly Anim F1Mordida = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Nadar = new(43, 9);
    public static readonly Anim F2Debater = new(52, 17);
    public static readonly Anim Trans23 = new(69, 17);
    public static readonly Anim F3Nadar = new(86, 9);
    public static readonly Anim F3Investida = new(95, 17);
    public static readonly Anim Morte = new(112, 17);
    public const int CaixaL1 = 137, CaixaA1 = 139; public const float CaixaDx1 = -3.5f, CaixaDy1 = -0.5f;
    public const int CaixaL2 = 134, CaixaA2 = 141; public const float CaixaDx2 = -3.0f, CaixaDy2 = 0.5f;
    public const int CaixaL3 = 117, CaixaA3 = 128; public const float CaixaDx3 = -5.5f, CaixaDy3 = 0.0f;
    public const int LacL = 42, LacA = 33, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Natureza";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaHidraDeFuligem
{
    public const int L = 152, A = 139, Colunas = 13;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Sopro = new(18, 17);
    public static readonly Anim F1Sopro2 = new(35, 12);
    public static readonly Anim Trans12 = new(47, 17);
    public static readonly Anim F2Idle = new(64, 9);
    public static readonly Anim F2Mordida = new(73, 17);
    public static readonly Anim Trans23 = new(90, 17);
    public static readonly Anim F3Idle = new(107, 9);
    public static readonly Anim F3Tempestade = new(116, 17);
    public static readonly Anim Morte = new(133, 17);
    public const int CaixaL1 = 139, CaixaA1 = 115; public const float CaixaDx1 = -1.5f, CaixaDy1 = 4.0f;
    public const int CaixaL2 = 141, CaixaA2 = 135; public const float CaixaDx2 = -3.5f, CaixaDy2 = 0.0f;
    public const int CaixaL3 = 136, CaixaA3 = 122; public const float CaixaDx3 = -4.0f, CaixaDy3 = 3.5f;
    public const int LacL = 41, LacA = 35, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Celeste";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaFerreiroCego
{
    public const int L = 160, A = 147, Colunas = 12;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Martelada = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Golpe = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Bigorna = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 126, CaixaA1 = 133; public const float CaixaDx1 = 0.0f, CaixaDy1 = -2.0f;
    public const int CaixaL2 = 143, CaixaA2 = 104; public const float CaixaDx2 = -1.5f, CaixaDy2 = 3.5f;
    public const int CaixaL3 = 155, CaixaA3 = 134; public const float CaixaDx3 = -2.5f, CaixaDy3 = 3.5f;
    public const int LacL = 41, LacA = 43, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Mecanico";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaRainhaMicelia
{
    public const int L = 127, A = 122, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Esporos = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Colmeia = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Enxame = new(104, 14);
    public static readonly Anim Morte = new(118, 17);
    public const int CaixaL1 = 99, CaixaA1 = 109; public const float CaixaDx1 = 1.0f, CaixaDy1 = 1.5f;
    public const int CaixaL2 = 124, CaixaA2 = 114; public const float CaixaDx2 = -1.5f, CaixaDy2 = 0.0f;
    public const int CaixaL3 = 104, CaixaA3 = 112; public const float CaixaDx3 = 1.5f, CaixaDy3 = 3.0f;
    public const int LacL = 37, LacA = 36, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Natureza";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaRainhaEspelho
{
    public const int L = 125, A = 124, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Reflexo = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Idle = new(43, 9);
    public static readonly Anim F2Estilhacos = new(52, 17);
    public static readonly Anim Trans23 = new(69, 17);
    public static readonly Anim F3Idle = new(86, 9);
    public static readonly Anim F3Prisma = new(95, 17);
    public static readonly Anim Morte = new(112, 17);
    public const int CaixaL1 = 118, CaixaA1 = 114; public const float CaixaDx1 = -1.5f, CaixaDy1 = -1.0f;
    public const int CaixaL2 = 104, CaixaA2 = 90; public const float CaixaDx2 = -2.5f, CaixaDy2 = 1.0f;
    public const int CaixaL3 = 115, CaixaA3 = 109; public const float CaixaDx3 = 0.0f, CaixaDy3 = 0.5f;
    public const int LacL = 31, LacA = 39, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Celeste";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaCarcereiroDoVeu
{
    public const int L = 127, A = 128, Colunas = 16;
    public static readonly Anim F1Andar = new(0, 9);
    public static readonly Anim F1Corrente = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Idle = new(43, 4);
    public static readonly Anim F2Fechadura = new(47, 17);
    public static readonly Anim Trans23 = new(64, 17);
    public static readonly Anim F3Idle = new(81, 9);
    public static readonly Anim F3Prisao = new(90, 17);
    public static readonly Anim Morte = new(107, 17);
    public const int CaixaL1 = 102, CaixaA1 = 125; public const float CaixaDx1 = 3.5f, CaixaDy1 = -0.5f;
    public const int CaixaL2 = 100, CaixaA2 = 107; public const float CaixaDx2 = -0.5f, CaixaDy2 = 0.5f;
    public const int CaixaL3 = 108, CaixaA3 = 118; public const float CaixaDx3 = 1.5f, CaixaDy3 = 2.0f;
    public const int LacL = 39, LacA = 41, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Veu";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaArautoDaCicatriz
{
    public const int L = 146, A = 160, Colunas = 14;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Voo = new(9, 9);
    public static readonly Anim F1Rajada = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Fenda = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Buraco = new(104, 13);
    public static readonly Anim Morte = new(117, 17);
    public const int CaixaL1 = 131, CaixaA1 = 155; public const float CaixaDx1 = -0.5f, CaixaDy1 = 0.5f;
    public const int CaixaL2 = 137, CaixaA2 = 132; public const float CaixaDx2 = 2.5f, CaixaDy2 = 0.0f;
    public const int CaixaL3 = 135, CaixaA3 = 156; public const float CaixaDx3 = -0.5f, CaixaDy3 = 0.0f;
    public const int LacL = 35, LacA = 39, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Celeste";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaEclipseVivo
{
    public const int L = 121, A = 117, Colunas = 16;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Flare = new(9, 12);
    public static readonly Anim F1Olhar = new(21, 17);
    public static readonly Anim Trans12 = new(38, 17);
    public static readonly Anim F2Idle = new(55, 9);
    public static readonly Anim F2Chicote = new(64, 17);
    public static readonly Anim Trans23 = new(81, 17);
    public static readonly Anim F3Idle = new(98, 9);
    public static readonly Anim F3Devorar = new(107, 17);
    public static readonly Anim Morte = new(124, 17);
    public const int CaixaL1 = 115, CaixaA1 = 104; public const float CaixaDx1 = 0.0f, CaixaDy1 = -1.5f;
    public const int CaixaL2 = 108, CaixaA2 = 104; public const float CaixaDx2 = -1.5f, CaixaDy2 = -2.5f;
    public const int CaixaL3 = 104, CaixaA3 = 109; public const float CaixaDx3 = -0.5f, CaixaDy3 = -2.0f;
    public const int LacL = 43, LacA = 39, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Veu";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaColossoPetrificado
{
    public const int L = 160, A = 160, Colunas = 12;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Andar = new(9, 9);
    public static readonly Anim F1Soco = new(18, 17);
    public static readonly Anim Trans12 = new(35, 17);
    public static readonly Anim F2Idle = new(52, 9);
    public static readonly Anim F2Runas = new(61, 17);
    public static readonly Anim Trans23 = new(78, 17);
    public static readonly Anim F3Idle = new(95, 9);
    public static readonly Anim F3Desabar = new(104, 17);
    public static readonly Anim Morte = new(121, 17);
    public const int CaixaL1 = 136, CaixaA1 = 143; public const float CaixaDx1 = 0.0f, CaixaDy1 = -1.5f;
    public const int CaixaL2 = 159, CaixaA2 = 159; public const float CaixaDx2 = -0.5f, CaixaDy2 = 0.5f;
    public const int CaixaL3 = 131, CaixaA3 = 124; public const float CaixaDx3 = 0.5f, CaixaDy3 = -5.0f;
    public const int LacL = 43, LacA = 40, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Natureza";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaEngrenagemPrimeva
{
    public const int L = 160, A = 159, Colunas = 12;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Pistao = new(9, 12);
    public static readonly Anim Trans12 = new(21, 17);
    public static readonly Anim F2Idle = new(38, 9);
    public static readonly Anim F2Engrenagens = new(47, 17);
    public static readonly Anim Trans23 = new(64, 17);
    public static readonly Anim F3Idle = new(81, 9);
    public static readonly Anim F3Arco = new(90, 15);
    public static readonly Anim Trans34 = new(105, 17);
    public static readonly Anim F4Idle = new(122, 9);
    public static readonly Anim F4Sobrecarga = new(131, 17);
    public static readonly Anim Morte = new(148, 17);
    public const int CaixaL1 = 139, CaixaA1 = 146; public const float CaixaDx1 = 9.5f, CaixaDy1 = -6.5f;
    public const int CaixaL2 = 139, CaixaA2 = 133; public const float CaixaDx2 = -2.5f, CaixaDy2 = 0.0f;
    public const int CaixaL3 = 144, CaixaA3 = 127; public const float CaixaDx3 = -1.0f, CaixaDy3 = 0.0f;
    public const int CaixaL4 = 137, CaixaA4 = 144; public const float CaixaDx4 = 0.5f, CaixaDy4 = 0.5f;
    public const int LacL = 40, LacA = 42, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Mecanico";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "golpe4", "morte" };
}

public static class FolhaChagaBifronte
{
    public const int L = 128, A = 128, Colunas = 16;
    public static readonly Anim F1Andar = new(0, 9);
    public static readonly Anim F1Mordida = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Andar = new(43, 9);
    public static readonly Anim F2Cuspe = new(52, 17);
    public static readonly Anim Trans23 = new(69, 17);
    public static readonly Anim F3Idle = new(86, 9);
    public static readonly Anim F3Rugido = new(95, 14);
    public static readonly Anim Morte = new(109, 17);
    public const int CaixaL1 = 124, CaixaA1 = 125; public const float CaixaDx1 = -1.0f, CaixaDy1 = 0.5f;
    public const int CaixaL2 = 117, CaixaA2 = 110; public const float CaixaDx2 = -1.5f, CaixaDy2 = 5.0f;
    public const int CaixaL3 = 108, CaixaA3 = 109; public const float CaixaDx3 = -1.0f, CaixaDy3 = 0.5f;
    public const int LacL = 43, LacA = 32, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Carne";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaSerpenteDeVidro
{
    public const int L = 64, A = 64, Colunas = 32;
    public static readonly Anim CabecaF1 = new(0, 9);
    public static readonly Anim CabecaF2 = new(9, 9);
    public static readonly Anim CabecaF3 = new(18, 9);
    public static readonly Anim Laser = new(27, 9);
    public const int CaixaL1 = 61, CaixaA1 = 61; public const float CaixaDx1 = 0.5f, CaixaDy1 = -0.5f;
    public const int CaixaL2 = 62, CaixaA2 = 63; public const float CaixaDx2 = 0.0f, CaixaDy2 = -0.5f;
    public const int CaixaL3 = 58, CaixaA3 = 62; public const float CaixaDx3 = -1.0f, CaixaDy3 = 0.0f;
    public const int LacL = 31, LacA = 33, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "Celeste";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

public static class FolhaAlmiranteAfogado
{
    public const int L = 159, A = 159, Colunas = 12;
    public static readonly Anim F1Idle = new(0, 9);
    public static readonly Anim F1Canhoes = new(9, 17);
    public static readonly Anim Trans12 = new(26, 17);
    public static readonly Anim F2Idle = new(43, 9);
    public static readonly Anim F2Abordagem = new(52, 17);
    public static readonly Anim Trans23 = new(69, 17);
    public static readonly Anim F3Idle = new(86, 9);
    public static readonly Anim F3Grito = new(95, 17);
    public static readonly Anim Morte = new(112, 17);
    public const int CaixaL1 = 153, CaixaA1 = 157; public const float CaixaDx1 = 0.0f, CaixaDy1 = 1.0f;
    public const int CaixaL2 = 148, CaixaA2 = 140; public const float CaixaDx2 = -0.5f, CaixaDy2 = -0.5f;
    public const int CaixaL3 = 131, CaixaA3 = 122; public const float CaixaDx3 = -1.0f, CaixaDy3 = -1.5f;
    public const int LacL = 42, LacA = 40, LacColunas = 18;
    public static readonly Anim LacaioMover = new(0, 9);
    public static readonly Anim LacaioAtacar = new(9, 9);
    public const string Tema = "MarGelo";
    public static readonly string[] Sons = { "dano", "golpe1", "golpe2", "golpe3", "morte" };
}

