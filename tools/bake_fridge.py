"""bake_fridge.py in.fbx out.bin -- turns the fridge from Jumpscare Saber into the small file the casino reads: parts, colours, places and normals, metres, Unity's axes."""
import struct,sys,zlib,math
d=open(sys.argv[1],'rb').read()
def node(p):
    end,n,l=struct.unpack('<III',d[p:p+12]); p+=12; nl=d[p]; name=d[p+1:p+1+nl].decode(); p+=1+nl
    if end==0: return None,p
    pr=[]
    for _ in range(n):
        t=chr(d[p]); p+=1
        if t in 'YCIFDL': f={'Y':'<h','C':'<b','I':'<i','F':'<f','D':'<d','L':'<q'}[t]; s=struct.calcsize(f); pr.append(struct.unpack(f,d[p:p+s])[0]); p+=s
        elif t in 'fdlib': c,e,z=struct.unpack('<III',d[p:p+12]); p+=12; r=d[p:p+z]; p+=z; r=zlib.decompress(r) if e else r; pr.append(struct.unpack('<%d%s'%(c,{'f':'f','d':'d','l':'q','i':'i','b':'b'}[t]),r))
        else: z=struct.unpack('<I',d[p:p+4])[0]; p+=4; pr.append(d[p:p+z] if t=='R' else d[p:p+z].decode('utf8','replace')); p+=z
    k=[]
    while p<end:
        c,p=node(p)
        if c is None: break
        k.append(c)
    return (name,pr,k),end
top=[]; p=27
while p<len(d):
    c,p=node(p)
    if c is None: break
    top.append(c)
kid=lambda n,x: next((c for c in n[2] if c[0]==x),None)
def prop(n,x,default):
    q=kid(n,'Properties70')
    for c in (q[2] if q else []):
        if c[1][0]==x: return tuple(c[1][4:7])
    return default
O=next(t for t in top if t[0]=='Objects'); L=[c[1] for c in next(t for t in top if t[0]=='Connections')[2]]
geo={c[1][0]:c for c in O[2] if c[0]=='Geometry'}; mod={c[1][0]:c for c in O[2] if c[0]=='Model'}; mat={c[1][0]:c for c in O[2] if c[0]=='Material'}; mats=list(mat)
nm=lambda c:c[1][1].split('\0')[0]
parts=[[] for _ in range(4)] # body, arm +x, arm -x, pupils
def part(n):
    if n.startswith('Pup'): return 3
    if n in('Arm1','Palm1','Th1') or n[:2]=='F1': return 1
    if n in('Arm-1','Palm-1','Th-1') or n[:3]=='F-1': return 2
    return 0
for g,o in [(l[1],l[2]) for l in L if l[1] in geo and l[2] in mod]:
    m=mod[o]; T=prop(m,'Lcl Translation',(0,0,0)); R=[math.radians(a) for a in prop(m,'Lcl Rotation',(0,0,0))]; S=prop(m,'Lcl Scaling',(1,1,1)); parent=[l[2] for l in L if l[1]==o]; assert parent==[0],(nm(m),parent)
    def rot(v):
        x,y,z=v; c,s=math.cos(R[0]),math.sin(R[0]); y,z=c*y-s*z,s*y+c*z; c,s=math.cos(R[1]),math.sin(R[1]); x,z=c*x+s*z,-s*x+c*z; c,s=math.cos(R[2]),math.sin(R[2]); return (c*x-s*y,s*x+c*y,z)
    G=geo[g]; V=kid(G,'Vertices')[1][0]; I=kid(G,'PolygonVertexIndex')[1][0]; ln=kid(G,'LayerElementNormal'); N=kid(ln,'Normals')[1][0]; how=kid(ln,'MappingInformationType')[1][0]; ref=kid(ln,'ReferenceInformationType')[1][0]; ni=kid(ln,'NormalsIndex'); lm=kid(G,'LayerElementMaterial'); mi=kid(lm,'Materials')[1][0] if lm else (0,); ms=[l[1] for l in L if l[2]==o and l[1] in mat]
    face=[]; k=0; f=0
    for i,v in enumerate(I):
        q=v if v>=0 else ~v; j=i if how=='ByPolygonVertex' else q
        if ref=='IndexToDirect' and ni: j=ni[1][0][j]
        w=rot([V[q*3+a]*S[a] for a in range(3)]); w=[(w[a]+T[a])/100 for a in range(3)]; u=rot([N[j*3+a]/S[a] for a in range(3)]); z=math.sqrt(sum(a*a for a in u)) or 1; face.append(((-w[0],w[1],w[2]),(-u[0]/z,u[1]/z,u[2]/z)))
        if v<0:
            idx=mi[f] if len(mi)>1 else mi[0]; parts[part(nm(m))].append((mats.index(ms[idx]),face[::-1])); face=[]; f+=1
b=bytearray(struct.pack('<B',len(mats)))
for i in mats: c=prop(mat[i],'DiffuseColor',(.8,.8,.8)); n=nm(mat[i]).encode(); b+=struct.pack('<B',len(n))+n+bytes(int(max(0,min(1,x))*255+.5) for x in c)
b+=struct.pack('<B',len(parts)); tri=0
for q in parts:
    seen={}; vs=[]; tr=[]
    for m,f in q:
        ids=[]
        for w,u in f:
            key=(m,)+tuple(round(x*4000) for x in w)+tuple(round(x*127) for x in u)
            if key not in seen: seen[key]=len(vs); vs.append(key)
            ids.append(seen[key])
        for i in range(1,len(ids)-1): tr+=[ids[0],ids[i],ids[i+1]]
    b+=struct.pack('<HH',len(vs),len(tr)//3); tri+=len(tr)//3
    for k in vs: b+=struct.pack('<Bhhhbbb',*k)
    b+=struct.pack('<%dH'%len(tr),*tr); X=[[k[a]/4000 for k in vs] for a in(1,2,3)]; print(len(vs),[(round(min(x),2),round(max(x),2)) for x in X])
z=zlib.compressobj(9,zlib.DEFLATED,-15); o=z.compress(bytes(b))+z.flush(); open(sys.argv[2],'wb').write(o); print(tri,'triangles',len(b),'bytes, packed',len(o),[nm(mat[i]) for i in mats])
