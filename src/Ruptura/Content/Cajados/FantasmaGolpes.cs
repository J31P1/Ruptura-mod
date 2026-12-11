using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Ruptura.Content.Gerados;
using Ruptura.Content.NPCs.Chefes;
using Terraria;
using Terraria.ID;

namespace Ruptura.Content.Cajados;

// 0.8.0k: um golpe para cada grimório. Os 28 golpes originais (um por chefe) continuam nos índices 0 a 27; os golpes
// novos vêm depois (FantasmaG1.cs a FantasmaG7.cs), cada um tirado de um poder da luta do chefe. A Distribuição diz, para
// cada origem, a ordem dos golpes do mais forte para o mais fraco: os grimórios da origem, do mais raro para o mais comum
// (e pela ordem do catálogo), recebem os golpes nessa ordem, então nenhum grimório repete o golpe de outro.
public static partial class FantasmaChefe
{
    sealed class DefG
    {
        public string Chave, Pt, En, DPt, DEn;
        public int C, Rec = 10, Buff, BuffT, Buff2, BuffT2;
        public float Ac = 4f, Empurra, Ergue;
        public Action<Fan, int> Fn;
        public Action<Fan> Fundo, Frente;
        public DefG B(int buff, int t) { Buff = buff; BuffT = t; return this; }
        public DefG B2(int buff, int t) { Buff2 = buff; BuffT2 = t; return this; }
        public DefG Emp(float forca, float cima = 0f) { Empurra = forca; Ergue = cima; return this; }
        public DefG Sobe(float cima) { Ergue = cima; return this; }
        public DefG Fu(Action<Fan> a) { Fundo = a; return this; }
        public DefG Fr(Action<Fan> a) { Frente = a; return this; }
    }

    static readonly string[] ChaveOriginal =
    {
        "ferro.chamas", "mariposa.mergulho", "coro.canone", "escaravelho.duna", "mae.rebobinar", "lanterneira.procissao",
        "sineiro.badalada", "matriarca.nevasca", "leviata.marionete", "cavaleiro.estocada", "espelho.prisma", "carcereiro.prisao",
        "hidra.reacao", "ferreiro.chuva", "chaga.rolar", "micelia.anel", "arauto.sombra", "eclipse.totalidade", "serpente.prisma",
        "colosso.abalo", "almirante.bordada", "engrenagem.serras", "estrela.buraco", "lua.raio", "fiandeiros.bote", "juiz.martelo",
        "teceloa.pontocruz", "primeiro.laco",
    };

