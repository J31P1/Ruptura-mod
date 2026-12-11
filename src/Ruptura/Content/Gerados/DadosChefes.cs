using System.Collections.Generic;

namespace Ruptura.Content.Gerados;

// Drops feitos à mão dos chefes 17 a 27 (ícones do lote D01). Mesmo formato das linhas geradas;
// não entram no gerador para não mudar a numeração do catálogo.
public static partial class Dados
{
    public static readonly DefItem[] Chefes =
    {
        // Mariposa da Vela Morta (estágio 1): espadas de asa de cera e cajados de pó de mariposa
        new("D0101", 6, 4, 0, 7, 1, 11, 23, 10, 15, 22, 5.0f, 0.0f, 0, 1, 4500, 0, 0, 0, ""),
        new("D0102", 6, 4, 0, 7, 2, 0, 23, 33, 17, 22, 5.5f, 0.0f, 0, 2, 7500, 0, 0, 0, ""),
        new("D0103", 6, 7, 0, 18, 1, 3, 21, 2, 16, 26, 3.0f, 10.0f, 6, 1, 4500, 0, 0, 0, ""),
        new("D0104", 6, 7, 0, 18, 2, 11, 9, 23, 18, 26, 3.0f, 10.5f, 7, 2, 7500, 0, 0, 0, ""),
        // Escaravelho das Areias Tecidas (estágio 2): chicotes de fio de areia e escudos de carapaça
        new("D0105", 7, 8, 0, 28, 1, 0, 21, 26, 18, 30, 2.0f, 4.0f, 0, 2, 9000, 0, 0, 0, ""),
        new("D0106", 7, 8, 0, 28, 2, 16, 5, 34, 21, 30, 2.5f, 4.2f, 0, 3, 15000, 0, 0, 0, ""),
        new("D0107", 7, 2, 4, 34, 1, 4, 19, 25, 0, 0, 0.0f, 0.0f, 0, 2, 9000, 3, 0, 0, ""),
        new("D0108", 7, 2, 4, 34, 2, 4, 27, 19, 0, 0, 0.0f, 0.0f, 0, 3, 15000, 4, 0, 0, ""),
        // Matriarca da Geada Muda (estágio 4): lanças de presa de lobo e arcos de gelo mudo (ícones do lote D01)
        new("D0109", 13, 0, 0, 5, 1, 3, 24, 21, 33, 26, 5.0f, 13.0f, 0, 3, 18000, 0, 0, 0, ""),
        new("D0110", 13, 4, 0, 12, 1, 2, 27, 24, 30, 24, 5.0f, 0.0f, 0, 3, 18000, 0, 0, 0, ""),
        new("D0111", 13, 6, 0, 16, 1, 15, 24, 2, 21, 24, 2.0f, 9.0f, 0, 3, 18000, 0, 0, 0, ""),
        new("D0112", 13, 6, 0, 16, 2, 20, 27, 24, 25, 22, 2.0f, 10.0f, 0, 4, 30000, 0, 0, 0, ""),
        // Leviatã de Cordas (estágio 3/4): ioiôs de corda de marionete e arpões de osso de peixe (ícones do lote D02)
        new("D0201", 14, 5, 0, 15, 1, 0, 26, 21, 22, 25, 3.0f, 16.0f, 0, 3, 15000, 0, 0, 0, ""),
        new("D0202", 14, 5, 0, 15, 2, 20, 28, 26, 26, 25, 3.0f, 16.0f, 0, 4, 26000, 0, 0, 0, ""),
        new("D0203", 14, 6, 0, 16, 1, 15, 1, 26, 19, 24, 2.0f, 9.0f, 0, 3, 15000, 0, 0, 0, ""),
        new("D0204", 14, 0, 0, 5, 1, 3, 26, 18, 30, 26, 5.0f, 13.0f, 0, 3, 15000, 0, 0, 0, ""),
        // A Rainha Espelho (estágio 6): rapieiras de vidro e espelhos de mão (ícones do lote D02)
        new("D0205", 19, 4, 0, 7, 1, 2, 27, 21, 50, 18, 4.5f, 0.0f, 0, 5, 50000, 0, 0, 0, ""),
        new("D0206", 19, 2, 0, 7, 2, 5, 28, 19, 58, 20, 5.0f, 0.0f, 0, 6, 80000, 0, 0, 0, ""),
        new("D0207", 19, 7, 0, 20, 1, 0, 0, 27, 46, 22, 3.0f, 11.0f, 10, 5, 50000, 0, 0, 0, ""),
        new("D0208", 19, 7, 4, 35, 2, 4, 16, 27, 0, 0, 0.0f, 0.0f, 0, 6, 80000, 4, 0, 0, ""),
        // O Carcereiro do Véu (estágio 6): manguais de luz presa e amuletos de chave (ícones do lote D02)
        new("D0209", 20, 2, 0, 11, 1, 3, 26, 21, 62, 40, 7.0f, 14.0f, 0, 6, 70000, 0, 0, 0, ""),
        new("D0210", 20, 4, 0, 11, 2, 20, 5, 26, 70, 38, 7.5f, 15.0f, 0, 7, 100000, 0, 0, 0, ""),
        new("D0211", 20, 8, 4, 29, 1, 0, 17, 21, 0, 0, 0.0f, 0.0f, 0, 6, 70000, 2, 0, 0, ""),
        new("D0212", 20, 2, 4, 29, 2, 4, 7, 19, 0, 0, 0.0f, 0.0f, 0, 7, 100000, 4, 0, 0, ""),
        // A Chaga Bifronte (estágio 7): lâmina, cetro e bacamarte das duas chagas (ícones livres dos lotes da V4)
        new("D0301", 26, 4, 0, 7, 1, 0, 23, 18, 60, 22, 5.0f, 0.0f, 0, 5, 90000, 0, 0, 0, ""),
        new("D0302", 26, 7, 0, 18, 2, 3, 2, 23, 71, 26, 3.0f, 10.5f, 12, 6, 150000, 0, 0, 0, ""),
        new("D0303", 26, 6, 0, 17, 1, 2, 3, 22, 37, 22, 2.0f, 10.0f, 0, 5, 90000, 0, 0, 0, ""),
        new("D0304", 26, 3, 4, 31, 2, 4, 16, 23, 0, 0, 0.0f, 0.0f, 0, 6, 150000, 4, 0, 0, ""),
        // A Serpente de Vidro (estágio 8): presa, arco e caco de vidro vivo
        new("D0305", 27, 4, 0, 12, 1, 0, 27, 1, 77, 24, 5.0f, 0.0f, 0, 7, 120000, 0, 0, 0, ""),
        new("D0306", 27, 6, 0, 16, 2, 15, 0, 27, 60, 22, 2.0f, 10.0f, 0, 8, 200000, 0, 0, 0, ""),
        new("D0307", 27, 0, 0, 1, 1, 2, 2, 32, 48, 15, 2.0f, 12.5f, 0, 7, 120000, 0, 0, 0, ""),
        new("D0308", 27, 0, 4, 35, 2, 5, 28, 29, 0, 0, 0.0f, 0.0f, 0, 8, 200000, 3, 0, 0, ""),
        // O Almirante Afogado (estágio 9): canhão, sabre, diário de bordo e escudo da nau
        new("D0309", 28, 6, 0, 17, 2, 3, 3, 39, 79, 28, 4.0f, 11.0f, 0, 9, 250000, 0, 0, 0, ""),
        new("D0310", 28, 2, 0, 8, 1, 0, 21, 31, 137, 32, 7.0f, 0.0f, 0, 8, 150000, 0, 0, 0, ""),
        new("D0311", 28, 1, 0, 23, 1, 1, 17, 18, 70, 20, 2.0f, 10.0f, 0, 8, 150000, 0, 0, 0, ""),
        new("D0312", 28, 2, 4, 34, 2, 4, 19, 25, 0, 0, 0.0f, 0.0f, 0, 9, 250000, 9, 0, 0, ""),
        // Materiais de chefe (ícones feitos à mão, tools/mat_chefes.py): os chefes acima não tinham material próprio,
        // então as armas deles não tinham receita. O do Senhor da Lua Restaurado é o Fio Lunar (item à parte).
        new("D0401", 6, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 1, 4500, 0, 0, 0, ""),
        new("D0402", 7, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 2, 9000, 0, 0, 0, ""),
        new("D0403", 13, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 3, 18000, 0, 0, 0, ""),
        new("D0404", 14, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 3, 15000, 0, 0, 0, ""),
        new("D0405", 19, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 5, 50000, 0, 0, 0, ""),
        new("D0406", 20, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 6, 70000, 0, 0, 0, ""),
        new("D0407", 26, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 5, 90000, 0, 0, 0, ""),
        new("D0408", 27, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 7, 120000, 0, 0, 0, ""),
        new("D0409", 28, 9, 9, 0, 1, -1, -1, -1, 0, 0, 0.0f, 0.0f, 0, 8, 150000, 0, 0, 0, ""),
        // Senhor da Lua Restaurado (estágio 6): uma arma lunar por classe (ícones do lote L01), todas assinaturas
        new("L0101", 8, 4, 0, 7, 2, 3, 27, 4, 230, 18, 6.0f, 0.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0102", 8, 4, 0, 12, 2, 0, 31, 26, 210, 22, 6.0f, 0.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0103", 8, 6, 0, 16, 2, 2, 2, 37, 120, 14, 2.5f, 13.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0104", 8, 7, 0, 18, 2, 6, 4, 39, 140, 16, 3.0f, 12.0f, 14, 10, 500000, 0, 0, 0, ""),
        new("L0105", 8, 3, 0, 24, 2, 0, 6, 34, 150, 20, 3.0f, 11.0f, 12, 10, 500000, 0, 0, 0, ""),
        new("L0106", 8, 8, 0, 28, 2, 16, 5, 17, 190, 26, 2.5f, 5.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0107", 8, 5, 0, 15, 2, 21, 16, 4, 200, 25, 3.0f, 17.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0108", 8, 0, 0, 3, 2, 2, 0, 34, 180, 16, 4.0f, 13.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0109", 8, 1, 0, 13, 2, 1, 17, 18, 210, 24, 6.0f, 0.0f, 0, 10, 500000, 0, 0, 0, ""),
        new("L0110", 8, 2, 0, 10, 2, 3, 31, 19, 260, 32, 9.0f, 0.0f, 0, 10, 500000, 0, 0, 0, ""),
    };

    public static IEnumerable<DefItem> Todos()
    {
        foreach (DefItem d in V1) yield return d;
        foreach (DefItem d in V2) yield return d;
        foreach (DefItem d in V3) yield return d;
        foreach (DefItem d in V4) yield return d;
        foreach (DefItem d in V5) yield return d;
        foreach (DefItem d in Chefes) yield return d;
    }
}
