# Genera el logo, el icono y la portada de Doblacho (arte propio). Uso: python3 herramientas/arte.py
import math, random
from PIL import Image, ImageDraw, ImageFont
TINTA=(22,14,40,255); CORAL=(255,79,109,255); MENTA=(25,211,177,255); SOL=(255,201,60,255); VIOLETA=(124,92,255,255); BLANCO=(255,255,255,255)
T='Assets/Resources/Titulo.ttf'; X='Assets/Resources/Texto.ttf'

def degradado(w,h,a,b):
    g=Image.new('RGBA',(1,h))
    for y in range(h):
        k=y/(h-1); g.putpixel((0,y),tuple(int(a[i]+(b[i]-a[i])*k) for i in range(3))+(255,))
    return g.resize((w,h))

def rayos(im,cx,cy,color,n=18):
    capa=Image.new('RGBA',im.size); d=ImageDraw.Draw(capa); r=max(im.size)*1.5
    for i in range(n):
        a=i*2*math.pi/n; b=a+math.pi/n
        d.polygon([(cx,cy),(cx+r*math.cos(a),cy+r*math.sin(a)),(cx+r*math.cos(b),cy+r*math.sin(b))],fill=color)
    im.alpha_composite(capa)

# Mascota: un microfono con cara, gritando
def mascota(s=1024):
    k=4; im=Image.new('RGBA',(s*k,s*k)); d=ImageDraw.Draw(im); u=s*k/1000
    def P(*v): return [x*u for x in v]
    def E(x0,y0,x1,y1,c,b=26): d.ellipse(P(x0,y0,x1,y1),fill=c,outline=TINTA,width=int(b*u))
    def R(x0,y0,x1,y1,rad,c,b=26): d.rounded_rectangle(P(x0,y0,x1,y1),radius=rad*u,fill=c,outline=TINTA,width=int(b*u))
    R(440,700,560,900,40,(180,176,200,255))
    R(330,860,670,950,45,VIOLETA)
    d.arc(P(210,330,790,780),0,180,fill=TINTA,width=int(80*u))
    d.arc(P(236,356,764,754),0,180,fill=SOL,width=int(30*u))
    R(285,70,715,700,215,CORAL,30)
    d.rounded_rectangle(P(330,120,420,330),radius=45*u,fill=(255,150,168,255))
    for y in (150,200):
        d.line(P(455,y,640,y),fill=(190,40,75,255),width=int(20*u))
    for ox in (400,600):
        E(ox-78,262,ox+78,430,BLANCO,20)
        d.ellipse(P(ox-34,318,ox+46,398),fill=TINTA)
        d.ellipse(P(ox+4,328,ox+30,354),fill=BLANCO)
    d.line(P(322,238,455,268),fill=TINTA,width=int(30*u)); d.line(P(545,268,678,238),fill=TINTA,width=int(30*u))
    boca=Image.new('L',im.size); ImageDraw.Draw(boca).chord(P(372,385,628,640),0,180,fill=255)
    interior=Image.new('RGBA',im.size,(70,16,45,255)); ImageDraw.Draw(interior).ellipse(P(420,585,580,700),fill=(255,130,150,255))
    ImageDraw.Draw(interior).rectangle(P(372,500,628,540),fill=BLANCO)
    im.paste(interior,(0,0),boca); d.chord(P(372,385,628,640),0,180,outline=TINTA,width=int(24*u))
    return im.resize((s,s),Image.LANCZOS)

def texto(d,xy,t,fuente,tam,color,borde,sombra=0,ancla='mm'):
    f=ImageFont.truetype(fuente,tam); x,y=xy
    if sombra: d.text((x,y+sombra),t,font=f,fill=TINTA,anchor=ancla,stroke_width=borde,stroke_fill=TINTA)
    d.text((x,y),t,font=f,fill=color,anchor=ancla,stroke_width=borde,stroke_fill=TINTA)

def fondo_icono(s):
    im=degradado(s,s,(140,104,255),(70,40,170)); rayos(im,s/2,s*0.45,(255,255,255,28)); return im

m=mascota()
bg=fondo_icono(1024); bg.save('Assets/Arte/icono_fondo.png')
fr=Image.new('RGBA',(1024,1024)); fr.alpha_composite(m.resize((660,660),Image.LANCZOS),(182,190)); fr.save('Assets/Arte/icono_frente.png')
ic=bg.copy(); ic.alpha_composite(m.resize((920,920),Image.LANCZOS),(52,64))
mask=Image.new('L',(4096,4096)); ImageDraw.Draw(mask).rounded_rectangle((0,0,4095,4095),radius=900,fill=255)
ic.putalpha(mask.resize((1024,1024),Image.LANCZOS)); ic.save('Assets/Arte/icono.png')

mascota(768).save('Assets/Resources/mascota.png')
lg=Image.new('RGBA',(1100,300)); d=ImageDraw.Draw(lg)
texto(d,(550,135),'DOBLACHO',T,220,SOL,16,18); lg.save('Assets/Resources/logo.png')

p=degradado(1920,1080,(62,36,140),(22,14,48)); rayos(p,600,520,(255,255,255,14),24); d=ImageDraw.Draw(p)
random.seed(4)
for i in range(64):   # ecualizador
    h=int(40+random.random()*150); x=i*30+4
    d.rounded_rectangle((x,1080-h,x+20,1100),radius=10,fill=[CORAL,MENTA,SOL,VIOLETA][i%4][:3]+(150,))
p.alpha_composite(mascota(720),(160,130))
def globo(x,y,w,h,c,t,cola):
    d.polygon([(x+cola,y+h-10),(x+cola-50,y+h+60),(x+cola+60,y+h-10)],fill=c,outline=TINTA)
    d.rounded_rectangle((x,y,x+w,y+h),radius=40,fill=c,outline=TINTA,width=8)
    texto(d,(x+w/2,y+h/2),t,T,60,TINTA,0)
globo(1060,130,340,120,BLANCO,'¡Acción!',60); globo(1440,210,300,120,MENTA,'¿Aló?',80)
texto(d,(1330,480),'DOBLACHO',T,230,SOL,16,20)
texto(d,(1330,660),'Pon la voz. Roba la escena.',X,58,BLANCO,5)
texto(d,(960,850),'Cargando...',T,76,BLANCO,9,8)
p.convert('RGB').save('Assets/Resources/portada.png')