    // origem -> golpes, do mais forte para o mais fraco (um para cada grimório da origem)
    static readonly (Origem o, string[] g)[] Distribuicao =
    {
        (Origem.PantanoDeFerrugem, new[] { "ferro.chamas", "ferro.investida", "ferro.parafusos" }),
        (Origem.GeodoUivante, new[] { "coro.canone", "coro.coral", "coro.redemoinho" }),
        (Origem.SonhoAfogado, new[] { "mae.rebobinar", "mae.tempo", "mae.aceleracao" }),
        (Origem.CavaleiroDoLimiar, new[] { "cavaleiro.linha", "cavaleiro.estocada", "cavaleiro.chaves", "cavaleiro.desarme" }),
        (Origem.Lanterneira, new[] { "lanterneira.espada", "lanterneira.procissao", "lanterneira.poder", "lanterneira.garras", "lanterneira.derreter" }),
        (Origem.MasmorraESonhoPreHardmodeTardio, new[] { "lanterneira.esfera", "lanterneira.contra", "lanterneira.varridas", "lanterneira.botes", "lanterneira.sumir" }),
        (Origem.SineiroAfogado, new[] { "sineiro.jorro", "sineiro.badalada", "sineiro.sinonochao", "sineiro.badalofinal" }),
        (Origem.HidraDeFuligem, new[] { "hidra.varredura", "hidra.reacao", "hidra.nova", "hidra.fornalha", "hidra.magma", "hidra.tempestade" }),
        (Origem.FerreiroCego, new[] { "ferreiro.martelada", "ferreiro.chuva", "ferreiro.bigorna" }),
        (Origem.ForjaSemSol, new[] { "ferreiro.rio", "ferreiro.golpe", "ferreiro.investida", "ferreiro.chuvametal", "ferreiro.forjar", "ferreiro.faiscas", "ferreiro.lanca", "ferreiro.mangual" }),
        (Origem.CicatrizCeleste, new[] { "estrela.buraco", "estrela.engolir", "estrela.cometa", "estrela.erupcao", "estrela.poco", "estrela.chuva", "estrela.fragmentos", "espelho.prisma" }),
        (Origem.RainhaMicelia, new[] { "micelia.chapeus", "micelia.anel", "micelia.bomba", "micelia.bufa", "micelia.miasma", "micelia.raizes" }),
        (Origem.ArautoDaCicatriz, new[] { "arauto.muda", "arauto.sombra", "arauto.rasante", "arauto.costura", "arauto.travessia", "arauto.fendas" }),
        (Origem.EclipseVivo, new[] { "eclipse.devorar", "eclipse.totalidade", "eclipse.proeminencias", "eclipse.chicote", "eclipse.calor", "eclipse.olhar" }),
        (Origem.ColossoPetrificado, new[] { "colosso.desabar", "colosso.abalo", "colosso.pisao", "colosso.arremesso", "colosso.runas" }),
        (Origem.FlorestaPetrificada, new[] { "serpente.lente", "serpente.prisma", "serpente.refracao", "serpente.enrolar", "colosso.varrer", "serpente.investida", "colosso.transformacao", "serpente.cacos", "colosso.estatuas" }),
        (Origem.EngrenagemPrimeva, new[] { "engrenagem.sobrecarga", "engrenagem.serras", "engrenagem.prensa", "engrenagem.arcos", "engrenagem.pistoes", "engrenagem.piso", "engrenagem.rajada" }),
        (Origem.Fiandeiros, new[] { "fiandeiros.furia", "fiandeiros.bote", "fiandeiros.roda", "fiandeiros.casulo", "fiandeiros.teia", "fiandeiros.investida", "fiandeiros.agulhas", "fiandeiros.laminas" }),
        (Origem.TearVazio, new[] { "juiz.veredito", "juiz.martelo", "juiz.balanca", "juiz.juri", "juiz.aco", "juiz.tiro", "juiz.magia", "juiz.servos", "lua.raio" }),
        (Origem.TeceloaSemRosto, new[] { "teceloa.apagar", "teceloa.pontocruz", "teceloa.desenho", "teceloa.bastidor", "teceloa.pontoatras", "teceloa.desfazer", "teceloa.puxar", "teceloa.agulhasvivas" }),
        (Origem.PrimeiroFio, new[] { "primeiro.lancadeira", "primeiro.laco", "primeiro.corte", "primeiro.trama", "primeiro.teia", "primeiro.cadeia", "primeiro.novelo", "primeiro.pesponto" }),
    };

    static List<DefG> golpes;
    static Dictionary<string, int> golpeDoItem;

    static List<DefG> Golpes { get { if (golpes == null) Montar(); return golpes; } }

    static void Montar()
    {
        var l = new List<DefG>();
        for (int i = 0; i < 28; i++)
            l.Add(new DefG { Chave = ChaveOriginal[i], C = i, Pt = GolpePt[i], En = GolpeEn[i], DPt = DescPt[i], DEn = DescEn[i], Rec = Recarga[i], Ac = Acertos[i] });
        Novos(l);
        var porChave = new Dictionary<string, int>();
        for (int i = 0; i < l.Count; i++) porChave[l[i].Chave] = i;
        var gi = new Dictionary<string, int>();
        foreach (var (o, chaves) in Distribuicao)
        {
            var lista = new List<DefItem>();
            foreach (DefItem d in Dados.Todos())
                if (d.Familia == Familia.GrimorioOsso && d.Origem == o) lista.Add(d);
            lista.Sort((a, b) => a.Nivel != b.Nivel ? b.Nivel.CompareTo(a.Nivel) : string.CompareOrdinal(a.Id, b.Id));
            for (int k = 0; k < lista.Count; k++)
                gi[lista[k].Id] = porChave.TryGetValue(chaves[k % chaves.Length], out int g) ? g : ChefeDe(o);
        }
        golpes = l;
        golpeDoItem = gi;
    }

