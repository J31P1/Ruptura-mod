import math, sys, subprocess
from PIL import Image
import numpy as np
C='/mnt/project-files/ruptura/arte/bruto/chefes/00_lua_restaurada/'
V='/mnt/project-files/ruptura/arte/vanilla/'
def up(im,s): return im.resize((im.width*s,im.height*s),Image.NEAREST)
cab=Image.open(V+'NPC_396.png').convert('RGBA').crop((0,0,191,268))
mao=Image.open(V+'NPC_397.png').convert('RGBA').crop((0,0,246,272))
torso_fr=[up(Image.open(C+'anim/olho_idle_%02d.png'%i).convert('RGBA'),2) for i in range(9)]
braco=up(Image.open(C+'braco/00.png').convert('RGBA'),2).transpose(Image.FLIP_TOP_BOTTOM)
tent=up(Image.open(C+'tentaculo_a/00.png').convert('RGBA'),2)
fundo=Image.open('/mnt/project-files/ruptura/arte/bruto/fundos/lua_restaurada/00.png').convert('RGBA')
W,H=1280,960
fundo=fundo.resize((int(fundo.width*H/fundo.height),H),Image.NEAREST); fundo=fundo.crop(((fundo.width-W)//2,0,(fundo.width-W)//2+W,H))
def curvar(im,t,fase,amp):
    a=np.array(im); h=a.shape[0]; out=np.zeros_like(a)
    for y in range(h):
        k=y/h; dx=int(amp*k*k*math.sin(fase+t*2.2+k*4.0))
        out[y]=np.roll(a[y],dx,axis=0)
    return Image.fromarray(out)
def colar_rot(dst,im,ang,anc,piv):
    # gira im em torno de piv (x,y no im) e cola com piv em anc
    w,h=im.size; S=2*(w+h); big=Image.new('RGBA',(S,S)); big.alpha_composite(im,(S//2-piv[0],S//2-piv[1]))
    r=big.rotate(ang,resample=Image.NEAREST); dst.alpha_composite(r,(anc[0]-S//2,anc[1]-S//2))
def quadro(t):
    f=fundo.copy(); cx,cy=W//2,420+int(6*math.sin(t*1.3))
    tor=torso_fr[int(t*6)%9]
    cint=(cx,cy+tor.height//2-95)
    angs=[-38,-24,-11,0,11,24,38]
    for i,a in enumerate(angs):   # tentáculos atrás e na frente
        im=curvar(tent,t,i*1.7,30+6*(i%3))
        colar_rot(f,im,a+6*math.sin(t*1.1+i),(cint[0]+(i-3)*22,cint[1]),(tent.width//2,8))
    for lado in (-1,1):   # braços e mãos
        ombro=(cx+lado*112,cy-tor.height//2+80)
        ang=lado*122+lado*5*math.sin(t*1.6)
        b=braco if lado<0 else braco.transpose(Image.FLIP_LEFT_RIGHT)
        colar_rot(f,b,ang,ombro,(b.width//2,14))
        rad=math.radians(ang); L=b.height-40
        px=ombro[0]+int(L*math.sin(rad)); py=ombro[1]+int(L*math.cos(rad))
        m=mao if lado<0 else mao.transpose(Image.FLIP_LEFT_RIGHT)
        m=m.rotate(-lado*15,resample=Image.NEAREST,expand=True)
        f.alpha_composite(m,(px-m.width//2,py-m.height+60))
    f.alpha_composite(tor,(cx-tor.width//2,cy-tor.height//2))
    f.alpha_composite(cab,(cx-cab.width//2,cy-tor.height//2-cab.height+70))
    return f
if __name__=='__main__':
    out=sys.argv[1]; seg=float(sys.argv[2]) if len(sys.argv)>2 else 4
    quadro(0.8).convert('RGB').save(out.replace('.mp4','_quadro.png'))
    p=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r','24','-i','-','-c:v','libx264','-pix_fmt','yuv420p','-crf','20',out],stdin=subprocess.PIPE)
    for n in range(int(seg*24)): p.stdin.write(quadro(n/24).convert('RGB').tobytes())
    p.stdin.close(); p.wait()
