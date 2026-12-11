// Só existe na versão de teste (símbolo RUPTURA_TESTE): a versão final é compilada sem este comando.
#if RUPTURA_TESTE
using System;
using Ruptura.Common.Systems;
using Ruptura.Content.Items.Consumables;
using Ruptura.Content.Items.Materials;
using Ruptura.Content.Items.Tools;
using Ruptura.Content.Items.Weapons;
using Ruptura.Content.NPCs.Chefes.Itens;
using Ruptura.Content.Subworlds;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Ruptura.Common.Commands;

// /ruptura: mostra o que o teste técnico precisa saber (modo de jogo, jogadores, dimensão, FPS).
public class DiagnosticoCommand : ModCommand
{
    public override CommandType Type => CommandType.Chat;

    public override string Command => "ruptura";

    public override string Description => "Diagnóstico do teste técnico do Ruptura (\"/ruptura itens\" dá o kit; \"/ruptura chefes\" dá as invocações; \"/ruptura lua\" ergue o Senhor da Lua Restaurado; \"/ruptura modo ruptura\" muda a dificuldade; \"/ruptura catalogo ladino\" dá itens do catálogo; \"/ruptura gerar cicatriz|bigorna|chuva|forja|floresta|tear\" cria os biomas; \"/ruptura c <chefe>\" chama qualquer chefe; \"/ruptura deus\" deixa imune; \"/ruptura f <n>\" muda a fase; \"/ruptura templo sonho|forja|tear\" cria um templo do céu; \"/ruptura evento noite|chuva|fuligem|parar\" mexe nos eventos de clima; \"/ruptura veu\" desfaz os Selos do Véu da dimensão)";

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (args.Length > 1 && args[0] == "golpe")
        {
            string[] nomes = { "", "", "acoite", "agarrar", "ecos", "raio", "olhos", "esferas", "rajada", "mortal", "coroa", "grade", "supernova", "cthulhu", "prisma", "cortes" };
            int g = Array.IndexOf(nomes, args[1].ToLowerInvariant());
            if (g < 0 && !int.TryParse(args[1], out g))
                g = -1;
            for (int i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].ModNPC is global::Ruptura.Content.NPCs.Chefes.LuaRestaurada.SenhorDaLuaRestaurado s)
                    s.ForcarGolpe(g);
            caller.Reply("Golpe " + g, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura gerar pantano|geodo": cria o bioma onde o jogador está (para testar em mundos já criados)
        if (args.Length > 0 && args[0] == "gerar")
        {
            var p = caller.Player;
            int tx = (int)(p.Center.X / 16f), ty = (int)(p.Center.Y / 16f);
            string qual = args.Length > 1 ? args[1].ToLowerInvariant() : "pantano";
            if (qual.StartsWith("cica"))
            {
                var r = BiomasV3GenSystem.GerarCicatriz();
                BiomasV3GenSystem.CicatrizGerada = true;
                caller.Reply($"Cicatriz Celeste criada no céu, entre x={r.X} e x={r.Right} (você está em x={tx}).", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("tear"))
            {
                var r = TearVazioGenSystem.Gerar();
                TearVazioGenSystem.TearGerado = true;
                caller.Reply(r.Width > 0 ? $"Tear Vazio tecido no céu, entre x={r.X} e x={r.Right}, altura y={r.Y} a {r.Bottom} (você está em x={tx}, y={ty})." : "Não deu para tecer o Tear Vazio.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("flor"))
            {
                var r = BiomasV4GenSystem.GerarFloresta(tx);
                BiomasV4GenSystem.FlorestaGerada = true;
                caller.Reply(r.Width > 0 ? $"Floresta Petrificada criada em volta de você, entre x={r.X} e x={r.Right}." : "Não deu para criar a Floresta aqui.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("bigo"))
            {
                Content.Biomas.BigornaRachada.Colocar(tx + 2, ty - 1);
                WorldGen.RangeFrame(tx, ty - 3, tx + 6, ty + 3);
                caller.Reply("Bigorna Rachada posta do seu lado.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("chuva"))
            {
                Content.Biomas.ChuvaDeEstilhacos.Iniciar();
                caller.Reply("Chuva de Estilhaços iniciada (só cai dentro da Cicatriz).", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("forja"))
            {
                if (SubworldLoader.IsActive<ForjaSemSol>()) SubworldLoader.Exit();
                else Dimensoes.Entrar<ForjaSemSol>();
            }
            else if (qual.StartsWith("obra"))
            {
                // "/ruptura gerar obra cabana|santuario|cemiterio|agulha|altar|torre|consumida|arvore": ergue a obra 40 blocos à direita
                string nome = args.Length > 2 ? args[2].ToLowerInvariant() : "cabana";
                string r = global::Ruptura.Common.Historia.EstruturasHistoria.ConstruirAqui(nome, tx + 40);
                caller.Reply($"Obra \"{nome}\" 40 blocos à direita: {r}.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else if (qual.StartsWith("geo"))
            {
                bool ok = BiomasGenSystem.GerarGeodo(tx, ty, true);
                caller.Reply(ok ? "Geodo Uivante aberto em volta de você." : "Perto demais da borda do mundo.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            else
            {
                BiomasGenSystem.GerarPantano(tx, 200);
                caller.Reply("Pântano de Ferrugem criado em volta de você (200 blocos de largura).", Microsoft.Xna.Framework.Graphics.Color.Orange);
            }
            return;
        }

        // "/ruptura dificil" liga e desliga o modo difícil, para ver a ruptura do céu abrir sem matar a Parede de Carne
        if (args.Length > 0 && args[0] == "dificil")
        {
            Main.hardMode = !Main.hardMode;
            caller.Reply("Modo difícil: " + Main.hardMode + " (" + global::Ruptura.Common.Systems.RupturaNoCeu.Diagnostico() + ")", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura corta 0|1": a cabeça roxa (0) ou rubra (1) da Chaga cai na hora; "corta 2": a primeira metade da Chaga morre.
        if (args.Length > 0 && args[0] == "corta")
        {
            int lado = args.Length > 1 && int.TryParse(args[1], out int l) ? l : 0;
            int cabeca = ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.ChagaBifronte.CabecaDaChaga>();
            int chaga = ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.ChagaBifronte.ChagaBifronte>();
            bool feito = false;
            for (int i = 0; i < Main.maxNPCs && !feito; i++)
            {
                NPC n = Main.npc[i];
                if (!n.active) continue;
                if (lado < 2 && n.type == cabeca && (int)n.ai[1] == lado) { n.StrikeInstantKill(); feito = true; }
                else if (lado >= 2 && n.type == chaga && n.ModNPC is global::Ruptura.Content.NPCs.Chefes.ChagaBifronte.ChagaBifronte cb && cb.Metade >= 0)
                { n.StrikeInstantKill(); feito = true; }
            }
            caller.Reply(feito ? "Cortado." : "Nada para cortar.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // 0.8.0: "/ruptura fendas" dá as três Fendas e as três chaves e libera a Forja e o Tear (chefe mecânico e Senhor da
        // Lua contam como vencidos); "/ruptura ancora sonho|forja|tear" leva até o ponto de ancoragem
        // 0.8.0: "/ruptura noturnos" põe os 10 mobs noturnos em volta do jogador, para conferir sprite e comportamento
        if (args.Length > 0 && args[0] == "noturnos")
        {
            string[] nomes = { "EsqueletoArqueiro", "CorujaAgourenta", "LanterneiroPerdido", "AndarilhoDasDunas", "EsqueletoGelido",
                "SapoLanterna", "CaranguejoCranio", "CarnicalPutrido", "SanguessugaAndante", "MariposaDeEsporos" };
            int k = 0;
            foreach (string n in nomes)
            {
                if (!ModContent.TryFind<ModNPC>("Ruptura", n, out var m)) continue;
                int lado = k % 2 == 0 ? 1 : -1;
                NPC.NewNPC(caller.Player.GetSource_FromThis(), (int)caller.Player.Center.X + lado * (160 + 48 * (k / 2)), (int)caller.Player.Center.Y - 40, m.Type);
                k++;
            }
            caller.Reply("Mobs noturnos: " + k, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        if (args.Length > 0 && args[0] == "fendas")
        {
            Player p = caller.Player;
            var fonte = p.GetSource_FromThis();
            p.QuickSpawnItem(fonte, ModContent.ItemType<global::Ruptura.Content.Fendas.FendaDoSonhoItem>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<global::Ruptura.Content.Fendas.FendaDaForjaItem>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<global::Ruptura.Content.Fendas.FendaDoTearItem>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<ChaveDoPoco>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<global::Ruptura.Content.Fendas.BrasaEterna>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<global::Ruptura.Content.Fendas.NoveloDoVeu>(), 1);
            NPC.downedMechBossAny = NPC.downedMechBoss1 = true;
            NPC.downedMoonlord = true;
            caller.Reply("Fendas e chaves entregues. Poço posto: " + global::Ruptura.Content.Fendas.FendasSystem.PocoPosto
                + ", pedestal posto: " + global::Ruptura.Content.Fendas.FendasSystem.PedestalPosto, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        // 0.8.0f: "/ruptura fendaaqui sonho|forja|tear" põe a Fenda pelo código, ao lado do jogador, para testar abrir e entrar
        // 0.8.0g: "/ruptura dia" põe meio-dia, para enxergar nos testes
        if (args.Length > 0 && args[0] == "dia")
        {
            Main.dayTime = true;
            Main.time = 27000;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
            caller.Reply("Meio-dia.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        if (args.Length > 0 && args[0] == "fendaaqui")
        {
            string qual = args.Length > 1 ? args[1] : "sonho";
            int tipo = qual == "forja" ? ModContent.TileType<global::Ruptura.Content.Fendas.FendaDaForja>()
                : qual == "tear" ? ModContent.TileType<global::Ruptura.Content.Fendas.FendaDoTear>()
                : ModContent.TileType<global::Ruptura.Content.Fendas.FendaDoSonho>();
            Player p = caller.Player;
            int x0 = (int)(p.Center.X / 16f) + (p.direction > 0 ? 2 : -global::Ruptura.Content.Fendas.FendaBase.Largura - 2);
            int y0 = (int)(p.Bottom.Y / 16f) - global::Ruptura.Content.Fendas.FendaBase.Altura;
            global::Ruptura.Content.Fendas.FendaBase.Colocar(tipo, x0, y0, TileID.Stone);
            WorldGen.SquareTileFrame(x0, y0 + global::Ruptura.Content.Fendas.FendaBase.Altura, true);
            if (Main.netMode != NetmodeID.SinglePlayer) NetMessage.SendTileSquare(-1, x0, y0, global::Ruptura.Content.Fendas.FendaBase.Largura, global::Ruptura.Content.Fendas.FendaBase.Altura + 1);
            bool perto = TileLoader.GetTile(tipo) is global::Ruptura.Content.Fendas.FendaBase f
                && f.PertoDaAncora(new Terraria.DataStructures.Point16(x0, y0));
            caller.Reply("Fenda " + qual + " posta em " + x0 + ", " + y0 + "; perto da âncora: " + perto, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        // 0.8.0j: "/ruptura templo sonho|forja|tear" desenha o templo da dimensão no alto do céu, em cima do jogador
        // (sem apagar nada que já esteja lá), e leva o jogador para o lado do altar
        if (args.Length > 0 && args[0] == "templo")
        {
            string qual = args.Length > 1 ? args[1] : "sonho";
            var d = qual == "forja" ? global::Ruptura.Content.Fendas.Destino.Forja
                : qual == "tear" ? global::Ruptura.Content.Fendas.Destino.Tear
                : global::Ruptura.Content.Fendas.Destino.Sonho;
            int W = global::Ruptura.Content.Templos.ModeloTemplo.Largura, H = global::Ruptura.Content.Templos.ModeloTemplo.Altura;
            Player p = caller.Player;
            int x0 = (int)(p.Center.X / 16f) - global::Ruptura.Content.Templos.ModeloTemplo.AltarX - 3;
            x0 = Math.Max(60, Math.Min(x0, Main.maxTilesX - 60 - W));
            int y0 = 50;
            var (ax, ay) = global::Ruptura.Content.Templos.TemplosDoCeu.Estampar(x0, y0, d, true);
            WorldGen.RangeFrame(x0 - 2, y0 - 2, x0 + W + 2, y0 + H + 2);
            int chao = ay + global::Ruptura.Content.Fendas.AltarDaFenda.Altura;
            p.Teleport(new Microsoft.Xna.Framework.Vector2((ax + 8) * 16, chao * 16 - 44), 1);
            caller.Reply("Templo " + qual + " em " + x0 + ", " + y0 + "; altar em " + ax + ", " + ay, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        if (args.Length > 1 && args[0] == "ancora")
        {
            int tipo = args[1] == "sonho" ? ModContent.TileType<global::Ruptura.Content.Fendas.PocoAfogado>()
                : args[1] == "forja" ? ModContent.TileType<global::Ruptura.Content.Biomas.BigornaRachada>()
                : ModContent.TileType<global::Ruptura.Content.Fendas.PedestalDoRasgo>();
            for (int x = 10; x < Main.maxTilesX - 10; x++)
                for (int y = 10; y < Main.maxTilesY - 10; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && t.TileType == tipo && t.TileFrameX == 0 && t.TileFrameY == 0)
                    {
                        // 0.8.0h: a âncora mudou de tamanho; refaz a do mundo de teste com a medida nova (a Bigorna fica)
                        if (args[1] != "forja")
                        {
                            int alt = global::Ruptura.Content.Fendas.AncoraFenda.Altura;
                            bool antiga = !Main.tile[x, y + alt - 1].HasTile || Main.tile[x, y + alt - 1].TileType != tipo;
                            if (antiga)
                            {
                                int yb = y + 2; // a antiga tinha 2 de altura: o chão fica embaixo dela
                                for (int xx = x; xx < x + 3; xx++)
                                    for (int yy = y; yy < yb; yy++)
                                        if (Main.tile[xx, yy].TileType == tipo) Main.tile[xx, yy].ClearTile();
                                for (int xx = x - 1; xx <= x + global::Ruptura.Content.Fendas.AncoraFenda.Largura; xx++)
                                    for (int yy = yb - alt - 1; yy < yb; yy++)
                                        if (!Main.tileFrameImportant[Main.tile[xx, yy].TileType]) Main.tile[xx, yy].ClearTile();
                                global::Ruptura.Content.Fendas.AncoraFenda.Colocar(tipo, x, yb - alt, TileID.Stone);
                                WorldGen.RangeFrame(x - 2, yb - alt - 2, x + 8, yb + 2);
                                y = yb - alt;
                            }
                        }
                        caller.Player.Teleport(new Microsoft.Xna.Framework.Vector2((x + 7) * 16, (y - 1) * 16), 1);
                        caller.Reply("Âncora em " + x + ", " + y, Microsoft.Xna.Framework.Graphics.Color.Orange);
                        return;
                    }
                }
            caller.Reply("Âncora não encontrada.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        // 0.8.0: "/ruptura cidade" marca o Olho de Cthulhu como vencido e traz o Cartógrafo para perto, para testar o NPC
        if (args.Length > 0 && args[0] == "cidade")
        {
            NPC.downedBoss1 = true;
            int tipo = ModContent.NPCType<global::Ruptura.Content.NPCs.Cidade.Cartografo>();
            int achado = NPC.FindFirstNPC(tipo);
            if (achado < 0)
                NPC.NewNPC(caller.Player.GetSource_FromThis(), (int)caller.Player.Center.X + 48, (int)caller.Player.Bottom.Y, tipo);
            else
            {
                // traz o que já existe para o lado do jogador, para dar para conversar
                NPC n = Main.npc[achado];
                n.Bottom = caller.Player.Bottom + new Microsoft.Xna.Framework.Vector2(48f, 0f);
                n.velocity = Microsoft.Xna.Framework.Vector2.Zero;
                n.netUpdate = true;
            }
            // abre a conversa com ele direto, para testar a fala, os botões e a loja sem precisar alcançá-lo
            int alvo = NPC.FindFirstNPC(tipo);
            if (alvo >= 0)
                caller.Player.SetTalkNPC(alvo);
            caller.Reply("Olho vencido; Cartógrafo: " + NPC.AnyNPCs(tipo), Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        if (args.Length > 0 && args[0] == "deus")
        {
            global::Ruptura.Common.Players.DeusTeste.Ativo = !global::Ruptura.Common.Players.DeusTeste.Ativo;
            caller.Reply("Imune: " + global::Ruptura.Common.Players.DeusTeste.Ativo, Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        if (args.Length > 0 && args[0] == "menu")
        {
            caller.Reply("Menu: " + global::Ruptura.Common.Menu.RupturaMenu.Diagnostico(), Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // Só no teste técnico: "/ruptura itens" entrega o kit de teste, sem precisar craftar.
        if (args.Length > 0 && args[0] == "itens")
        {
            var p = caller.Player;
            var fonte = p.GetSource_FromThis();
            p.QuickSpawnItem(fonte, ModContent.ItemType<ChaveDoPoco>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<IscaDeSucata>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<FacaDeFerrugem>(), 1);
            p.QuickSpawnItem(fonte, ModContent.ItemType<SucataViva>(), 20);
            p.QuickSpawnItem(fonte, ItemID.HealingPotion, 15);
            caller.Reply("Kit de teste entregue.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura cajados [1-28]", "/ruptura espadas", "/ruptura reliquias": os itens novos da 0.7.1, sem craftar
        if (args.Length > 0 && (args[0] == "cajados" || args[0] == "espadas" || args[0] == "reliquias"))
        {
            var p = caller.Player;
            var fonte = p.GetSource_FromThis();
            int n = 0;
            if (args[0] == "cajados")
            {
                int de = 0, ate = 27;
                if (args.Length > 1 && int.TryParse(args[1], out int um)) de = ate = Math.Clamp(um - 1, 0, 27);
                for (int i = de; i <= ate; i++) { int t = global::Ruptura.Content.Cajados.Cajados.Tipo(i); if (t > 0) { p.QuickSpawnItem(fonte, t, 1); n++; } }
            }
            else if (args[0] == "espadas")
                for (int i = 0; i < global::Ruptura.Content.Espadas.Espadas.Total; i++) { int t = global::Ruptura.Content.Espadas.Espadas.Tipo(i); if (t > 0) { p.QuickSpawnItem(fonte, t, 1); n++; } }
            else
                for (int i = 0; i < global::Ruptura.Content.Reliquias.Reliquias.Total; i++) { int t = global::Ruptura.Content.Reliquias.Reliquias.Tipo(i); if (t > 0) { p.QuickSpawnItem(fonte, t, 1); n++; } }
            caller.Reply($"{args[0]}: {n} entregues.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura chefes": as quatro invocações novas (3 de cada) e poções, para testar os chefes sem craftar.
        if (args.Length > 0 && args[0] == "chefes")
        {
            var p = caller.Player;
            var fonte = p.GetSource_FromThis();
            p.QuickSpawnItem(fonte, ModContent.ItemType<SinoDeQuartzo>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<OlhoDaMareParada>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<VelaApagada>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<OvoDeEscaravelho>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<LanternaChifruda>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<SinoSubmerso>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<FechaduraDoLimiar>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<CristalDoSilencio>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<AnzolDeCordas>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<OvoDeFuligem>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<BrasaCega>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<CoroaDeEsporos>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<EspelhoRachado>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<AlgemaDeLuz>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<ChaveDoVeu>(), 5);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoArauto>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoEclipse>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoColosso>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoEngrenagem>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoChaga>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoSerpente>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<MedalhaoAlmirante>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<EstrelaMordida>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<FusoGemeo>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<IntimacaoDePorcelana>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<RostoDeIlvane>(), 3);
            p.QuickSpawnItem(fonte, ModContent.ItemType<PontaDoPrimeiroFio>(), 3);
            p.QuickSpawnItem(fonte, ItemID.HealingPotion, 15);
            caller.Reply("Invocações entregues. Sino: subsolo. Olho: praia ou Sonho Afogado. Vela: superfície à noite. Ovo: deserto subterrâneo. " +
                "Lanterna: Masmorra. Sino Submerso: praia. Fechadura: superfície à noite. Cristal: neve. Anzol: oceano. Ovo de Fuligem: espaço (após um mecânico). Brasa Cega: Submundo (após os 3 mecânicos). Coroa de Esporos: bioma de cogumelos. Espelho: Sagrado. Algema: Masmorra (após um mecânico). Medalhões da V4: Arauto no céu e Serpente no Sagrado subterrâneo (após a Plantera), Eclipse durante um eclipse, Chaga na Corrupção ou Carmesim (após os 3 mecânicos), Colosso na selva e Almirante na praia (após o Golem), Engrenagem no Submundo (após o Colosso). Estrela Mordida: céu ou Cicatriz (após o Cultista). Fuso Gêmeo, Intimação, Rosto de Ilvane e Ponta do Primeiro Fio: Tear Vazio ou alto do céu (após o Senhor da Lua, um depois do outro). Para testar sem condição: /ruptura c <nome> (sem nome, mostra a lista).",
                Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura cx": liga ou desliga o desenho das caixas de acerto e dos pontos de onde os ataques saem.
        if (args.Length > 0 && args[0] == "cx")
        {
            global::Ruptura.Content.NPCs.Chefes.Vfx.Depurar = !global::Ruptura.Content.NPCs.Chefes.Vfx.Depurar;
            caller.Reply(global::Ruptura.Content.NPCs.Chefes.Vfx.Depurar
                ? "Caixas ligadas: vermelho machuca ao toque, verde só leva dano, amarelo são projéteis, X rosa é de onde o ataque sai."
                : "Caixas desligadas.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura c <chefe>": chama um chefe do Hardmode do seu lado, sem item e sem condição (hid, fer, car, mic, esp, ara, ecl, col, eng, cha, ser, alm).
        if (args.Length == 1 && args[0] == "c")
        {
            caller.Reply("Chefes: " + string.Join(", ", System.Linq.Enumerable.Select(Chefes, c => c.nome)) + ".", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }
        if (args.Length > 1 && args[0] == "c")
        {
            int tipo = TipoChefe(args[1].ToLowerInvariant());
            if (tipo == 0) { caller.Reply("Chefes: " + string.Join(", ", System.Linq.Enumerable.Select(Chefes, c => c.nome)) + ".", Microsoft.Xna.Framework.Graphics.Color.Orange); return; }
            if (Main.netMode != NetmodeID.MultiplayerClient) NPC.SpawnOnPlayer(caller.Player.whoAmI, tipo);
            else NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: caller.Player.whoAmI, number2: tipo);
            caller.Reply("Chefe chamado.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura g <n>": força o golpe de número n em todo chefe vivo. "/ruptura f <n>": leva o chefe para a fase n. "/ruptura x": some com os chefes.
        if (args.Length > 0 && (args[0] == "g" || args[0] == "f" || args[0] == "x"))
        {
            int n = args.Length > 1 && int.TryParse(args[1], out int v) ? v : 0;
            int quantos = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (!Main.npc[i].active || Main.npc[i].ModNPC is not global::Ruptura.Content.NPCs.Chefes.ChefeBase cb) continue;
                quantos++;
                if (args[0] == "g") cb.ForcarGolpe(n);
                else if (args[0] == "f") cb.ForcarFase(n);
                else Main.npc[i].active = false;
            }
            caller.Reply((args[0] == "g" ? "Golpe " : args[0] == "f" ? "Fase " : "Removidos: ") + (args[0] == "x" ? quantos : n) + ".", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura lua": ergue o Senhor da Lua Restaurado perto de você, sem precisar vencer o Senhor da Lua antes.
        if (args.Length > 0 && args[0] == "lua")
        {
            var p = caller.Player;
            int tipo = ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.LuaRestaurada.SenhorDaLuaRestaurado>();
            if (NPC.AnyNPCs(tipo))
            {
                caller.Reply("O Senhor da Lua Restaurado já está no mundo.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
                NPC.SpawnOnPlayer(p.whoAmI, tipo);
            else
                NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, number: p.whoAmI, number2: tipo);
            caller.Reply("O Senhor da Lua Restaurado se ergue.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura anim [nome|teste]": animações novas dos chefes do jogo base. Sem nome, lista as do chefe mais perto;
        // com nome, toca no chefe mais perto ("morte" toca por cima); "teste" liga e desliga a pose nova por cima da do jogo.
        if (args.Length > 0 && args[0] == "anim")
        {
            if (args.Length > 1 && args[1] == "teste")
            {
                global::Ruptura.Content.JogoBase.AnimJogoBase.Depurar = !global::Ruptura.Content.JogoBase.AnimJogoBase.Depurar;
                caller.Reply("Encaixe das animações: " + (global::Ruptura.Content.JogoBase.AnimJogoBase.Depurar ? "ligado." : "desligado."), Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            caller.Reply(global::Ruptura.Content.JogoBase.AnimJogoBaseSistema.Forcar(caller.Player.Center, args.Length > 1 ? args[1] : ""), Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura evento noite|chuva|fuligem|parar": começa ou para os eventos de clima (só no solo).
        if (args.Length > 0 && args[0] == "evento")
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                caller.Reply("Por enquanto os eventos só começam pelo comando no solo.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            string qual = args.Length > 1 ? args[1].ToLowerInvariant() : "";
            int ev = qual switch { "noite" => 0, "chuva" => 1, "fuligem" => 2, "parar" => 3, _ => -1 };
            if (ev < 0)
            {
                caller.Reply("Use /ruptura evento noite, chuva, fuligem ou parar.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            if (ev == 3)
            {
                for (int i = 0; i < 3; i++) global::Ruptura.Content.Eventos.EventosClima.Parar(i);
                caller.Reply("Eventos de clima parados.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            // a Noite da Ruptura acaba quando amanhece: de dia, o comando também faz anoitecer
            if (ev == 0 && Main.dayTime)
            {
                Main.dayTime = false;
                Main.time = 0;
            }
            global::Ruptura.Content.Eventos.EventosClima.Iniciar(ev);
            caller.Reply("Evento iniciado: " + qual + ".", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura veu": dentro de uma dimensão, desfaz todos os Selos do Véu sem olhar a etapa do jogo (para testar).
        if (args.Length > 0 && args[0] == "veu")
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                caller.Reply("Por enquanto os selos só se desfazem pelo comando no solo.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            if (!Dimensoes.NumaDimensao())
            {
                caller.Reply("Use dentro de uma dimensão (o Sonho Afogado ou a Forja Sem Sol).", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            int desfeitos = DimensoesSistema.DesfazerTudo();
            caller.Reply(desfeitos > 0 ? $"Selos do Véu desfeitos: {desfeitos} blocos." : "Não há Selos do Véu nesta dimensão.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura modo normal|ruptura|impossivel": muda a dificuldade do Ruptura neste mundo (por enquanto só no solo).
        if (args.Length > 0 && args[0] == "modo")
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                caller.Reply("Por enquanto o modo só muda no solo.", Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            string qual = args.Length > 1 ? args[1].ToLowerInvariant() : "";
            int novo = qual switch { "normal" => 0, "ruptura" => 1, "impossivel" or "impossível" => 2, _ => -1 };
            if (novo < 0)
            {
                caller.Reply($"Modo atual: {NomeModo(RupturaWorldSystem.ModoDificuldade)}. Use /ruptura modo normal, ruptura ou impossivel.",
                    Microsoft.Xna.Framework.Graphics.Color.Orange);
                return;
            }
            RupturaWorldSystem.ModoDificuldade = novo;
            caller.Reply($"Modo do Ruptura: {NomeModo(novo)}. Vale para chefes invocados a partir de agora.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        // "/ruptura catalogo <filtro> [filtro2]": itens do catálogo cujo grupo, origem ou tipo comecem com o filtro (até 60).
        // Ex.: "/ruptura catalogo ladino", "/ruptura catalogo geodo arma", "/ruptura catalogo pocao".
        if (args.Length > 1 && args[0] == "catalogo")
        {
            var p = caller.Player;
            var fonte = p.GetSource_FromThis();
            int n = 0;
            foreach (var it in global::Ruptura.Content.Gerados.Registro.Itens)
            {
                var d = it.D;
                string tudo = (d.Grupo + " " + d.Origem + " " + d.Tipo + " " + d.Familia).ToLowerInvariant();
                bool ok = true;
                for (int i = 1; i < args.Length; i++)
                    if (!tudo.Contains(args[i].ToLowerInvariant())) ok = false;
                if (!ok) continue;
                p.QuickSpawnItem(fonte, it.Type, d.Tipo is global::Ruptura.Content.Gerados.Tipo.Pocao or global::Ruptura.Content.Gerados.Tipo.Comida
                    or global::Ruptura.Content.Gerados.Tipo.Material or global::Ruptura.Content.Gerados.Tipo.Barra or global::Ruptura.Content.Gerados.Tipo.Minerio ? 30 : 1);
                if (++n >= 60) break;
            }
            caller.Reply($"Catálogo: {n} itens entregues.", Microsoft.Xna.Framework.Graphics.Color.Orange);
            return;
        }

        string modo = Main.netMode switch
        {
            NetmodeID.SinglePlayer => "solo",
            NetmodeID.MultiplayerClient => "multiplayer (cliente)",
            NetmodeID.Server => "servidor",
            _ => Main.netMode.ToString(),
        };
        int jogadores = 0;
        for (int i = 0; i < Main.maxPlayers; i++)
            if (Main.player[i].active)
                jogadores++;
        string onde = SubworldLoader.IsActive<SonhoAfogado>() ? "Sonho Afogado" : "mundo principal";
        caller.Reply($"Ruptura {Mod.Version} | modo: {modo} | jogadores: {jogadores} | local: {onde} | FPS: {Main.frameRate} | hardmode: {(Main.hardMode ? "sim" : "não")} | modo Ruptura: {NomeModo(RupturaWorldSystem.ModoDificuldade)} | derrotados: {Derrotados()}", Microsoft.Xna.Framework.Graphics.Color.Orange);
    }

    // todos os chefes do mod, na ordem da progressão: o nome curto vale por qualquer começo dele ("/ruptura c tec")
    static readonly (string nome, Func<int> tipo)[] Chefes =
    {
        ("ferromandibula", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Ferromandibula.Ferromandibula>()),
        ("coro", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.CoroDeQuartzo.CoroDeQuartzo>()),
        ("mae", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.MaeDasMares.MaeDasMares>()),
        ("mariposa", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.MariposaDaVelaMorta.MariposaDaVelaMorta>()),
        ("escaravelho", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.EscaravelhoDasAreias.EscaravelhoDasAreias>()),
        ("lanterneira", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.Lanterneira.Lanterneira>()),
        ("sineiro", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.SineiroAfogado.SineiroAfogado>()),
        ("cavaleiro", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.CavaleiroDoLimiar.CavaleiroDoLimiar>()),
        ("matriarca", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.MatriarcaDaGeada.MatriarcaDaGeada>()),
        ("leviata", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.LeviataDeCordas.LeviataDeCordas>()),
        ("hidra", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.HidraDeFuligem.HidraDeFuligem>()),
        ("ferreiro", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.FerreiroCego.FerreiroCego>()),
        ("carcereiro", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.CarcereiroDoVeu.CarcereiroDoVeu>()),
        ("micelia", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.RainhaMicelia.RainhaMicelia>()),
        ("espelho", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.RainhaEspelho.RainhaEspelho>()),
        ("arauto", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.ArautoDaCicatriz.ArautoDaCicatriz>()),
        ("eclipse", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.EclipseVivo.EclipseVivo>()),
        ("colosso", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.ColossoPetrificado.ColossoPetrificado>()),
        ("engrenagem", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.EngrenagemPrimeva.EngrenagemPrimeva>()),
        ("chaga", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.ChagaBifronte.ChagaBifronte>()),
        ("serpente", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.SerpenteDeVidro.SerpenteDeVidro>()),
        ("almirante", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.AlmiranteAfogado.AlmiranteAfogado>()),
        ("estrela", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.EstrelaDevoradora.EstrelaDevoradora>()),
        ("lua", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.LuaRestaurada.SenhorDaLuaRestaurado>()),
        ("fiandeiros", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.Fiandeiros.Fiandeiros>()),
        ("juiz", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.JuizSemFio.JuizSemFio>()),
        ("tecela", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.TeceloaSemRosto.TeceloaSemRosto>()),
        ("fio", () => ModContent.NPCType<global::Ruptura.Content.NPCs.Chefes.PrimeiroFio.PrimeiroFio>()),
    };

    static int TipoChefe(string comeco)
    {
        if (comeco.Length < 2) return 0;
        foreach (var c in Chefes)
            if (c.nome == comeco) return c.tipo();
        foreach (var c in Chefes)
            if (c.nome.StartsWith(comeco) || comeco.StartsWith(c.nome)) return c.tipo();
        return 0;
    }

    static string NomeModo(int m) => m == 2 ? "Impossível" : m == 1 ? "Ruptura" : "jogo base";

    static string Derrotados()
    {
        var l = new System.Collections.Generic.List<string>();
        if (RupturaWorldSystem.DownedFerromandibula) l.Add("Ferromandíbula");
        if (RupturaWorldSystem.DownedCoro) l.Add("Coro");
        if (RupturaWorldSystem.DownedMae) l.Add("Mãe");
        if (RupturaWorldSystem.DownedMariposa) l.Add("Mariposa");
        if (RupturaWorldSystem.DownedEscaravelho) l.Add("Escaravelho");
        if (RupturaWorldSystem.DownedLuaRestaurada) l.Add("Senhor da Lua Restaurado");
        foreach (string c in RupturaWorldSystem.Derrotados) l.Add(c);
        return l.Count == 0 ? "nenhum" : string.Join(", ", l);
    }
}
#endif