    static void Novos(List<DefG> l)
    {
        NovosG1(l);
        NovosG2(l);
        NovosG3(l);
        NovosG4(l);
        NovosG5(l);
        NovosG6(l);
        NovosG7(l);
    }

    static DefG Novo(List<DefG> l, string chave, int c, string pt, string en, string dpt, string den, int rec, float ac, Action<Fan, int> fn)
    {
        var d = new DefG { Chave = chave, C = c, Pt = pt, En = en, DPt = dpt, DEn = den, Rec = rec, Ac = ac, Fn = fn };
        l.Add(d);
        return d;
    }

    // ---- consultas (dicas dos itens e o item que chama)
    public static int GolpeDe(DefItem d)
    {
        if (d == null) return 0;
        if (golpes == null) Montar();
        return golpeDoItem.TryGetValue(d.Id, out int g) ? g : ChefeDe(d.Origem);
    }

    public static int ChefeDoGolpe(int g) { var l = Golpes; return l[Math.Clamp(g, 0, l.Count - 1)].C; }
    public static string NomeGolpe(int g, bool pt) { var d = Golpes[Math.Clamp(g, 0, Golpes.Count - 1)]; return pt ? d.Pt : d.En; }
    public static string DescGolpe(int g, bool pt) { var d = Golpes[Math.Clamp(g, 0, Golpes.Count - 1)]; return pt ? d.DPt : d.DEn; }

