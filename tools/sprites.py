# Gera os sprites de teste do Ruptura em pixel art (arte em meia resolução, ampliada 2x como no Terraria).
import sys, math, random
from PIL import Image
R = sys.argv[1]
random.seed(7)
T = (0,0,0,0)
OUT = (28,18,14,255)
RUST = [(92,40,22,255),(140,64,30,255),(186,96,44,255),(222,140,70,255)]
STEEL = [(60,64,74,255),(98,104,116,255),(150,156,166,255),(210,214,222,255)]
BROWN = [(58,36,22,255),(92,58,34,255),(128,84,48,255)]
TEAL = [(20,48,70,255),(36,84,120,255),(70,140,180,255),(150,210,235,255)]
RED = [(90,16,20,255),(170,36,36,255),(240,90,60,255)]

def canvas(w,h): return Image.new("RGBA",(w,h),T)
def px(im,x,y,c):
    if 0<=x<im.width and 0<=y<im.height: im.putpixel((x,y),c)
def outline(im):
    src = im.copy()
    for y in range(im.height):
        for x in range(im.width):
            if src.getpixel((x,y))[3]==0:
                for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
                    xx,yy=x+dx,y+dy
                    if 0<=xx<im.width and 0<=yy<im.height and src.getpixel((xx,yy))[3]>0 and src.getpixel((xx,yy))!=OUT:
                        im.putpixel((x,y),OUT); break
    return im
def save(im,path,scale=2):
    im = im.resize((im.width*scale, im.height*scale), Image.NEAREST)
    im.save(f"{R}/{path}")

# Faca de Ferrugem (12x12 -> 24x24): lâmina diagonal com manchas de ferrugem, cabo enrolado.
def faca(w=12):
    im = canvas(w,w)
    for i in range(7):
        x,y = 4+i, 7-i
        px(im,x,y,STEEL[2]); px(im,x-1,y,STEEL[1]); px(im,x,y+1,STEEL[1])
        if i in (2,4): px(im,x,y,RUST[2])
        if i==6: px(im,x,y,STEEL[3])
    px(im,10,1,STEEL[3])
    for i in range(3):
        px(im,1+i,10-i,BROWN[1 if i%2 else 2]); px(im,2+i,10-i,BROWN[0])
    px(im,3,7,RUST[1]); px(im,4,8,RUST[1]); px(im,2,6,RUST[1]) 
    return outline(im)
save(faca(),"Content/Items/Weapons/FacaDeFerrugem.png")
p = faca(); save(p.crop((0,0,12,12)).resize((7,7),Image.NEAREST),"Content/Projectiles/FacaDeFerrugemProj.png")

# Sucata Viva (10x10): pedaço de metal com uma faísca azul viva.
im = canvas(10,10)
for y in range(2,9):
    for x in range(1,9):
        if (x-5)**2/16+(y-5)**2/10 <= 1.0: px(im,x,y,RUST[1 + ((x+y)%3==0)])
for (x,y) in ((3,4),(4,4),(6,6),(5,7)): px(im,x,y,STEEL[2])
px(im,5,5,TEAL[3]); px(im,6,4,TEAL[2]); px(im,4,6,TEAL[2])
save(outline(im),"Content/Items/Materials/SucataViva.png")

# Isca de Sucata (11x11): engrenagem enferrujada presa num anzol.
im = canvas(11,11)
cx,cy=5,6
for y in range(11):
    for x in range(11):
        d = math.hypot(x-cx,y-cy); a = math.atan2(y-cy,x-cx)
        tooth = 3.4 + (0.9 if math.cos(a*6)>0.3 else 0)
        if d<=tooth and d>=1.2: px(im,x,y,RUST[2] if (x+y)%2 else RUST[1])
px(im,5,6,T); px(im,5,0,STEEL[2]); px(im,5,1,STEEL[2]); px(im,6,1,STEEL[1])
save(outline(im),"Content/Items/Consumables/IscaDeSucata.png")

# Chave do Poço (11x15): chave de pedra azulada com gota d'água.
im = canvas(11,15)
for y in range(1,6):
    for x in range(2,9):
        if (x-5)**2+(y-3)**2<=7 and (x-5)**2+(y-3)**2>=2: px(im,x,y,TEAL[1] if x<5 else TEAL[2])
for y in range(6,13): px(im,5,y,TEAL[2]); px(im,4,y,TEAL[1])
px(im,6,10,TEAL[1]); px(im,7,10,TEAL[1]); px(im,6,12,TEAL[1]); px(im,7,12,TEAL[1])
px(im,5,3,TEAL[3])
save(outline(im),"Content/Items/Tools/ChaveDoPoco.png")

