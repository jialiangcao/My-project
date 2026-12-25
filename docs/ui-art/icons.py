import numpy as np, sys, math
from multiprocessing import Pool
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import uniform_filter, gaussian_filter, zoom
OUT='docs/ui-art/out/'
S=512
def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def fbm(seed,base=4,oct=6,s=S,gain=.55):
    r=np.random.default_rng(seed); o=np.zeros((s,s)); a=1; tot=0
    for i in range(oct):
        n=base*2**i
        if n>s//2: break
        g=r.random((n+3,n+3)); z=zoom(g,(s/n),order=3)[:s,:s]; o+=z*a; tot+=a; a*=gain
    o/=tot; return (o-o.min())/(o.max()-o.min())
yy,xx=np.mgrid[0:S,0:S]; X=(xx+.5)/S*2-1; Y=1-(yy+.5)/S*2; R=np.hypot(X,Y); A=np.arctan2(Y,X)
# ---- sdf tools, p is (N,3)
def ln(v): return np.sqrt((v*v).sum(-1))
def sph(p,c,r): return ln(p-np.array(c))-r
def cap(p,a,b,ra,rb=None):
    a=np.array(a,float);b=np.array(b,float);rb=ra if rb is None else rb; ab=b-a; t=np.clip(((p-a)@ab)/(ab@ab),0,1); return ln(p-a-t[:,None]*ab)-(ra+(rb-ra)*t)
def box(p,c,h,r=0): q=np.abs(p-np.array(c))-np.array(h); return ln(np.maximum(q,0))+np.minimum(q.max(-1),0)-r
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def rot(p,ax,d):
    a=math.radians(d);c,s=math.cos(a),math.sin(a);x,y,z=p.T
    return np.stack({'x':(x,c*y-s*z,s*y+c*z),'y':(c*x+s*z,y,-s*x+c*z),'z':(c*x-s*y,s*x+c*y,z)}[ax],1)
def U(*l):
    d=l[0][0].copy(); m=np.full(len(d),l[0][1])
    for e,i in l[1:]: k=e<d; d=np.where(k,e,d); m=np.where(k,i,m)
    return d,m
def crom(pts,m=4):
    P=[np.array(q,float) for q in pts]; P=[2*P[0]-P[1]]+P+[2*P[-1]-P[-2]]; o=[]
    for i in range(1,len(P)-2):
        for j in range(m): t=j/m; a,b,c,d=P[i-1:i+3]; o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return o+[P[-2]]
def curve(p,pts,r0,r1,k=.03,m=4):
    pts=crom(pts,m) if m>1 else pts
    d=None;n=len(pts)-1
    for i in range(n):
        e=cap(p,pts[i],pts[i+1],r0+(r1-r0)*i/n,r0+(r1-r0)*(i+1)/n); d=e if d is None else smin(d,e,k)
    return d
def render(scene,mats,key=(-.5,.75,.6),keyc=(1,.93,.82),rimc=(.3,.5,1),under=(0,0,0),amb=.13,cam=3.2,fov=.36,bump=None):
    ro=np.array([0,0,cam]); rd=np.stack([X.ravel()*fov,Y.ravel()*fov,-np.ones(S*S)],1); rd/=ln(rd)[:,None]
    t=np.full(S*S,cam-1.7); act=np.arange(S*S); hit=np.zeros(S*S,bool)
    for i in range(110):
        d=scene(ro+rd[act]*t[act,None])[0]; t[act]+=d*.8; h=d<.0015; hit[act[h]]=True; act=act[~h&(t[act]<cam+1.8)]
        if len(act)==0: break
    idx=np.where(hit)[0]; p=ro+rd[idx]*t[idx,None]; d0,m=scene(p); e=.004
    n=np.stack([scene(p+np.eye(3)[k]*e)[0]-scene(p-np.eye(3)[k]*e)[0] for k in range(3)],1); n/=ln(n)[:,None]+1e-9
    if bump: n=bump(p,n,m); n/=ln(n)[:,None]
    ao=np.ones(len(p))
    for s in (.05,.12,.25): ao-=np.clip(s-scene(p+n*s)[0],0,1)/s*.27
    ao=np.clip(ao,.1,1)
    L=np.array(key)/np.linalg.norm(key); sh=np.ones(len(p)); tt=np.full(len(p),.05)
    for i in range(22): q=scene(p+L*tt[:,None])[0]; sh=np.minimum(sh,np.clip(q*9/tt,0,1)); tt+=np.clip(q,.03,.15)
    v=-rd[idx]; H=L+v; H/=ln(H)[:,None]; ndl=np.clip(n@L,0,1)*sh; fr=np.clip(1-(n*v).sum(1),0,1)
    out=np.zeros((S*S,3)); al=np.zeros(S*S); al[idx]=1; col=np.zeros((len(p),3))
    for k,M in mats.items():
        q=m==k
        if not q.any(): continue
        alb=M['c'](p[q]) if callable(M['c']) else np.array(M['c'])[None]; g=M.get('g',30); s=M.get('s',.5)
        spec=np.clip((n[q]*H[q]).sum(1),0,1)**g*s*sh[q]
        back=np.clip(n[q]@np.array([.7,.1,-.35]),0,1)+fr[q]**3
        c=alb*((ndl[q]*1.5)[:,None]*np.array(keyc)+amb*ao[q][:,None]*2+np.clip(-n[q][:,1],0,1)[:,None]*np.array(under))+spec[:,None]*np.array(keyc)*(alb if M.get('metal') else 1)*(2.5 if M.get('metal') else 1)
        c*=ao[q][:,None]**.7; c+=back[:,None]**1.5*np.array(rimc)*M.get('rim',1)
        if 'e' in M: c+=M['e'](p[q]) if callable(M['e']) else np.array(M['e'])
        col[q]=c
    out[idx]=col; a=gaussian_filter(al.reshape(S,S),.7); return out.reshape(S,S,3),a