    // ==================================================================== peças para montar os golpes novos
    static void Leque(Fan f, Vector2 de, Vector2 dir, int n, float abre, float vel, int spr, float esc, float r, int vida, int tipo = 0, float grav = 0f, float k = 0f)
    {
        float a0 = dir.ToRotation();
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? a0 : a0 + (i / (float)(n - 1) - 0.5f) * abre;
            Bala b = Tiro(f, de, a.ToRotationVector2() * vel, spr, esc, r, vida, tipo);
            b.Grav = grav; b.K = k;
        }
    }

    static void AnelTiros(Fan f, Vector2 c, int n, float vel, int spr, float esc, float r, int vida, float fase = 0f, int tipo = 0, float k = 0f)
    {
        for (int i = 0; i < n; i++)
        {
            Bala b = Tiro(f, c, (fase + i * MathHelper.TwoPi / n).ToRotationVector2() * vel, spr, esc, r, vida, tipo);
            b.K = k;
        }
    }

    // aviso sem dano: anel que pisca
    static Bala Aviso(Fan f, Vector2 p, float raio, Color cor, int vida)
    {
        Bala b = Tiro(f, p, Vector2.Zero, -8, raio, 0f, vida, -2);
        b.Cor = cor;
        return b;
    }

    // onda de choque que abre até `raio` em `vida` ticks
    static Bala Onda(Fan f, Vector2 c, float raio, Color cor, int vida = 16)
    {
        Bala b = Tiro(f, c, Vector2.Zero, -10, 1f, 12f, vida, -3);
        b.Cresce = (raio - 12f) / vida;
        b.Cor = cor;
        return b;
    }

    static Bala Feixe(Fan f, Vector2 a, Vector2 b, float r, Color cor, int vida, float esc = 1f)
    {
        Bala x = Tiro(f, b, Vector2.Zero, -6, esc, r, vida, 19);
        x.Ini = a; x.Cor = cor;
        return x;
    }

    static Bala Relampago(Fan f, Vector2 a, Vector2 b, float r, Color cor, int vida, float esc = 1f)
    {
        Bala x = Tiro(f, b, Vector2.Zero, -13, esc, r, vida, 19);
        x.Ini = a; x.Cor = cor; x.Batidas = Main.rand.Next(1000);
        return x;
    }

    static Bala Fio(Fan f, Vector2 a, Vector2 b, float r, Color cor, int vida, float esc = 1f)
    {
        Bala x = Tiro(f, b, Vector2.Zero, -9, esc, r, vida, 19);
        x.Ini = a; x.Cor = cor;
        return x;
    }

    static Bala Zona(Fan f, Vector2 c, float r, Color cor, int vida)
    {
        Bala b = Tiro(f, c, Vector2.Zero, -11, 1f, r, vida, -4);
        b.Cor = cor;
        return b;
    }

    static Bala Fogo(Fan f, Vector2 p, Color cor, int vida, float esc = 1f)
    {
        Bala b = Tiro(f, p, Vector2.Zero, -12, esc, 18f * esc, vida, -5);
        b.Cor = cor;
        return b;
    }

    static Bala Orbe(Fan f, Vector2 p, Vector2 v, Color cor, float esc, float r, int vida, float k = 0f)
    {
        Bala b = Tiro(f, p, v, -7, esc, r, vida, -6);
        b.Cor = cor; b.K = k;
        return b;
    }

    // coluna que sobe do chão em x (pé no chão perto de y)
    static Bala Coluna(Fan f, float x, float y, float alto, float r, Color cor, int vida, float esc = 1f)
    {
        float chao = ChaoY(x, y - 40f, y);
        return Feixe(f, new Vector2(x, chao), new Vector2(x, chao - alto), r, cor, vida, esc);
    }

    static float Chao(Vector2 p) => ChaoY(p.X, p.Y - 40f, p.Y);

    // feixe que dura enquanto o golpe o renova a cada tick (guardado em f.Ref ou f.Ref2)
    static Bala Manter(ref Bala r, Fan f, Vector2 a, Vector2 b, float raio, Color cor, float esc = 1f, int spr = -6)
    {
        if (r == null || !r.Viva || r.Vida <= 0 || !f.Balas.Contains(r))
        {
            r = Tiro(f, b, Vector2.Zero, spr, esc, raio, 3, 19);
            r.Cor = cor;
        }
        r.Ini = a; r.Pos = b; r.Vida = 3; r.R = raio; r.Esc = esc;
        return r;
    }

    // brilho no AI: Vfx.Glow desenha direto e só vale dentro do desenho, então no AI o brilho vira uma partícula curta
    static void Luz(Vector2 p, Color c, float raio, float k = 1f)
    {
        if (Main.dedServ) return;
        Vfx.Soltar(Vfx.PGlow, p, Vector2.Zero, c * k, raio * 2f, 3, 0f, 1f);
    }

    // fumaça e faíscas do jeito dos golpes antigos
    static void Poeira(Vector2 p, Color cor, int n, float largura = 50f)
    {
        for (int i = 0; i < n; i++)
            Vfx.Soltar(Vfx.PFumaca, p + new Vector2(Main.rand.NextFloat(-largura, largura), -6f), new Vector2(Main.rand.NextFloat(-2.5f, 2.5f), -Main.rand.NextFloat(0.8f, 2.4f)),
                cor * 0.5f, 46f, 42, 1.3f, 0.94f);
    }

    static void Faiscas(Vector2 p, Color cor, int n, float vel = 6f)
    {
        for (int i = 0; i < n; i++)
            Vfx.Soltar(Vfx.PFaisca, p, Main.rand.NextVector2Circular(vel, vel), Color.Lerp(cor, Color.White, Main.rand.NextFloat(0.4f)), Main.rand.NextFloat(8f, 16f), Main.rand.Next(14, 24), 0f, 0.92f);
    }

    // o terrestre corre até x (devolve true se chegou ou bateu)
    static bool Correr(Fan f, float x, float vel)
    {
        float dx = x - f.Pe.X;
        if (Math.Abs(dx) < vel) return true;
        f.Lado = dx > 0 ? 1 : -1;
        f.Andando = true;
        return !Passo(f, Math.Sign(dx) * vel);
    }

    static Vector2 Boca(Fan f, float frente = 0.38f, float alto = -0.05f) => f.Pos + new Vector2(f.Lado * f.Hc * frente, f.Hc * alto);

    static float Rel(Fan f, Vector2 de, Vector2 para, float max = 1.2f)
    {
        float mira = (para - de).ToRotation();
        float rel = MathHelper.WrapAngle(mira - (f.Lado > 0 ? 0f : MathHelper.Pi));
        return Math.Clamp(rel, -max, max) + (f.Lado > 0 ? 0f : MathHelper.Pi);
    }
}
