# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Finds faces that lie in (nearly) the same place and look the same way: they blink in game.
    python3 check_flicker.py <gwm dir> <name>[,name...]"""
import sys
import numpy as np
from collections import Counter
def run(d,nm,tol=.0011):
    v=[];T=[];M=[];mat=''
    for l in open(d+'/'+nm+'.gwm'):
        q=l.split()
        if q[0]=='V': v.append([float(x) for x in q[1:4]])
        elif q[0]=='M': mat=q[1]
        elif q[0]=='T': T.append([int(x) for x in q[1:4]]);M.append(mat)
    P=np.array(v)[np.array(T)];M=np.array(M)
    n=-np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]);ar=np.linalg.norm(n,axis=1);n/=np.maximum(ar,1e-12)[:,None]
    ok=ar>1e-5;P,M,n,ar=P[ok],M[ok],n[ok],ar[ok]
    lo,hi=P.min(1)-tol,P.max(1)+tol
    B=np.abs(P).max()*2;tol*=B/2.5
    bad=Counter();where={}
    # sample points of every triangle against all others in chunks
    W=np.array([[1/3]*3,[.6,.2,.2],[.2,.6,.2],[.2,.2,.6]])
    for i in range(len(P)):
        c=np.where((lo<=hi[i]).all(1)&(hi>=lo[i]).all(1)&(n@n[i]>.9995))[0];c=c[c>i]
        if not len(c):continue
        dist=np.abs(((P[c,0]-P[i].mean(0))*n[i]).sum(1));c=c[dist<tol]
        for j in c:
            for a,b in((i,j),(j,i)):
                S=W@P[a];e0,e1=P[b,1]-P[b,0],P[b,2]-P[b,0];r=S-P[b,0]
                g=np.array([[e0@e0,e0@e1],[e0@e1,e1@e1]]);det=np.linalg.det(g)
                if det<1e-14:continue
                uv=np.linalg.solve(g,np.stack([r@e0,r@e1])).T
                if ((uv>1e-3).all(1)&(uv.sum(1)<.999)).any():
                    k=tuple(sorted((M[i],M[j])))
                    if k[0]!=k[1] or 1:
                        bad[k]+=1;where.setdefault(k,np.round(P[a].mean(0)/B,3).tolist())
                    break
    return nm,[(k,c,where[k]) for k,c in bad.most_common(9)]
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(4) as p:
        for nm,r in p.starmap(run,[(sys.argv[1],x) for x in sys.argv[2].split(',')]):
            print(nm,'clean' if not r else '')
            for x in r: print('   ',x)
