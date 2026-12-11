# Converte texturas .xnb do Terraria (PC, compressão LZX) em PNG. Port do LzxDecoder do MonoGame/libmspack.
import struct, sys, os
from PIL import Image

class Bits:
    def __init__(s, data):
        s.d = data; s.p = 0; s.buf = 0; s.n = 0
    def ensure(s, k):
        while s.n < k:
            lo = s.d[s.p] if s.p < len(s.d) else 0
            hi = s.d[s.p + 1] if s.p + 1 < len(s.d) else 0
            s.p += 2
            s.buf |= ((hi << 8) | lo) << (32 - 16 - s.n)
            s.buf &= 0xFFFFFFFF
            s.n += 16
    def peek(s, k):
        return s.buf >> (32 - k)
    def remove(s, k):
        s.buf = (s.buf << k) & 0xFFFFFFFF; s.n -= k
    def read(s, k):
        if k == 0: return 0
        s.ensure(k); v = s.peek(k); s.remove(k); return v
    def align(s):
        # descarta bits até o próximo limite de 16
        r = s.n & 15
        if r: s.remove(r)

MIN_MATCH = 2; NUM_CHARS = 256
PRETREE_NUM = 20; PRETREE_BITS = 6
MAIN_BITS = 12; LEN_NUM = 249; LEN_BITS = 12
ALIGNED_NUM = 8; ALIGNED_BITS = 7
POS_SLOTS = {15: 30, 16: 32, 17: 34, 18: 36, 19: 38, 20: 42, 21: 50}
extra_bits = []; pos_base = []
j = 0
for i in range(0, 51, 2):
    extra_bits += [j, j]
    if i != 0 and j < 17: j += 1
extra_bits = extra_bits[:52]
j = 0
for i in range(51):
    pos_base.append(j); j += 1 << extra_bits[i]

def make_table(nsyms, nbits, lengths):
    # tabela de decodificação rápida (como no libmspack)
    table = [0] * ((1 << nbits) + (nsyms << 1))
    pos = 0; tmask = 1 << nbits; bitmask = tmask >> 1; nextsym = bitmask
    bitnum = 1
    while bitnum <= nbits:
        for sym in range(nsyms):
            if lengths[sym] == bitnum:
                leaf = pos; pos += bitmask
                if pos > tmask: raise ValueError('tabela')
                for f in range(bitmask): table[leaf + f] = sym
        bitmask >>= 1; bitnum += 1
    if pos != tmask:
        for sym in range(pos, tmask): table[sym] = 0
        pos <<= 16; tmask <<= 16; bitmask = 1 << 15
        while bitnum <= 16:
            for sym in range(nsyms):
                if lengths[sym] == bitnum:
                    leaf = pos >> 16
                    for f in range(bitnum - nbits):
                        if table[leaf] == 0:
                            table[nextsym << 1] = 0; table[(nextsym << 1) + 1] = 0
                            table[leaf] = nextsym; nextsym += 1
                        leaf = table[leaf] << 1
                        if (pos >> (15 - f)) & 1: leaf += 1
                    table[leaf] = sym
                    pos += bitmask
                    if pos > tmask: raise ValueError('tabela2')
            bitmask >>= 1; bitnum += 1
    if pos == tmask: return table
    for sym in range(nsyms):
        if lengths[sym] != 0: raise ValueError('tabela3')
    return table

def read_sym(b, table, lengths, nbits, nsyms):
    b.ensure(16)
    i = table[b.peek(nbits)]
    if i >= nsyms:
        j = 1 << (32 - nbits)
        while True:
            j >>= 1
            i <<= 1; i |= 1 if (b.buf & j) else 0
            if j == 0: raise ValueError('sym')
            i = table[i]
            if i < nsyms: break
    b.remove(lengths[i])
    return i

