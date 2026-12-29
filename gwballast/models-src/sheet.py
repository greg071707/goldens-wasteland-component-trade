# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Contact sheets of the written .gwm files, seen the way the game draws them (faces from behind left out).
    python3 sheet.py <gwm dir> <out.jpg> <px> <name>[,name...] [views]"""
import sys, math
import numpy as np, numba as nb
from PIL import Image, ImageDraw
import meshkit as K
VIEWS=[(-38,22),(38,22),(142,22),(-142,22),(-38,-35),(0,89),(0,0),(90,0)]
def load(p):
    v=[];T=[];C=[];mat=None
    for l in open(p):
        q=l.split()
        if q[0]=='V': v.append([float(x) for x in q[1:7]])
        elif q[0]=='M': mat=K.ICON_COLORS.get(q[1],(150,150,150,.3))
        elif q[0]=='T': T.append([int(x) for x in q[1:4]]);C.append(mat)
    v=np.array(v);T=np.array(T);return v[:,:3][T],v[:,3:][T],np.array(C,float)
@nb.njit(cache=True)
def ras(sx,sy,sz,vn,cols,S,L1,L2,H,view):
    zb=np.full((S,S),1e9);im=np.zeros((S,S,3));al=np.zeros((S,S))
    for i in range(len(sx)):
        x0=max(0,int(sx[i].min()));x1=min(S-1,int(sx[i].max())+1);y0=max(0,int(sy[i].min()));y1=min(S-1,int(sy[i].max())+1)
        den=(sy[i,1]-sy[i,2])*(sx[i,0]-sx[i,2])+(sx[i,2]-sx[i,1])*(sy[i,0]-sy[i,2])
        if abs(den)<1e-9: continue
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                X=x+.5;Y=y+.5
                a=((sy[i,1]-sy[i,2])*(X-sx[i,2])+(sx[i,2]-sx[i,1])*(Y-sy[i,2]))/den
                b=((sy[i,2]-sy[i,0])*(X-sx[i,2])+(sx[i,0]-sx[i,2])*(Y-sy[i,2]))/den
                c=1-a-b
                if a<-1e-6 or b<-1e-6 or c<-1e-6: continue
                z=a*sz[i,0]+b*sz[i,1]+c*sz[i,2]
                if z>=zb[y,x]: continue
                n=a*vn[i,0]+b*vn[i,1]+c*vn[i,2];n=n/max(np.sqrt((n*n).sum()),1e-9)
                sh=.34+.6*max(0,(n*L1).sum())+.2*max(0,(n*L2).sum())
                sp=max(0,(n*H).sum())**24*cols[i,3]+(1-min(1,max(0,(n*view).sum())))**3*.2
                zb[y,x]=z;al[y,x]=1
                for k in range(3): im[y,x,k]=cols[i,k]/255*sh+sp*.85
    return im,al,zb
def view(P,N,C,yaw,pitch,size,fit,ss=2):
    S=size*ss;yw,pt=math.radians(yaw),math.radians(pitch)
    Ry=np.array([[math.cos(yw),0,math.sin(yw)],[0,1,0],[-math.sin(yw),0,math.cos(yw)]])
    Rx=np.array([[1,0,0],[0,math.cos(pt),math.sin(pt)],[0,-math.sin(pt),math.cos(pt)]])
    M=Rx@Ry;v=P@M.T;vn=N@M.T
    keep=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])[:,2]>0
    v,vn,C=v[keep],vn[keep],C[keep]
    s=S/(fit*1.62)
    n=lambda a:np.array(a)/np.linalg.norm(a)
    w=np.array([0,0,-1.]);L1=n((-.45,.75,-.5))
    im,al,zb=ras(S/2-v[...,0]*s,S/2-v[...,1]*s,v[...,2].copy(),vn.copy(),C,S,L1,n((.7,.2,-.3)),n(L1+w),w)
    from scipy.ndimage import minimum_filter
    near=minimum_filter(zb,size=max(3,S//40));oc=np.clip((np.where(zb>1e8,0,zb)-near)/(fit*.3),0,1);im*=(1-.35*oc)[...,None]
    bg=np.array([.45,.5,.55]);im=np.where(al[...,None]>0,im,bg)
    return Image.fromarray((np.clip(im,0,1)*255).astype(np.uint8)).resize((size,size),Image.LANCZOS)
if __name__=='__main__':
    d,o,px=sys.argv[1],sys.argv[2],int(sys.argv[3]);names=sys.argv[4].split(',')
    vs=[VIEWS[int(c)] for c in (sys.argv[5] if len(sys.argv)>5 else '01234567')]
    im=Image.new('RGB',(px*len(vs),px*len(names)))
    for r,nm in enumerate(names):
        P,N,C=load(d+'/'+nm+'.gwm');fit=abs(P).max()*2
        for c,(y,p) in enumerate(vs): im.paste(view(P,N,C,y,p,px,fit),(c*px,r*px))
        ImageDraw.Draw(im).text((5,r*px+4),nm,fill=(255,255,0))
    im.save(o,quality=90)