def backdrop(c,seed,cx=0,cy=0,power=1.6,dark=.03):
    c=np.array(c,float); f=fbm(seed,3); f2=fbm(seed+9,6); r=np.hypot(X-cx,Y-cy); g=np.exp(-(r*1.5)**2)*power
    s=(.25+.9*f**1.5)*g*.72+f2**3*.14; o=s[...,None]*c+dark*c*.7+(g**3*.12)[...,None]; return o
def rays(cx,cy,c,seed,n=26,ln_=1.2,w=.5):
    r=np.random.default_rng(seed); a=np.arctan2(Y-cy,X-cx); rr=np.hypot(X-cx,Y-cy); v=np.zeros((S,S))
    for i in range(n): b=r.uniform(-np.pi,np.pi); d=np.abs((a-b+np.pi)%(2*np.pi)-np.pi); v+=np.clip(1-d/(r.uniform(.02,.09)*w*2),0,1)*np.clip(1-rr/r.uniform(.6,1.4)/ln_,0,1)*r.uniform(.2,1)
    return v[...,None]*np.array(c)
def sparks(c,seed,n=60,size=(.004,.016),cx=0,cy=0,spread=.8):
    r=np.random.default_rng(seed); im=Image.new('F',(S,S)); d=ImageDraw.Draw(im)
    for i in range(n):
        a=r.uniform(0,6.28);q=spread*r.random()**.6+.1; x=(cx+math.cos(a)*q+1)/2*S;y=(1-cy-math.sin(a)*q)/2*S; w=r.uniform(*size)*S/2; l=w*r.uniform(1,4)
        d.line([x,y,x+math.cos(a)*l,y-math.sin(a)*l],fill=float(r.uniform(.5,1)),width=max(1,int(w)))
    v=np.array(im); g=v*1.4+gaussian_filter(v,4)*2+gaussian_filter(v,12)*2; return g[...,None]*np.array(c)
def bolt(pts,seed,w,dis=.16):
    r=np.random.default_rng(seed)
    for k in range(6):
        q=[pts[0]]
        for a,b in zip(pts,pts[1:]): L_=math.dist(a,b); n=(-(b[1]-a[1])/(L_+1e-6),(b[0]-a[0])/(L_+1e-6)); o=r.normal(0,dis)*L_; q+=[((a[0]+b[0])/2+n[0]*o,(a[1]+b[1])/2+n[1]*o),b]
        pts=q
    im=Image.new('F',(S,S)); d=ImageDraw.Draw(im); m=len(pts)
    for i,(a,b) in enumerate(zip(pts,pts[1:])): d.line([(a[0]+1)/2*S,(1-a[1])/2*S,(b[0]+1)/2*S,(1-b[1])/2*S],fill=1.,width=max(1,round(w*(1-.6*i/m))))
    return np.array(im),pts