class Lzx:
    def __init__(s, window_bits=16):
        s.wsize = 1 << window_bits
        s.win = bytearray(s.wsize); s.wpos = 0
        s.R0 = s.R1 = s.R2 = 1
        s.main_elems = NUM_CHARS + (POS_SLOTS[window_bits] << 3)
        s.main_len = [0] * (s.main_elems + 64)
        s.len_len = [0] * (LEN_NUM + 64)
        s.header_read = False; s.block_remaining = 0; s.block_type = 0
        s.intel_started = False
    def read_lengths(s, b, lens, first, last):
        pre = [b.read(4) for _ in range(PRETREE_NUM)]
        pt = make_table(PRETREE_NUM, PRETREE_BITS, pre + [0] * 64)
        x = first
        while x < last:
            z = read_sym(b, pt, pre, PRETREE_BITS, PRETREE_NUM)
            if z == 17:
                y = b.read(4) + 4
                for _ in range(y): lens[x] = 0; x += 1
            elif z == 18:
                y = b.read(5) + 20
                for _ in range(y): lens[x] = 0; x += 1
            elif z == 19:
                y = b.read(1) + 4
                z = read_sym(b, pt, pre, PRETREE_BITS, PRETREE_NUM)
                z = lens[x] - z
                if z < 0: z += 17
                for _ in range(y): lens[x] = z; x += 1
            else:
                z = lens[x] - z
                if z < 0: z += 17
                lens[x] = z; x += 1
    def decompress(s, data, outlen):
        b = Bits(data); out = bytearray()
        if not s.header_read:
            if b.read(1): b.read(16); b.read(16)
            s.header_read = True
        togo = outlen
        while togo > 0:
            if s.block_remaining == 0:
                if s.block_type == 3:
                    if s.block_len_odd: b.p += 1  # alinhamento do bloco sem compressão
                    b = Bits(b.d[b.p:]) if False else b
                s.block_type = b.read(3)
                hi = b.read(16); lo = b.read(8)
                s.block_remaining = s.block_len = (hi << 8) | lo
                s.block_len_odd = s.block_len & 1
                if s.block_type == 2:
                    s.aligned_len = [b.read(3) for _ in range(ALIGNED_NUM)]
                    s.aligned_table = make_table(ALIGNED_NUM, ALIGNED_BITS, s.aligned_len + [0] * 64)
                if s.block_type in (1, 2):
                    s.read_lengths(b, s.main_len, 0, 256)
                    s.read_lengths(b, s.main_len, 256, s.main_elems)
                    if s.main_len[0xE8] != 0: s.intel_started = True
                    s.main_table = make_table(s.main_elems, MAIN_BITS, s.main_len)
                    s.read_lengths(b, s.len_len, 0, LEN_NUM)
                    s.len_table = make_table(LEN_NUM, LEN_BITS, s.len_len)
                elif s.block_type == 3:
                    s.intel_started = True
                    b.ensure(16)
                    if b.n > 16: b.p -= 2
                    b.buf = 0; b.n = 0
                    s.R0, s.R1, s.R2 = struct.unpack_from('<III', b.d, b.p); b.p += 12
                else:
                    raise ValueError('bloco inválido %d' % s.block_type)
            this_run = min(s.block_remaining, togo)
            togo -= this_run; s.block_remaining -= this_run
            wpos = s.wpos; win = s.win; wmask = s.wsize - 1
            if s.block_type in (1, 2):
                while this_run > 0:
                    m = read_sym(b, s.main_table, s.main_len, MAIN_BITS, s.main_elems)
                    if m < NUM_CHARS:
                        win[wpos] = m; wpos = (wpos + 1) & wmask; this_run -= 1; continue
                    m -= NUM_CHARS
                    ml = m & 7
                    if ml == 7:
                        ml += read_sym(b, s.len_table, s.len_len, LEN_BITS, LEN_NUM)
                    ml += MIN_MATCH
                    mo = m >> 3
                    if mo > 2:
                        if s.block_type == 2 and mo != 3:
                            eb = extra_bits[mo]; mo = pos_base[mo] - 2
                            if eb > 3:
                                eb -= 3; mo += b.read(eb) << 3
                                mo += read_sym(b, s.aligned_table, s.aligned_len, ALIGNED_BITS, ALIGNED_NUM)
                            elif eb == 3:
                                mo += read_sym(b, s.aligned_table, s.aligned_len, ALIGNED_BITS, ALIGNED_NUM)
                            elif eb > 0:
                                mo += b.read(eb)
                            else:
                                mo = 1
                        else:
                            if mo != 3:
                                eb = extra_bits[mo]; mo = pos_base[mo] - 2 + b.read(eb)
                            else:
                                mo = 1
                        s.R2, s.R1, s.R0 = s.R1, s.R0, mo
                    elif mo == 0:
                        mo = s.R0
                    elif mo == 1:
                        mo = s.R1; s.R1 = s.R0; s.R0 = mo
                    else:
                        mo = s.R2; s.R2 = s.R0; s.R0 = mo
                    this_run -= ml
                    src = (wpos - mo) & wmask
                    for _ in range(ml):
                        win[wpos] = win[src]; wpos = (wpos + 1) & wmask; src = (src + 1) & wmask
            else:
                for _ in range(this_run):
                    win[wpos] = b.d[b.p]; b.p += 1; wpos = (wpos + 1) & wmask
            s.wpos = wpos
        start = (s.wpos - outlen) & (s.wsize - 1)
        for i in range(outlen):
            out.append(s.win[(start + i) & (s.wsize - 1)])
        return bytes(out)

def decompress_xnb(d):
    comp_size, dec_size = struct.unpack_from('<II', d, 6)
    pos = 14; end = comp_size; out = bytearray(); lz = Lzx(16)
    while pos < end:
        hi = d[pos]; lo = d[pos + 1]
        block = (hi << 8) | lo; frame = 0x8000
        if hi == 0xFF:
            hi = d[pos + 1]; lo = d[pos + 2]; frame = (hi << 8) | lo
            hi = d[pos + 3]; lo = d[pos + 4]; block = (hi << 8) | lo
            pos += 5
        else:
            pos += 2
        if block == 0 or frame == 0: break
        out += lz.decompress(d[pos:pos + block], frame)
        pos += block
    return bytes(out[:dec_size])

def read7(d, p):
    v = 0; sh = 0
    while True:
        b = d[p]; p += 1; v |= (b & 0x7F) << sh; sh += 7
        if not b & 0x80: return v, p

def xnb_to_image(path):
    d = open(path, 'rb').read()
    assert d[:3] == b'XNB'
    body = decompress_xnb(d) if d[5] & 0x80 else d[10:]
    p = 0
    n, p = read7(body, p)
    for _ in range(n):
        l, p = read7(body, p); p += l; p += 4
    _, p = read7(body, p)
    _, p = read7(body, p)
    fmt, w, h, mips = struct.unpack_from('<iiii', body, p); p += 16
    size = struct.unpack_from('<i', body, p)[0]; p += 4
    assert fmt == 0, 'formato %d' % fmt
    px = bytearray(body[p:p + size])
    # desfaz a pré-multiplicação de alfa
    for i in range(0, len(px), 4):
        a = px[i + 3]
        if 0 < a < 255:
            for c in range(3): px[i + c] = min(255, px[i + c] * 255 // a)
    return Image.frombytes('RGBA', (w, h), bytes(px))

if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    for f in sorted(os.listdir(src)):
        if f.endswith('.xnb'):
            try:
                im = xnb_to_image(os.path.join(src, f)); im.save(os.path.join(dst, f[:-4] + '.png'))
                print(f, im.size)
            except Exception as e:
                print(f, 'ERRO', e)
