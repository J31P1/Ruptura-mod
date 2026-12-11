# Ícones das duas agulhas dos modos (feitos à mão): Agulha Partida (Modo Ruptura) e Agulha do Juramento (Modo Impossível).
# Uso: python3 agulhas.py <pasta Content/Items/Tools> [prévia.png]
import math, sys
sys.path.insert(0, '/mnt/project-files/ruptura/tools')
from pix import Tela, R, cor, mistura, previa

L = 20   # lógico; salvo em 2x (40x40)


def agulha_partida():
    # agulha de ferro quebrada ao meio: as duas metades desalinhadas, com um nó de fio dourado segurando a quebra
    t = Tela(L, L)
    F = R['ferro']
    O = R['ouro']
    # metade de baixo (com a ponta)
    t.linha(1, 18, 7, 12, F[3], 1); t.linha(2, 18, 8, 12, F[1], 1)
    t.px(0, 19, F[4]); t.px(1, 18, F[4])
    # metade de cima (com o olho), deslocada para a direita
    t.linha(11, 11, 16, 6, F[3], 1); t.linha(12, 11, 17, 6, F[1], 1)
    t.linha(16, 5, 18, 3, F[3]); t.linha(18, 5, 19, 4, F[1])    # cabeça alargada com o olho
    t.px(17, 3, F[4]); t.px(18, 2, F[3]); t.px(19, 3, F[2]); t.px(18, 4, cor('#000000', 0))
    # pontas partidas
    t.px(8, 11, F[4]); t.px(9, 12, F[2]); t.px(10, 10, F[4]); t.px(11, 12, F[2])
    # nó dourado em volta da quebra
    t.px(9, 10, O[3]); t.px(10, 11, O[4]); t.px(9, 11, O[2]); t.px(10, 12, O[3]); t.px(8, 13, O[3]); t.px(11, 9, O[3])
    # fio: sai do olho, faz uma barriga e volta ao nó; a outra ponta cai solta
    t.poli_linha([(19, 2), (19, 8), (16, 12), (12, 13), (10, 12)], O[2])
    t.px(19, 5, O[4]); t.px(17, 11, O[3]); t.px(14, 13, O[3])
    t.poli_linha([(8, 13), (6, 15), (7, 17), (5, 19)], O[2])
    t.px(6, 15, O[4])
    return t.contorno(cor('#16121c'))


def agulha_juramento():
    # agulha negra inteira e comprida, com fio vermelho enrolado e uma gota de sangue na ponta
    t = Tela(L, L)
    N = [cor('#0a0810'), cor('#1e1a2a'), cor('#3a3450'), cor('#6a6488'), cor('#b0a8d0')]
    S = R['sangue']
    t.linha(2, 17, 16, 3, N[3]); t.linha(3, 17, 17, 3, N[1])
    t.px(1, 18, N[4]); t.px(2, 17, N[4])                     # ponta
    t.px(17, 2, N[3]); t.px(18, 1, N[3]); t.px(18, 3, N[1]); t.px(19, 2, N[1])   # olho
    for (x, y) in ((6, 14), (9, 11), (12, 8)):                   # voltas do fio
        t.px(x - 1, y - 1, S[4]); t.px(x, y, S[3]); t.px(x + 1, y + 1, S[2]); t.px(x - 2, y, S[2]); t.px(x, y - 2, S[2])
    t.poli_linha([(18, 2), (19, 6), (17, 10), (18, 14), (16, 17)], S[2])   # ponta solta do fio
    t.px(19, 6, S[3]); t.px(18, 14, S[3])
    t.px(0, 19, S[3]); t.px(1, 19, S[2]); t.px(0, 18, S[4])    # gota na ponta
    return t.contorno(cor('#0a040a'))


if __name__ == '__main__':
    dest = sys.argv[1]
    a, b = agulha_partida(), agulha_juramento()
    a.salvar(f'{dest}/AgulhaPartida.png', 2)
    b.salvar(f'{dest}/AgulhaDoJuramento.png', 2)
    if len(sys.argv) > 2:
        previa([('partida', a), ('juramento', b)], sys.argv[2], 14, 2)
    print('ok')