def glow(v,c,k=1): return (np.clip(v,0,1)*1.6+gaussian_filter(v,3)*1.5+gaussian_filter(v,10)*2.2*k+gaussian_filter(v,32)*3*k)[...,None]*np.array(c)
def kuwahara(im,r):
    lum=im.mean(-1); best=None;bv=None
    for dx in (-r,r):
        for dy in (-r,r):
            sh=(-(dy//2),-(dx//2)); f=lambda a:np.roll(uniform_filter(a,r+1,mode='nearest'),sh,(0,1))
            mu=f(lum);va=f(lum*lum)-mu*mu; c=np.stack([f(im[...,k]) for k in range(3)],-1)
            if best is None: best,bv=c,va
            else: k=va<bv; best=np.where(k[...,None],c,best); bv=np.minimum(bv,va)
    return best
def finish(name,c,a=None,vig=True):
    c=np.maximum(c,0); g=np.stack([gaussian_filter(np.clip(c[...,k]-.75,0,3),14) for k in range(3)],-1); c=c+g*.7
    c=c*(1.0/(1+c*.42))*1.32; c=np.clip(c,0,1)**(1/1.75)
    c=kuwahara(kuwahara(c,6),4)*.8+c*.2
    b=np.stack([gaussian_filter(c[...,k],2.2) for k in range(3)],-1); c=c+(c-b)*1.1
    st=gaussian_filter(np.random.default_rng(3).normal(0,1,(S,S)),(1,5))+gaussian_filter(np.random.default_rng(4).normal(0,1,(S,S)),(5,1)); c*=1+st[...,None]*.13
    l=c.mean(-1,keepdims=True); c=l+(c-l)*1.18
    if vig: c*=(1-.62*smooth(.62,1.35,R))[...,None]
    im=(np.clip(c,0,1)*255).astype(np.uint8)
    if a is not None: im=np.dstack([im,(np.clip(a,0,1)*255).astype(np.uint8)])
    Image.fromarray(im).save(OUT+name+'.png')
def over(bg,fg,a): return bg*(1-a[...,None])+fg*a[...,None]
def nz(p,f,s=0): return (np.sin(p[:,0]*f+s)*np.sin(p[:,1]*f*1.13+1.7+s)*np.sin(p[:,2]*f*.93+.6)+.5*np.sin(p[:,0]*f*2.1+p[:,1]*f*1.7+s)*np.sin(p[:,2]*f*2.3+1))
def rough(k,f=22):
    def b(p,n,m): return n+np.stack([nz(p,f),nz(p,f,2),nz(p,f,4)],1)*k
    return b
def tubes(seed,spec): return spec
# ---- icons
def shield():
    def sc(p):
        p=rot(rot(p,'y',-24),'x',6); z=p[:,2]+.28*p[:,0]**2+.12*p[:,1]**2; x=np.abs(p[:,0]);y=p[:,1]+.05
        top=np.maximum(x-.62,y-.68+.12*np.cos(x*5)); bot=np.hypot(x+.42,y-.12)-1.04; d2=np.where(y>.12,top,np.maximum(bot,x-.62)); 
        body=np.maximum(d2,np.abs(z)-.05); rim=np.hypot(np.abs(d2+.05)-.0,z-.05)-.055; boss=ln(np.stack([p[:,0],y-.1,(z-.02)*1.3],1))-.2
        cr=np.maximum(np.minimum(np.abs(p[:,0])-.055,np.abs(y-.1)-.055),d2+.06); cr=np.maximum(cr,np.abs(z-.05)-.035)
        riv=1e3*np.ones(len(p))
        for i in range(-1,2): riv=np.minimum(riv,np.sqrt((x-.5)**2+(y-.1-i*.3)**2+(z-.06)**2)-.035)
        return U((body*.8,0),(rim*.8,1),(boss*.7,1),(cr*.8,1),(riv*.8,1))
    c,a=render(sc,{0:dict(c=lambda p:np.array([.05,.13,.30])*(1+.5*nz(p,9)[:,None]),s=.5,g=18),1:dict(c=[.62,.56,.46],metal=1,s=1,g=26)},rimc=(.2,.65,1.5),bump=rough(.12))
    h=np.zeros((S,S)); q=X*7;w=Y*7*1.1547; 
    bg=backdrop((.12,.42,1),1,power=2.2)+rays(0,0,(.15,.45,1),2,30)*.8; ring=np.exp(-((R-.86)*26)**2)+.5*np.exp(-((R-.86)*8)**2); bg+=ring[...,None]*np.array([.25,.8,2])
    finish('Shield',over(bg,c,a)+sparks((.4,.9,2),3,50)*.7)
def heart2(x,y):
    x=np.abs(x); y=y+.5; a=np.hypot(x-.25,y-.75)-math.sqrt(2)/4; b=np.minimum(np.hypot(x,y-1),np.sqrt((x-.5*np.maximum(x+y,0))**2+(y-.5*np.maximum(x+y,0))**2))*np.sign(x-y); return np.where(x+y>1,a,b)
def heal():
    def sc(p):
        p=rot(p,'y',18); d=heart2(p[:,0]*.92,p[:,1]*.92+.02)/.92; z=np.abs(p[:,2]); h=.42*np.sqrt(np.clip(-d*2.2,0,1)); body=np.maximum(d,(z-h)*.6)
        f=np.abs(p[:,0]*.8+p[:,1]*.4)%.33-.16; body=body+.012*np.abs(f)/.16
        q=np.stack([np.abs(p[:,0]),p[:,1],p[:,2]],1); v=curve(q,[(.0,-.92,.12),(.34,-.82,.18),(.68,-.45,.16),(.86,.02,.06),(.8,.42,0)],.05,.016); lf=None
        for (x,y,an) in ((.36,-.92,-28),(.62,-.7,12),(.88,-.42,20),(.7,-.22,75),(1.0,-.02,48),(.76,.2,105),(.94,.42,72)):
            s=rot(q-np.array([x,y,.12]),'z',-an); e=(ln(s*np.array([1,2.1,3.2]))-.17)*.33; lf=e if lf is None else np.minimum(lf,e)
        return U((body*.7,0),(v,1),(lf,2))
    c,a=render(sc,{0:dict(c=[.05,.5,.2],s=1.1,g=50,e=lambda p:np.array([.05,.75,.28])*np.clip(.9-ln(p*np.array([1,1,.4]))*.9,0,1)[:,None]**1.5*2.2),1:dict(c=[.33,.24,.1],s=.3,g=12),2:dict(c=[.2,.42,.08],s=.5,g=16)},rimc=(.4,1.6,.5),bump=rough(.05,30))
    bg=backdrop((.1,.7,.25),11,power=2)+rays(0,0,(.4,1.2,.4),5,34,1.3); finish('Heal',over(bg,c,a)+sparks((.7,1.9,.6),6,70)*.8)
def bleed():
    def dr(p,c,s): q=(p-np.array(c))/s; return smin(ln(q)-.42,cap(q,(0,.1,0),(0,1.0,0),.30,.01),.12)*s
    def sc(p): return U((np.minimum.reduce([dr(p,(0,-.28,0),1.02),dr(p,(-.56,.12,-.3),.42),dr(p,(.6,.3,-.35),.36),dr(p,(.5,-.62,.1),.3)])*.8,0))
    c,a=render(sc,{0:dict(c=[.5,.008,.012],s=1.6,g=70,rim=.8)},rimc=(1.5,.12,.06),under=(1.2,.05,.02),amb=.1)
    bg=backdrop((.7,.02,.02),21,power=1.5); 
    for k,o in enumerate((-.42,0,.42)):
        u=(X+Y*.55-o); l=np.clip(1-((Y-X*.3)/1.05)**2,0,1); w=.055*l+1e-3; e=np.exp(-(u/w)**2)*(l>0); bg+=e[...,None]*np.array([2.2,.35,.12])+np.exp(-(u/(w*3.5))**2)[...,None]*l[...,None]*np.array([.7,.02,.02])
    f=fbm(22,8); sp=smooth(.66,.7,f)*smooth(.3,.8,R); bg=over(bg,np.ones((S,S,3))*np.array([.22,.0,.0]),sp*.8)
    finish('Bleed',over(bg,c,a)+sparks((1.6,.1,.05),7,40)*.5)
def root():
    r=np.random.default_rng(5); T=[]
    for i in range(9):
        a=i/9*6.28+.2; x,z=math.cos(a),math.sin(a); w=r.uniform(.8,1.15); T.append(([(x*1.15,-.98,z*.9),(x*.85*w,-.62,z*.7),(x*.72,-.15,z*.62),(x*.6+r.uniform(-.1,.1),.28,z*.5),(x*.32,.6+r.uniform(-.08,.12),z*.3),(x*.05+r.uniform(-.12,.12),.72+r.uniform(-.1,.1),z*.05)],r.uniform(.13,.18)))
    def sc(p):
        q=p+np.stack([nz(p,7),nz(p,7,2),nz(p,7,3)],1)*.035; d=None
        for t,w in T: e=curve(q,t,w,.018,.06); d=e if d is None else smin(d,e,.05)
        g=smin(p[:,1]+.93+.06*nz(p,5),d,.12)
        return U((d*.6,0),(g*.6,1),(sph(p,(0,-.12,0),.24),2))
    c,a=render(sc,{0:dict(c=[.34,.2,.1],s=.35,g=14),1:dict(c=[.13,.08,.045],s=.1,g=8),2:dict(c=[1,.7,.2],e=[2.6,1.5,.35],rim=0)},rimc=(1.1,.6,.12),bump=lambda p,n,m:n+np.stack([np.sin(p[:,0]*46+nz(p,5)*5),nz(p,18)*.4,np.sin(p[:,2]*46+nz(p,5,2)*5)],1)*.3)
    g=np.exp(-(np.hypot(X,Y+.12)*2.6)**2)[...,None]*np.array([1.3,.75,.15])
    finish('Root',over(backdrop((.6,.36,.08),31,power=1.7),c,a)+g*.8+sparks((1.8,1,.25),8,55)*.7)
def grasp():
    r=np.random.default_rng(8); V=[];TH=[]
    for k in range(3):
        pts=[]
        for i in range(27): t=i/26*6.283; tw=t*4+k*2.094; rr=.68+.1*math.cos(tw); pts.append((rr*math.cos(t),rr*math.sin(t),.12*math.sin(tw)))
        V.append(pts)
        for i in range(k,26,2):
            q=np.array(pts[i]); o=np.array([q[0],q[1],0]);o/=np.linalg.norm(o); s=1 if r.random()<.72 else -1; TH.append((q,q+o*s*r.uniform(.2,.34)+np.array([-o[1],o[0],0])*r.uniform(-.12,.12)+np.array([0,0,r.uniform(-.05,.2)])))
    def sc(p):
        p=rot(p,'x',-14); near=np.abs(np.hypot(p[:,0],p[:,1])-.68)<.75; v=None
        for t in V: e=curve(p,t,.075,.075,.02,1); v=e if v is None else np.minimum(v,e)
        th=None
        for a,b in TH: e=cap(p,a,b,.055,.004); th=e if th is None else np.minimum(th,e)
        ey=sph(p,(0,0,-.12),.4); return U((v*.8,0),(th*.8,1),(ey,2))
    def iris(p):
        p=rot(p,'x',-14); x=p[:,0];y=p[:,1]; r_=np.hypot(x,y); sl=np.abs(x)-.055*np.sqrt(np.clip(1-(y/.27)**2,0,1)); a=np.arctan2(y,x); f=(.55+.45*np.sin(a*23+np.sin(a*7)*3)); c=np.where((r_<.3)[:,None],np.stack([1.2*f+.3,1.5*f+.35,.12*f],1),np.array([.12,.2,.05])); c=c*np.where(sl<0,.0,1)[:,None]; return c*1.5
    c,a=render(sc,{0:dict(c=[.11,.27,.06],s=.5,g=20),1:dict(c=[.45,.36,.16],s=.7,g=30),2:dict(c=[.2,.25,.05],e=iris,s=1.3,g=80,rim=.4)},rimc=(.65,1.35,.12),bump=rough(.18,30))
    finish('Grasp',over(backdrop((.35,.6,.06),41,power=1.8),c,a)+sparks((1.3,1.7,.3),9,45)*.6)
def swords():
    def sw(p,ang,z):
        q=rot(p-np.array([0,0,z]),'z',ang); q=q+np.array([0,.12,0]); x=np.abs(q[:,0]);y=q[:,1];zz=np.abs(q[:,2]); w=.105-.02*np.clip(y,0,1); tip=np.clip((y-.75)/.32,0,1); w=w*(1-tip); blade=np.maximum(np.maximum(x*.6+zz*1.5-w*.62,-(y+.42)),y-1.08)
        full=np.maximum(-(zz-.012)*0+1,0)*0; guard=np.minimum(cap(q,(-.3,-.36,0),(0,-.44,0),.03,.05),cap(q,(.3,-.36,0),(0,-.44,0),.03,.05)); grip=cap(q,(0,-.45,0),(0,-.82,0),.042); grip=grip+.007*np.sin(y*75); pom=sph(q,(0,-.88,0),.075); return blade*.6,guard,grip,pom
    def sc(p):
        a=sw(p,38,.1);b=sw(p,-38,-.1); return U((a[0],0),(b[0],0),(a[1],1),(b[1],1),(a[2],2),(b[2],2),(a[3],1),(b[3],1))
    c,a=render(sc,{0:dict(c=[.3,.35,.43],metal=1,s=1.6,g=20,rim=.55),1:dict(c=[.75,.5,.18],metal=1,s=1.1,g=26),2:dict(c=[.2,.06,.04],s=.3,g=12)},rimc=(.5,.75,1.4),amb=.22,bump=rough(.05,40))
    bg=backdrop((.32,.42,.62),51,power=1.5)
    for r0,w0,ph in ((.82,.05,0.),(.66,.03,2.2),(.93,.022,4)): t=((A-ph)%(6.283))/6.283; bg+=(np.exp(-((R-r0)/w0/(.3+t))**2)*t**2)[...,None]*np.array([.45,.7,1.2])*.9
    fr=np.zeros((S,S)); t=((A-1)%(6.283))/6.283; fr=np.exp(-((R-.78)/.03/(.3+t))**2)*t**3*.4
    finish('Swords',over(bg,c,a)+fr[...,None]*np.array([1,1.4,2])+sparks((1,1.4,2.2),10,50)*.7)
def icebox():
    r=np.random.default_rng(12); C=[((0,-1,0),(0,1,0),1.9,.3)]
    for i in range(10): a=i*2.4; q=.38+.05*i; C.append(((math.cos(a)*q,-1,math.sin(a)*q*.8),(math.cos(a)*.5,1,math.sin(a)*.35),r.uniform(.75,1.35),r.uniform(.12,.19)))
    def cr(p,o,d,h,w):
        d=np.array(d)/np.linalg.norm(d); s=np.cross(d,[0,0,1.]);s/=np.linalg.norm(s);u=np.cross(s,d); q=p-np.array(o); y=q@d;x=q@s;z=q@u; m=None
        for k in range(3): e=np.abs(x*math.cos(k*1.047+.3)+z*math.sin(k*1.047+.3)); m=e if m is None else np.maximum(m,e)
        return np.maximum(np.maximum(m-w,(m*1.0+(y-h)*.62)*.85),-y)
    def sc(p): 
        d=[(cr(p,*k)*.85,0) for k in C]; return U(*d)
    c,a=render(sc,{0:dict(c=lambda p:np.array([.16,.42,.62])*(1+.6*nz(p,6)[:,None]),s=1.4,g=40,e=lambda p:np.array([.03,.22,.42])*(1+np.clip(p[:,1:2]+.3,0,2)))},rimc=(.55,1.3,1.7),amb=.25)
    def cap(a,b,ra,rb):
        dx,dy=b[0]-a[0],b[1]-a[1]; k=np.clip(((np.abs(X)-a[0])*dx+(Y-a[1])*dy)/(dx*dx+dy*dy),0,1); return np.hypot(np.abs(X)-a[0]-k*dx,Y-a[1]-k*dy)-(ra+(rb-ra)*k)
    fig=np.hypot(X/.82,Y-.40)-.082
    for q in (cap((0,.33),(0,.25),.035,.04),cap((0,.235),(.115,.205),.04,.045),cap((.03,.2),(.02,-.1),.09,.065),cap((.13,.2),(.185,-.02),.036,.028),cap((.185,-.02),(.175,-.2),.027,.02),cap((.05,-.12),(.075,-.4),.055,.04),cap((.075,-.4),(.08,-.68),.038,.025)): fig=smin(fig,q,.03)
    f=smooth(.012,-.02,fig); cc=over(c,np.array([.015,.07,.14])[None,None]*np.ones((S,S,1)),f*.86*a)
    v=np.abs(fbm(13,5)-.5); cr_=np.exp(-(v*70)**2)*a; cc+=cr_[...,None]*np.array([.6,1,1.2])*.55
    finish('IceBox',over(backdrop((.15,.5,.8),61,power=1.9),cc,a)+sparks((1,1.6,2),14,80,(.003,.011))*.7)
def chain():
    D=np.array([.72,.69,0]);D/=np.linalg.norm(D)
    def link(p,c,tw):
        q=p-np.array(c); y=q@D; x=q@np.array([D[1],-D[0],0]); z=q[:,2]; ca,sa=math.cos(tw),math.sin(tw); x,z=ca*x-sa*z,sa*x+ca*z; yy_=np.maximum(np.abs(y)-.2,0); return np.hypot(np.hypot(x,yy_)-.19,z)-.075
    P_=[tuple(D*(i*.47-1.18)) for i in range(4)]
    hk=[D*.32+np.array([0,0,.0]),D*.62,D*.86+np.array([.1,-.03,.05]),D*.82+np.array([.32,-.24,.08]),D*.52+np.array([.42,-.42,.06]),D*.2+np.array([.36,-.36,0])]
    def sc(p):
        return U(*[(link(p,c,.35+i%2*1.4),0) for i,c in enumerate(P_)],(curve(p,hk,.115,.012,.05)*.8,1),(link(p,tuple(D*.3),1.75),0))
    c,a=render(sc,{0:dict(c=lambda p:np.array([.36,.3,.27])*(1+.5*nz(p,14)[:,None]),metal=1,s=1,g=20),1:dict(c=[.5,.42,.36],metal=1,s=1.2,g=24,e=lambda p:np.array([1.8,.45,.06])*np.clip((p@np.array([.75,-.65,.1])-.12)*2,0,1)[:,None])},rimc=(1.6,.6,.14),amb=.16,bump=rough(.18,26))
    bg=backdrop((.75,.28,.05),71,power=1.7); s=np.exp(-(((X-Y)/.5)*5)**2)*smooth(-1,.6,X+Y); bg+=s[...,None]*np.array([.7,.25,.04])
    finish('Chain',over(bg,c,a)+sparks((2.2,.9,.2),15,90,(.003,.013),.35,.2,1)*.9)
def blind():
    def sc(p):
        e=ln(p-np.array([0,0,-.3]))-.66; x,y,z=p.T; al=np.maximum(np.hypot(x,y+.5)-.95,np.hypot(x,y-.5)-.95); h=.24-.42*x*x-.3*y*y
        sk=(z-h)*.6; br=curve(p,[(-1,.3,-.1),(-.55,.66,.16),(0,.7,.24),(.55,.66,.16),(1,.3,-.1)],.1,.1,.08); sk=smin(sk,br,.2); sk=np.maximum(sk,-al*.8+.0); sk=np.maximum(sk,-(z+.5)); rim=np.hypot(al,z-h-.02)-.055; sk=smin(sk,rim*.8,.06)
        return U((e,0),(sk*.8,1))
    def eye(p):
        x,y=p[:,0],p[:,1]; r_=np.hypot(x,y); a=np.arctan2(y,x); f=.5+.5*np.sin(a*31+np.sin(a*9)*2.5); c=np.where((r_<.3)[:,None],np.stack([.95*f+.35,.3*f+.08,1.7*f+.5],1),np.array([.1,.06,.13])); c*=np.where(r_<.13,0,1)[:,None]; c+=np.exp(-((r_-.3)*40)**2)[:,None]*np.array([.4,.05,.8]); return c
    c,a=render(sc,{0:dict(c=[.4,.34,.42],e=eye,s=1.5,g=90,rim=.1),1:dict(c=[.2,.13,.23],s=.4,g=14)},rimc=(.7,.25,1.5),amb=.12,bump=rough(.22,30))
    im=over(backdrop((.35,.12,.7),81,power=1.4),c,a); f=fbm(82,3); f2=fbm(83,7); sm=smooth(.42,.75,f*.6+f2*.35+.5*np.abs(Y+.05*np.sin(X*6)+.2*X)-.12); im=over(im,np.array([.045,.012,.085])[None,None]*(1+3*f2[...,None]**2),sm*.93)
    u=X*.5+Y+.0; l=np.clip(1-(X/.98)**2,0,1); w=.05*l+1e-3; im=over(im,np.zeros((S,S,3))+.004,np.exp(-(u/(w*1.7))**2)*(l>0)*.9); im+=np.exp(-((u-.05*l)/(.018*l+1e-3))**2)[...,None]*(l>0)[...,None]*np.array([1.4,.5,2.4])
    finish('Blind',im+sparks((1,.35,2),16,45)*.6)
def storm():
    f=fbm(91,3);f2=fbm(92,6);h=smooth(-.05,.75,Y+(f-.5)*.9+.12*np.cos(X*3)); c=np.zeros((S,S,3))+np.array([.035,.03,.085]); c+=(smooth(.2,-1,Y)*.12)[...,None]*np.array([.5,.4,1.2])
    gy=np.gradient(gaussian_filter(f*.6+f2*.4,2),axis=0)*60; cl=np.clip(.22+gy*.55+f2*.32,0,1.4); c=over(c,np.clip(cl,.05,2)[...,None]**1.4*np.array([.5,.4,.95]),h)
    V=np.zeros((S,S)); main,pts=bolt([(.08,.62),(-.14,.1),(.12,-.3),(-.05,-.9)],4,11,.13); V+=main
    for k,(i,e,w) in enumerate(((14,(-.75,-.45),5),(40,(.72,-.6),5),(70,(-.5,-.85),4),(4,(.8,.3),4))): b,_=bolt([pts[i],e],20+k,w,.15); V+=b
    c+=glow(V,(.62,.5,1.5),.45); c+=(np.exp(-((X-.05)**2*5+(Y-.6)**2*9)))[...,None]*np.array([.3,.22,.75]); r=np.random.default_rng(3); im=Image.new('F',(S,S));d=ImageDraw.Draw(im)
    for i in range(170): x=r.uniform(0,S*1.1);y=r.uniform(S*.3,S);l=r.uniform(12,42); d.line([x,y,x-l*.22,y+l],fill=float(r.uniform(.15,.6)),width=int(r.integers(1,3)))
    c+=np.array(im)[...,None]*np.array([.4,.42,.85]); g=np.exp(-((Y+.92)*9)**2)*np.exp(-(X*1.6)**2); c+=g[...,None]*np.array([1.2,.9,2.4]); finish('Storm',c)
def explosive():
    cr=fbm(101,5); 
    def cracks(p):
        v=nz(p,5.5)+.6*nz(p,11,1); e=np.exp(-(v*7)**2); return e
    def sc(p): 
        cap_=np.maximum(np.abs(rot(p,'z',-24)[:,1]-.6)-.07,np.hypot(rot(p,'z',-24)[:,0],p[:,2])-.17); return U((sph(p,(0,-.08,0),.62),0),(cap_,1),(curve(rot(p,'z',-24),[(0,.64,0),(.02,.8,.02),(.14,.92,.05)],.03,.022),2))
    c,a=render(sc,{0:dict(c=[.09,.07,.075],s=.8,g=30,e=lambda p:cracks(p)[:,None]*np.array([3.4,.85,.1])),1:dict(c=[.5,.36,.16],metal=1,s=1,g=24),2:dict(c=[.3,.2,.1])},rimc=(2.1,.75,.12),under=(1.4,.4,.05),amb=.12,bump=rough(.15,24))
    f=fbm(102,4);f2=fbm(103,9); w=R+(f-.5)*.7+(f2-.5)*.25; fire=smooth(1.15,.25,w); bg=fire[...,None]**np.array([.8,1.9,4.2])*np.array([2.1,1.25,.5]); bg=bg*(.35+.95*f2[...,None])+rays(0,0,(1.3,.5,.08),17,40,1.5)*.8+np.array([.03,.008,.004])
    sp=np.exp(-(np.hypot(X-.4,Y-.86)*7)**2); im=over(bg,c,a)+sp[...,None]*np.array([3,2,.8]); finish('Explosive',im+sparks((2.4,1.1,.25),18,110,(.004,.016),0,0,1)*.9)
def skullsc(p):
    q=rot(p,'x',4); x=np.abs(q[:,0]); m=np.stack([x,q[:,1],q[:,2]],1); cran=ln((q-np.array([0,.2,-.08]))/np.array([.6,.6,.66]))*.6-.6; cheek=sph(m,(.34,-.12,.32),.17); jaw=smin(box(m,(0,-.5,.2),(.17,.1,.1),.08),box(m,(0,-.64,.24),(.08,.05,.08),.08),.1); up=box(m,(0,-.28,.3),(.2,.12,.14),.08); d=smin(smin(smin(cran,cheek,.12),up,.12),jaw,.05)
    eye=ln((m-np.array([.225,.02,.56]))/np.array([1.05,.95,1.3]))-.165; nose=np.maximum(np.abs(q[:,0])*1.5+(q[:,1]+.13)*.8-.1,-(q[:,1]+.27)); nose=np.maximum(nose,-(q[:,2]-.25)); d=-smin(-d,eye,.04); d=np.maximum(d,-nose); temple=sph(m,(.68,-.02,.1),.2); d=-smin(-d,temple,.1)
    te=np.maximum(np.abs(((q[:,0]+.045)%.09)-.045)*-1+.008,-9); g=np.maximum(np.maximum(np.abs((q[:,0]%.09)-.045)-.009,np.abs(q[:,1]+.41)-.1),x-.24); g=np.maximum(g,-(q[:,2]-.3)); d=np.maximum(d,-g); g2=np.maximum(np.maximum(np.abs(q[:,1]+.41)-.008,x-.26),-(q[:,2]-.3)); return np.maximum(d,-g2)
def skull(tint=None):
    def sc(p): return U((skullsc(p)*.7,0),(np.minimum(sph(p,(.225,.03,.3),.06),sph(p,(-.225,.03,.3),.06)),1))
    return render(sc,{0:dict(c=[.52,.45,.34],s=.35,g=16),1:dict(c=[1,.5,.1],e=[3,.7,.1],rim=0)},rimc=(.9,.35,.1),amb=.14,bump=rough(.16,20))
def emblem(): c,a=skull(); finish('Skull',c,a,False)
def stun():
    c,a=skull(); bg=backdrop((.75,.6,.1),111,power=1.8); sw=np.exp(-((((A+R*7)/6.283*3)%1-.5)*4)**2)*smooth(.15,.5,R)*.6; bg+=sw[...,None]*np.array([.9,.7,.12]); im=over(bg,c,a); r=np.random.default_rng(2); v=np.zeros((S,S))
    for i in range(7):
        t=i/7*6.28+.3; x,y=.78*math.cos(t),.5+.2*math.sin(t); d=np.hypot(X-x,Y-y); an=np.arctan2(Y-y,X-x); v+=np.exp(-(d/(.045+.06*np.abs(np.cos(an*2.5))**6))**2)*1.6
    finish('Stun',im+v[...,None]*np.array([1.7,1.4,.4])+gaussian_filter(v,9)[...,None]*np.array([1.2,.9,.15]))
ALL=dict(shield=shield,heal=heal,bleed=bleed,root=root,grasp=grasp,swords=swords,icebox=icebox,chain=chain,blind=blind,storm=storm,explosive=explosive,emblem=emblem,stun=stun)
def go(n):
    import time;t=time.time()
    try: ALL[n](); return f'{n} {time.time()-t:.0f}s'
    except Exception as e:
        import traceback; return n+' FAIL '+traceback.format_exc()[-500:]
if __name__=='__main__':
    names=sys.argv[1:] or list(ALL)
    with Pool(6) as p:
        for r in p.imap_unordered(go,names): print(r,flush=True)
    fs=['Shield','Heal','Bleed','Root','Storm','Chain','Swords','IceBox','Grasp','Blind','Explosive','Stun','Skull']; import os
    s=Image.new('RGB',(5*300,3*300),(30,28,26))
    for i,f in enumerate(fs):
        if os.path.exists(OUT+f+'.png'): m=Image.open(OUT+f+'.png').convert('RGBA').resize((296,296)); s.paste(m,(i%5*300,i//5*300),m)
    s.save(OUT+'sheet.png')