# Parafuso hostil (6x6)
im = canvas(6,6)
for (x,y) in ((1,2),(2,2),(3,2),(4,2),(1,3),(2,3),(3,3),(4,3)): px(im,x,y,STEEL[2] if y==2 else STEEL[1])
px(im,0,1,STEEL[2]); px(im,0,2,STEEL[3]); px(im,0,3,STEEL[2]); px(im,0,4,STEEL[1])
save(outline(im),"Content/Projectiles/ParafusoHostil.png")

# Ferromandíbula: 4 quadros de 50x32 (-> 100x64). Corpo de sucata de lado, mandíbula à direita, 4 patas.
FW,FH = 50,32
def fera(frame, fase2):
    im = canvas(FW,FH)
    passo = frame%2
    # corpo (elipse achatada)
    for y in range(6,24):
        for x in range(4,42):
            if ((x-22)/19)**2+((y-15)/9)**2<=1:
                if fase2:
                    c = RED[1] if (x*3+y)%7 else RED[2]
                    if (x+y)%5==0: c = STEEL[1]
                else:
                    c = RUST[2] if y<12 else RUST[1]
                    if y<9: c = RUST[3]
                px(im,x,y,c)
    # placas da carapaça (só na fase 1) / engrenagens expostas (fase 2)
    if not fase2:
        for k in range(5):
            x0 = 8+k*7
            for y in range(5,10):
                for x in range(x0,x0+6):
                    if ((x-(x0+2.5))/3.2)**2+((y-7.5)/2.6)**2<=1: px(im,x,y,RUST[3] if y<7 else RUST[2])
            px(im,x0+2,7,STEEL[3])
    else:
        for (gx,gy) in ((14,13),(26,12)):
            for y in range(gy-3,gy+4):
                for x in range(gx-3,gx+4):
                    d=math.hypot(x-gx,y-gy)
                    if 1.2<=d<=3.2: px(im,x,y,STEEL[2] if (x+y)%2 else STEEL[1])
    # cabeça e mandíbula
    for y in range(9,23):
        for x in range(38,49):
            if ((x-42)/6)**2+((y-15)/6.5)**2<=1: px(im,x,y,RUST[2] if not fase2 else RUST[1])
    abre = 2 if passo else 0
    for x in range(41,50):
        px(im,x,15+abre,OUT); px(im,x,16+abre,OUT)
    for x in range(42,49,2):
        px(im,x,14+abre,STEEL[3]); px(im,x,17+abre,STEEL[3])
    px(im,44,11,TEAL[3] if not fase2 else RED[2]); px(im,45,11,TEAL[2] if not fase2 else RED[2])
    # patas
    for i,lx in enumerate((10,18,26,34)):
        off = (1 if (i+passo)%2 else -1)
        for y in range(22,31):
            px(im,lx+(off if y>26 else 0),y,STEEL[1]); px(im,lx+1+(off if y>26 else 0),y,STEEL[2])
        px(im,lx+off-1,31,STEEL[0]); px(im,lx+off+2,31,STEEL[0])
    return outline(im)
sheet = canvas(FW,FH*4)
for f in range(4): sheet.paste(fera(f, f>=2),(0,FH*f))
save(sheet,"Content/NPCs/Ferromandibula/Ferromandibula.png")
head = fera(0,False).crop((30,4,50,26)).resize((15,16),Image.NEAREST)
save(outline(head),"Content/NPCs/Ferromandibula/Ferromandibula_Head_Boss.png")

# Ícones do mod: uma fenda luminosa num céu escuro.
def icone(n):
    im = Image.new("RGBA",(n,n),(14,10,26,255))
    for y in range(n):
        for x in range(n):
            v = y/n
            im.putpixel((x,y),(int(14+20*v),int(10+8*v),int(26+30*v),255))
    for i in range(n*2):
        t=i/(n*2); x=int(n*0.5+math.sin(t*9)*n*0.08+ (t-0.5)*n*0.15); y=int(t*n)
        for dx in range(-max(1,n//20),max(1,n//20)+1):
            c = (255,200,120,255) if dx==0 else (220,110,60,255)
            px(im,x+dx,y,c)
    for _ in range(n//3):
        px(im,random.randrange(n),random.randrange(n),(200,200,255,255))
    return im
icone(40).resize((80,80),Image.NEAREST).save(f"{R}/icon.png")
icone(30).save(f"{R}/icon_small.png")
print("ok")
