# v2: cada pixel vai para a cor de referência mais próxima; cada bloco fica com a classe mais comum.
# Fora do corpo do templo só valem nuvem e fumaça.
import numpy as np
from PIL import Image
SRC='/mnt/user-data/uploads/e9623aca-image.png'
PX, PY, OX, OY = 14.72, 14.86, 5.83, 9.02
im = np.asarray(Image.open(SRC).convert('RGB')).astype(np.float32)
H, W, _ = im.shape
nx = int((W - OX) // PX); ny = int((H - OY) // PY)
# classes: 0 vazio, 1 nuvem, 2 mármore, 3 escuro, 4 ouro, 5 roxo, 6 roxo aceso, 7 luz, 8 piso rosado, 9 magenta
refs = [
 ((95,111,246),0),((125,148,195),0),((110,128,182),0),((140,162,208),0),((100,118,170),0),((150,170,215),0),
 ((55,117,108),0),((40,111,88),0),((80,135,100),0),((30,90,70),0),((70,100,140),0),
 ((243,252,255),1),((223,231,236),1),((200,212,228),1),((185,200,222),1),
 ((132,139,156),2),((160,165,178),2),((185,188,198),2),((205,206,212),2),((115,120,135),2),
 ((67,70,80),3),((40,40,46),3),((95,100,112),3),((20,20,24),3),
 ((81,66,18),4),((140,118,40),4),((180,160,80),4),((110,90,30),4),((50,40,12),4),
 ((76,52,145),5),((100,72,185),5),((58,40,112),5),((120,90,210),5),((90,50,170),5),
 ((140,30,255),6),((170,80,255),6),
 ((255,252,235),7),((250,235,180),7),((255,200,120),7),
 ((215,190,185),8),((175,155,160),8),
 ((230,40,220),9),((200,30,200),9),
]
ref = np.array([r[0] for r in refs], np.float32); cls = np.array([r[1] for r in refs])
grade = np.zeros((ny, nx), np.int8); conf = np.zeros((ny, nx), np.float32)
media = np.zeros((ny, nx, 3), np.float32)
for j in range(ny):
    y0 = OY + j * PY; ya, yb = int(y0 + PY * 0.2), int(y0 + PY * 0.8) + 1
    linha = im[ya:yb]
    for i in range(nx):
        x0 = OX + i * PX; xa, xb = int(x0 + PX * 0.2), int(x0 + PX * 0.8) + 1
        p = linha[:, xa:xb].reshape(-1, 3)
        d = ((p[:, None, :] - ref[None, :, :]) ** 2).sum(axis=2)
        c = cls[np.argmin(d, axis=1)]
        cont = np.bincount(c, minlength=10)
        k = int(np.argmax(cont))
        grade[j, i] = k; conf[j, i] = cont[k] / c.size
        media[j, i] = p.mean(axis=0)
np.save('/tmp/templo/grade2_bruta.npy', grade); np.save('/tmp/templo/media.npy', media)
print(nx, ny, np.bincount(grade.ravel(), minlength=10))
