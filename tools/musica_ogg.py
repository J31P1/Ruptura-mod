#!/usr/bin/env python3
"""Converte as músicas em loop para OGG prontas para o Bunny Loader.

O Bunny Loader entrega o arquivo ao player nativo do Android, que repete o arquivo inteiro
(não lê LOOPSTART/LOOPEND). Então cada faixa vira só o corpo do loop [loop_start, loop_end],
com a cauda cruzada para emendar no começo sem estalo. Das duas versões do loop, fica a de
emenda mais limpa. Volume normalizado para todas soarem parecidas.

Uso: musica_ogg.py <pasta_saida> [nomes...]   (sem nomes: todas as que têm _loop.json)
     musica_ogg.py --menu <saida.ogg>          (menu: introdução + corpo, com fade no fim)
"""
import json, subprocess, sys, os, glob
import numpy as np

RAIZ = '/mnt/project-files/ruptura/audio/musica'
SR = 44100
ALVO_RMS = 10 ** (-17 / 20)   # -17 dBFS
TETO = 0.95
CRUZA = 4096                  # ~93 ms


def ler(arq):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', arq, '-f', 's16le', '-ac', '2', '-ar', str(SR), '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.int16).reshape(-1, 2).astype(np.float32) / 32768.0


def espectro(x):
    m = x.mean(axis=1) * np.hanning(len(x))
    return np.log1p(np.abs(np.fft.rfft(m)))


def nota_emenda(a, ls, le, w=4096):
    """Menor é melhor: compara o que vem antes/depois do fim com o que vem antes/depois do começo."""
    if le + w > len(a) or ls < w:
        return 1e9
    d1 = np.abs(espectro(a[le - w:le]) - espectro(a[ls - w:ls])).mean()
    d2 = np.abs(espectro(a[le:le + w]) - espectro(a[ls:ls + w])).mean()
    return float(d1 + d2)


def corpo(a, ls, le):
    c = a[ls:le].copy()
    k = min(CRUZA, ls, len(c) // 4)
    if k > 0:
        t = np.linspace(0, np.pi / 2, k, dtype=np.float32)[:, None]
        c[-k:] = c[-k:] * np.cos(t) + a[ls - k:ls] * np.sin(t)
    return c


def normalizar(c):
    rms = float(np.sqrt((c ** 2).mean())) or 1e-9
    pico = float(np.abs(c).max()) or 1e-9
    return c * min(ALVO_RMS / rms, TETO / pico)


def gravar(c, saida):
    pcm = (np.clip(c, -1, 1) * 32767).astype(np.int16).tobytes()
    os.makedirs(os.path.dirname(saida), exist_ok=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 's16le', '-ac', '2', '-ar', str(SR), '-i', '-',
                    '-c:a', 'libvorbis', '-q:a', '3', '-metadata', 'ANDROID_LOOP=true', saida],
                   input=pcm, check=True)


def faixa(nome, pasta):
    saida = os.path.join(pasta, nome + '.ogg')
    if os.path.exists(saida):
        return None
    takes = json.load(open(os.path.join(RAIZ, nome + '_loop.json')))
    melhor = None
    for i, t in enumerate(takes):
        arq = t.get('arquivo') or os.path.join(RAIZ, f'{nome}_loop{i + 1}.mp3')
        if not os.path.exists(arq) or t.get('loop_start_s') is None:
            continue
        a = ler(arq)
        ls, le = int(t['loop_start_s'] * SR), int(t['loop_end_s'] * SR)
        le = min(le, len(a))
        n = nota_emenda(a, ls, le)
        if melhor is None or n < melhor[0]:
            melhor = (n, i + 1, a, ls, le)
    if melhor is None:
        return f'{nome}: sem loop utilizável'
    n, take, a, ls, le = melhor
    c = normalizar(corpo(a, ls, le))
    gravar(c, saida)
    return f'{nome}: versão {take}, corpo {len(c) / SR:.1f} s, emenda {n:.3f}, {os.path.getsize(saida) // 1024} KB'


def menu(saida):
    t = json.load(open(os.path.join(RAIZ, 'menu_ruptura_loop.json')))[0]
    a = ler(t.get('arquivo') or os.path.join(RAIZ, 'menu_ruptura_loop1.mp3'))
    le = min(int(t['loop_end_s'] * SR), len(a))
    c = a[:le].copy()
    f = int(3 * SR)
    c[-f:] *= np.linspace(1, 0, f, dtype=np.float32)[:, None]
    c = normalizar(c)
    gravar(c, saida)
    print(f'menu: {len(c) / SR:.1f} s, {os.path.getsize(saida) // 1024} KB')


if __name__ == '__main__':
    if sys.argv[1] == '--menu':
        if os.path.exists(sys.argv[2]):
            os.remove(sys.argv[2])
        menu(sys.argv[2])
        sys.exit()
    pasta = sys.argv[1]
    nomes = sys.argv[2:] or sorted(os.path.basename(p)[:-10] for p in glob.glob(os.path.join(RAIZ, '*_loop.json')))
    for nome in nomes:
        if nome == 'menu_ruptura':
            continue
        r = faixa(nome, pasta)
        if r:
            print(r, flush=True)
