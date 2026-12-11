// Gerado por tools/jogobase_folhas.py: não editar à mão.
using Ruptura.Content.NPCs.Chefes;

namespace Ruptura.Content.JogoBase;

public static class FolhasJogoBase
{
    public static readonly ParteJogoBase Devorador = new("Devorador", "03_devorador", 48, 48, 42, 23.5f, 24.0f, 0.0f, -11.0f, 2.0f, 90, ("cuspir", new Anim(0, 17), "cuspir"), ("mordida", new Anim(17, 9), "mordida"), ("morte", new Anim(26, 17), ""));
    public static readonly ParteJogoBase Cerebro = new("Cerebro", "04_cerebro", 144, 128, 14, 71.5f, 64.0f, -1.0f, -1.0f, 2.0f, 182, ("ilusao", new Anim(0, 11), "ilusao"), ("pulso", new Anim(11, 17), "pulso"));
    public static readonly ParteJogoBase AbelhaRainha = new("AbelhaRainha", "05_abelha_rainha", 112, 96, 18, 55.5f, 47.5f, 1.0f, 7.0f, 2.0f, 152, ("enxame", new Anim(0, 17), "enxame"), ("ferrao", new Anim(17, 17), "ferrao"), ("morte", new Anim(34, 17), ""));
    public static readonly ParteJogoBase Esqueletron = new("Esqueletron", "06_esqueletron", 64, 80, 32, 32.0f, 39.5f, -1.0f, -1.0f, 2.0f, 132, ("grito", new Anim(0, 17), "grito"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase Deerclops = new("Deerclops", "07_deerclops", 96, 144, 21, 48.0f, 72.0f, 9.0f, 14.0f, 2.0f, 240, ("pisotear", new Anim(0, 17), "pisotear"), ("rugido", new Anim(17, 17), "rugido"), ("morte", new Anim(34, 17), ""));
    public static readonly ParteJogoBase ParedeBoca = new("ParedeBoca", "08_parede", 96, 80, 21, 47.5f, 40.0f, 2.0f, -1.0f, 2.0f, 106, ("rugido", new Anim(0, 17), "rugido"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase ParedeOlho = new("ParedeOlho", "08_parede", 96, 80, 17, 47.5f, 40.0f, 0.0f, -1.0f, 2.0f, 106, ("laser_carga", new Anim(0, 17), "laser"));
    public static readonly ParteJogoBase Retinazer = new("Retinazer", "10_gemeos", 80, 112, 25, 39.5f, 55.5f, 0.0f, -9.0f, 2.0f, 200, ("laser_carga", new Anim(0, 13), "laser_carga"), ("morte", new Anim(13, 17), ""));
    public static readonly ParteJogoBase Spazmatism = new("Spazmatism", "10_gemeos", 80, 112, 25, 39.5f, 56.0f, 0.0f, -10.0f, 2.0f, 200, ("chamas", new Anim(0, 10), "chamas"), ("morte", new Anim(10, 17), ""));
    public static readonly ParteJogoBase Destruidor = new("Destruidor", "11_destruidor", 48, 64, 26, 23.5f, 31.5f, 0.0f, -14.0f, 2.0f, 102, ("laser_carga", new Anim(0, 9), "laser_carga"), ("morte", new Anim(9, 17), ""));
    public static readonly ParteJogoBase Prime = new("Prime", "12_prime", 64, 80, 26, 31.5f, 39.5f, 1.0f, 3.0f, 2.0f, 156, ("grito", new Anim(0, 9), "grito"), ("morte", new Anim(9, 17), ""));
    public static readonly ParteJogoBase Plantera = new("Plantera", "13_plantera", 80, 112, 25, 39.5f, 56.0f, 1.0f, -1.0f, 2.0f, 154, ("espinhos", new Anim(0, 17), "espinhos"), ("mordida", new Anim(17, 17), "mordida"));
    public static readonly ParteJogoBase GolemCabeca = new("GolemCabeca", "14_golem", 80, 80, 17, 39.5f, 39.5f, -1.0f, -6.0f, 2.0f, 118, ("laser_olhos", new Anim(0, 17), "laser_olhos"));
    public static readonly ParteJogoBase GolemCorpo = new("GolemCorpo", "14_golem", 128, 128, 16, 64.0f, 63.5f, -1.0f, 0.0f, 2.0f, 174, ("morte", new Anim(0, 17), ""));
    public static readonly ParteJogoBase Duque = new("Duque", "15_duque", 144, 112, 14, 71.5f, 56.0f, 0.0f, 3.0f, 2.0f, 162, ("investida", new Anim(0, 17), "investida"), ("tornado", new Anim(17, 17), "tornado"), ("morte", new Anim(34, 10), ""));
    public static readonly ParteJogoBase Cultista = new("Cultista", "17_cultista", 64, 80, 32, 32.0f, 40.0f, 0.0f, 1.0f, 1.0f, 64, ("conjurar", new Anim(0, 17), "conjurar"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase ArvoreLamento = new("ArvoreLamento", "arvore_lamento", 176, 128, 11, 88.0f, 63.5f, 0.0f, 3.0f, 2.0f, 188, ("galhos", new Anim(0, 17), "galhos"), ("morte", new Anim(17, 9), ""));
    public static readonly ParteJogoBase AboboraRei = new("AboboraRei", "abobora_rei", 64, 80, 32, 31.5f, 39.5f, 0.0f, 0.0f, 2.0f, 114, ("chamas", new Anim(0, 17), "chamas"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase PinheiroGrito = new("PinheiroGrito", "pinheiro_sempre_grito", 144, 128, 14, 71.5f, 64.0f, -1.0f, -1.0f, 2.0f, 190, ("enfeites", new Anim(0, 17), "enfeites"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase RainhaGelo = new("RainhaGelo", "rainha_gelo", 176, 144, 11, 87.5f, 72.0f, 0.0f, -1.0f, 2.0f, 210, ("nevasca", new Anim(0, 17), "nevasca"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase PapaiNoelNK1 = new("PapaiNoelNK1", "papai_noel_nk1", 96, 112, 21, 47.5f, 56.0f, 0.0f, 0.0f, 2.0f, 160, ("metralha", new Anim(0, 17), "metralha"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase DiscoMarciano = new("DiscoMarciano", "disco_marciano", 144, 64, 14, 71.5f, 31.5f, 0.0f, -1.0f, 2.0f, 96, ("raio", new Anim(0, 17), "raio"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase PilarVortex = new("PilarVortex", "", 128, 256, 16, 63.5f, 128.0f, 0.0f, 0.0f, 2.0f, 364, ("morte", new Anim(0, 17), ""));
    public static readonly ParteJogoBase PilarPoeira = new("PilarPoeira", "", 128, 256, 16, 63.5f, 128.0f, 0.0f, 0.0f, 2.0f, 364, ("morte", new Anim(0, 17), ""));
    public static readonly ParteJogoBase PilarNebulosa = new("PilarNebulosa", "", 128, 256, 16, 63.5f, 128.0f, 0.0f, 0.0f, 2.0f, 364, ("morte", new Anim(0, 17), ""));
    public static readonly ParteJogoBase PilarSolar = new("PilarSolar", "", 128, 256, 16, 63.5f, 128.0f, 0.0f, 0.0f, 2.0f, 364, ("morte", new Anim(0, 17), ""));
    public static readonly ParteJogoBase Betsy = new("Betsy", "betsy", 192, 112, 10, 96.0f, 55.5f, -9.0f, 6.0f, 2.0f, 170, ("sopro", new Anim(0, 17), "sopro"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase MagoNegro = new("MagoNegro", "mago_negro", 64, 48, 32, 32.0f, 23.5f, -10.0f, 13.0f, 2.0f, 108, ("conjurar", new Anim(0, 17), "conjurar"), ("morte", new Anim(17, 17), ""));
    public static readonly ParteJogoBase Ogro = new("Ogro", "ogro", 96, 96, 21, 47.5f, 48.0f, -1.0f, 23.0f, 2.0f, 174, ("porrete", new Anim(0, 17), "porrete"), ("morte", new Anim(17, 17), ""));
}
