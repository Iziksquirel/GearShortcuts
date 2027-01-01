# Runs the game's own Shortcuts menu code with the blocks put in (Unicorn). Usage: python3 test_shortcuts.py <Epitaph.exe>
import sys,struct,re
from unicorn import *; from unicorn.x86_const import *
EXE=sys.argv[1]
NOTES,CAVE,HEAP,MENU,STK,OUT=0x20000000,0x13F000000,0x30000000,0x40000000,0x50000000,0x60000000
R={n[11:]:v for n,v in globals().items() if n.startswith('UC_X86_REG_')}
f32=lambda x:struct.unpack('<f',struct.pack('<I',x&0xffffffff))[0]
M64=(1<<64)-1
class E:
    def __init__(s,exe=EXE):
        d=open(exe,'rb').read(); u=s.u=Uc(UC_ARCH_X86,UC_MODE_64); u.mem_map(0x140000000,0x4200000)
        for v,r,n in ((0x1000,0x400,0x1544000),(0x1545000,0x1544400,0x2b3ce00),(0x4082000,0x4081200,0x53400)): u.mem_write(0x140000000+v,d[r:r+n])
        for a in (NOTES,CAVE,MENU,STK,OUT): u.mem_map(a,0x100000)
        u.mem_map(HEAP,0x8000000)
        for a,v in ((0x141545990,0x140000100),(0x141545998,0x140000200),(0x1415451C8,0x140000400),(0x141545310,0x140000500)): u.mem_write(a,struct.pack('<Q',v))
        s.over={}; s.log=[]; s.heap=HEAP
        pe=struct.unpack_from('<I',d,0x3c)[0]; tls=struct.unpack_from('<I',d,pe+24+112+9*8)[0]
        t=struct.unpack('<QQQQII',bytes(u.mem_read(0x140000000+tls,40))); TEB=0x70000000; u.mem_map(TEB,0x100000)
        u.mem_write(TEB+0x58,struct.pack('<Q',TEB+0x1000)); u.mem_write(TEB+0x2000,bytes(u.mem_read(t[0],t[1]-t[0])))
        for i in range(64): u.mem_write(TEB+0x1000+8*i,struct.pack('<Q',TEB+0x2000))
        u.reg_write(UC_X86_REG_GS_BASE,TEB)
        for a in (0x140000300,0x140C30D30,0x140000500,0x1414C8E16,0x1414C8E1C,0x1414C8E22,0x1414C8E28,0x1414C8E64,0x1414C8E6A,0x140000100,0x140000200,0x140000400,0x140716570,0x1407FAAE0,0x14041b0e0): u.hook_add(UC_HOOK_CODE,s.hook,begin=a,end=a)
        u.hook_add(UC_HOOK_MEM_FETCH_UNMAPPED,lambda u,t,a,n,v,_:print('bad fetch',hex(a),'from',hex(s.q(s.reg('RSP'))&M64)) and False)
        u.mem_map(0x4070000,0x60000); u.hook_add(UC_HOOK_CODE,s.imp,begin=0x4070000,end=0x40d0000); s.seen=set()
        s.reset()
    def imp(s,u,a,n,_):
        name=bytes(u.mem_read(0x140000000+a+2,40)).split(b'\0')[0].decode(); s.seen.add(name)
        if name=='ProcessPrng': u.mem_write(s.reg('RCX'),b'\x11'*s.reg('RDX')); s.ret(1)
        elif name in ('WakeByAddressAll','WakeByAddressSingle','AcquireSRWLockExclusive','ReleaseSRWLockExclusive','AcquireSRWLockShared','ReleaseSRWLockShared'): s.ret(1)
        else: print('import',name,'from',hex(s.q(s.reg('RSP')))); u.emu_stop()
    def reset(s):
        for a in (NOTES,MENU,STK,OUT): s.u.mem_write(a,(b'\xcd' if a==STK else b'\0')*0x100000)
        s.live={}; s.log=[]
    def rw(s,a,v,f):
        if v is None: return struct.unpack(f,s.u.mem_read(a,struct.calcsize(f)))[0]
        s.u.mem_write(a,struct.pack(f,v))
    def q(s,a,v=None): return s.rw(a,v,'<q')
    def i(s,a,v=None): return s.rw(a,v,'<I')
    def w(s,a,v=None): return s.rw(a,v,'<H')
    def b(s,a,v=None): return s.rw(a,v,'<B')
    def f(s,a,v=None): return s.rw(a,v,'<f')
    def mem(s,a,n): return bytes(s.u.mem_read(a,n))
    def reg(s,r,v=None): return s.u.reg_read(R[r]) if v is None else s.u.reg_write(R[r],v)
    def arg(s,i): return s.q(s.reg('RSP')+8+8*i)&M64
    def ret(s,rax=None):
        sp=s.reg('RSP'); assert sp%16==8,'stack not aligned'
        s.u.mem_write(sp+8,b'\xdd'*32); s.reg('RIP',s.q(sp)&M64); s.reg('RSP',sp+8)
        for r in ('RCX','RDX','R8','R9','R10','R11'): s.reg(r,0xDEAD0000DEAD)
        for i in range(6): s.u.reg_write(R['XMM%d'%i],0xABABABABABABABABABABABAB)
        s.reg('RAX',0xDEAD if rax is None else rax)
    def alloc(s,n): a=s.heap; s.heap+=(n+31)&~15; s.live[a]=n; s.u.mem_write(a,b'\xcc'*n); return a
    def hook(s,u,a,n,_):
        if a in s.over: s.over[a](s)
        elif a==0x140000300: u.emu_stop()
        elif a==0x140C30D30: s.ret(s.alloc(s.reg('R8')))
        elif a==0x1414C8E22: u.mem_write(s.reg('RCX'),bytes([s.reg('RDX')&255])*s.reg('R8')); s.ret(s.reg('RCX'))
        elif a==0x1414C8E28:
            n=s.reg('R8'); x,y=bytes(u.mem_read(s.reg('RCX'),n)),bytes(u.mem_read(s.reg('RDX'),n)); s.ret(0 if x==y else (1 if x>y else M64))
        elif a in (0x1414C8E64,0x1414C8E6A):
            import math; v=(math.ceil if a==0x1414C8E64 else math.floor)(f32(s.reg('XMM0'))); s.ret(); s.u.reg_write(R['XMM0'],struct.unpack('<I',struct.pack('<f',v))[0])
        elif a in (0x140000500,0x1414C8E16,0x1414C8E1C): u.mem_write(s.reg('RCX'),bytes(u.mem_read(s.reg('RDX'),s.reg('R8')))); s.ret(s.reg('RCX'))
        elif a==0x140000100: s.ret(1)
        elif a==0x140000200: del s.live[s.reg('R8')]; s.ret(1)
        elif a==0x140000400:
            p,n=s.reg('R8'),s.reg('R9'); o=s.live.pop(p); m=s.alloc(n); u.mem_write(m,bytes(u.mem_read(p,min(o,n)))); s.ret(m)
        elif a==0x140716570: s.log.append(('text',f32(s.reg('XMM3')),f32(s.arg(4)),bytes(u.mem_read(s.arg(5),s.arg(6))).decode('utf8','replace'),hex(s.arg(7)&0xffffffff))); s.ret()
        elif a==0x1407FAAE0:
            p,c=s.reg('RCX'),s.reg('RDX'); s.log.append(('window',c,[(s.f(p+0x78*i+0x28),s.f(p+0x78*i+0x2c),s.i(p+0x78*i+0x10),hex(s.b(p+0x78*i+0x60))) for i in range(c)])); s.ret()
    def call(s,f,rcx=MENU,rdx=OUT,r8=OUT+0x100,r9=0,stack=()):
        keep={r:0x1111111100+i for i,r in enumerate(('RBX','RSI','RDI','R12','R13','R14','R15','RBP'))}
        for r,v in keep.items(): s.reg(r,v)
        s.u.reg_write(R['XMM6'],77); s.log=[]; sp=STK+0x80000-8
        for r,v in (('RCX',rcx),('RDX',rdx),('R8',r8),('R9',r9),('RSP',sp)): s.reg(r,v)
        s.q(sp,0x140000300)
        for i,x in enumerate(stack): s.q(sp+0x28+8*i,x)
        s.u.emu_start(f,0,count=0); assert s.reg('RIP')==0x140000300,hex(s.reg('RIP'))
        for r,v in keep.items(): assert s.reg(r)==v,r
        assert s.reg('RSP')==sp+8 and s.u.reg_read(R['XMM6'])==77
        return s.reg('RAX')
def shortcuts_menu(e,state,slot=0):
    e.q(MENU+0x1608,0); e.q(MENU+0x1610,1); e.b(MENU+0x1663,state); e.b(MENU+0x1665,slot); e.b(MENU+0x5384,8); e.w(MENU+0x51ba,2); e.w(MENU+0x51c0,2)
    e.i(MENU+0x5160,0x80); e.i(MENU+0x5164,0x7f); e.b(MENU+0x164c,0xff); e.i(MENU+0x4fe4,0x80); [e.i(MENU+a,0x80) for a in (0x162c,0x1630,0x1638,0x163c)]; e.b(MENU+0x1664,state); e.b(MENU+0x4258,0xff); e.b(MENU+0x4250,0xff)
    for a in (0x1628,0x1634,0x1640): e.i(MENU+a,2 if a<=0x1634 or state==0 else 0); 
    for a in (0x2770,0x2b30,0x2280,0x1668): e.q(MENU+a,-1)
from os.path import dirname,abspath,join
h=dirname(abspath(__file__)); src=open(join(h,'../GearShortcuts/Shortcuts.cs')).read(); gen=open(join(h,'../GearShortcuts/ShortcutCode.cs')).read()
CODE=bytearray(int(x,16) for x in re.findall(r'0x([0-9A-F]{2})\b',gen[:gen.index('What the game')]))
T=[int(x,0) for x in re.findall(r'0x[0-9A-F]+|\b0\b',src[src.index('long[] Table'):].split('];')[0])]
P=[(int(a),int(x,16)) for a,x in re.findall(r'\((\d), 0x([0-9A-F]+)\)',src)]
assert len(T)==21 and len(P)==7
off=struct.unpack('<8I',CODE[:32])
def patch(e):
    b=bytearray(CODE)
    for i,a in enumerate(T): struct.pack_into('<Q',b,off[7]+8*i,a or NOTES)
    e.u.mem_write(CAVE,bytes(b))
    for k,a in P:
        assert a//8==(a+4)//8
        e.u.mem_write(a,b'\xe9'+struct.pack('<i',CAVE+off[k]-(a+5)))
def snd(e): e.sounds.append(e.reg('RDX')&0xffffffff); e.ret()
def both():
    r=[]
    for p in (0,1):
        e=E(); e.patched=p; e.u.hook_add(UC_HOOK_CODE,e.hook,begin=0x1406B79E0,end=0x1406B79E0); e.over[0x1406B79E0]=snd; e.sounds=[]
        e.u.hook_add(UC_HOOK_CODE,e.hook,begin=0x1406259A0,end=0x1406259A0)
        def names(e): e.log.append(('names',)); e.ret()
        e.over[0x1406259A0]=names
        def win(e):
            p,c=e.reg('RCX'),e.reg('RDX'); e.log.append(('window',[(round(e.f(q+0x28),1),round(e.f(q+0x2c),1),round(e.f(q+0x30),1),round(e.f(q+0x34),1),e.i(q+0x5c),e.i(q+0x54)) for q in range(p,p+0x78*c,0x78)],e.arg(6)&0xffff)); e.ret()
        e.over[0x1407FAAE0]=win
        if p: patch(e)
        r.append(e)
    return r
A,B=both(); n=0
def eq(a,b,*m):
    global n; n+=1; assert a==b,(m,str(a)[:500],str(b)[:500])
LIST=MENU+0x38f0; WANT,PAGE=NOTES+0x10000,NOTES+0x20000; PID=bytes(range(1,17))
def setup(e,state,slot=0):
    e.reset(); e.sounds=[]; shortcuts_menu(e,state,slot); e.w(MENU+0x51c0,2)
    e.q(MENU+0x15f0,64); e.q(MENU+0x15f8,OUT+0x8000)                                            # the game's own sounds
    e.b(MENU+0x5346,1); e.u.mem_write(MENU+0x5347,PID); e.b(MENU+0x190,1); e.b(MENU+0x51e8,1); e.i(NOTES+0x10,1)
    for i in range(96): e.u.mem_write(LIST+22*i,bytes([1])+b'button %02d'%i+bytes(12))
def inv(e,items):
    e.q(MENU+0x2b30,99); e.q(MENU+0x2b38,OUT+0x20000); e.q(MENU+0x2b40,len(items))
    for i,(worn,part,cat,num) in enumerate(items):
        a=OUT+0x20000+0xa0*i; e.b(a+0x40,0 if worn else 2); e.b(a+0x41,part); e.b(a+0x99,cat); e.w(a+0x86,num)
def want(e,w,pid=PID):
    x=pid+struct.pack('<4I',len(w),0,0,0)                                                      # button -> shortcut, or a list of (place, gear, button, shortcut)
    for p,g,s,d in ([(2,0x1070002,s,d) for s,d in w.items()] if isinstance(w,dict) else w): x+=struct.pack('<4I',1,p,g,s)+d+b'\xee\xee'
    e.u.mem_write(WANT,x); e.q(NOTES,WANT)
def live(e): return [e.i(WANT+0x2c+0x28*i) for i in range(e.i(WANT+0x10)) if e.i(WANT+0x20+0x28*i)]
def page(e,slot,lines=('Changes with: Weapon','Hatchet: Axel Pain')):
    x=struct.pack('<IfII',len(lines),0.0,2,slot)
    for i,l in enumerate(lines): e.u.mem_write(PAGE+0x100+0x80*i,l.encode()); x+=struct.pack('<ffIIQ',57,13+20*i,0x808080,len(l),PAGE+0x100+0x80*i)
    e.u.mem_write(PAGE,x); e.q(NOTES+8,PAGE)
def game(e): x=bytearray(e.mem(MENU,0x6000)); return bytes(x)
def events(e): return [(e.i(NOTES+0x20+32*i),e.i(NOTES+0x24+32*i),e.mem(NOTES+0x28+32*i,22)) for i in range(min(16,e.i(NOTES+0x1c)))]
def frame(e,**k):                                                                              # the start of the game's frame, up to where the block goes back
    keep={r:0x5500+i for i,r in enumerate(('RAX','RBX','RSI','RDI','RBP','R10','R11','R12','R13','R14','R15'))}
    for r,v in keep.items(): e.reg(r,v)
    e.u.reg_write(R['XMM0'],123); e.u.reg_write(R['XMM1'],456); sp=STK+0x80000
    for r,v in (('RCX',7),('RDX',MENU),('R8',8),('R9',9),('RSP',sp)): e.reg(r,v)
    e.u.emu_start(0x1406B9019,0x1406B901F)
    keep.update(RSI=7,RDI=MENU,RCX=7,RDX=MENU,R8=8,R9=9,RSP=sp)
    for r,v in keep.items(): eq(e.reg(r),v,r)
    eq((e.u.reg_read(R['XMM0']),e.u.reg_read(R['XMM1'])),(123,456))
# --- every frame ---
skill=lambda i,k=2:bytes([k,0])+struct.pack('<H',i)+bytes(18)
gear=[(0,0,3,9),(1,4,3,30),(1,0,6,1),(1,1,7,2),(0,1,7,5),(1,3,9,62),(0,0,10,3)]
def look(e): return struct.unpack('<16s5I4I',e.mem(NOTES+0x220,0x34)[:0x34])[1:9]
setup(B,0); inv(B,gear); w={0:skill(96),31:skill(119,4),95:bytes(range(22)[::-1])}; want(B,w); before=game(B); frame(B)
x=bytearray(before)
for s,dd in w.items(): x[0x38f0+22*s:0x38f0+22*s+22]=dd
eq(game(B),bytes(x)); eq(look(B),(0x103001e,0x1060001,0x1070002,0,0x109003e,1,0,0)); eq(B.mem(NOTES+0x250,96*22),B.mem(LIST,96*22)); eq(B.i(NOTES+0x14),1); eq(B.i(NOTES+0x18),1)
B.b(LIST,9); inv(B,[]); B.q(NOTES,0); frame(B); eq(look(B)[0],0x103001e); eq(B.b(LIST),9)                       # not read yet: stays
B.i(NOTES+0x14,0); frame(B); eq(look(B)[:6],(0,0,0,0,0,1))
for name,f in (('other character',lambda e:e.b(MENU+0x5350,77)),('no character',lambda e:e.b(MENU+0x5346,0)),('not loaded',lambda e:e.b(MENU+0x51e8,0)),('no inventory',lambda e:e.q(MENU+0x2b30,-1)),('no level',lambda e:e.b(MENU+0x190,0)),('plugin off',lambda e:e.i(NOTES+0x10,0))):
    setup(B,1,5); inv(B,gear); want(B,w); f(B); g=game(B); frame(B); eq(game(B),g,name); eq(B.i(NOTES+0x14),0 if name=='plugin off' else 1); eq(look(B)[5],1 if name=='other character' else 0,name)
setup(B,1,5); inv(B,gear); frame(B); eq(look(B)[5:],(1,1,5))
for part,cats in ((0,range(6)),(1,[6]),(2,[7]),(3,[8]),(4,[9])):
    for c in cats: setup(B,0); inv(B,[(1,0,c,300)]); frame(B); eq(look(B)[:5],tuple((0x1000000|c<<16|300) if p==part else 0 for p in range(5)))
setup(B,0); inv(B,[(1,0,c,3) for c in range(10,15)]); frame(B); eq(look(B)[:5],(0,)*5)
# --- gear and skills arrive from the server: the buttons are right before anything else runs ---
pairs=[(0,0x1030000,2,skill(96)),(0,0x103001e,2,skill(119)),(0,0x103001e,40,skill(7)),(1,0x1060001,5,skill(8)),(1,0x1060002,5,skill(9)),(4,0,95,skill(10)),(3,0,94,skill(11))]
def arrive(e):                                                                                 # the end of 0x1406C3CF0's writes; r13 = menu
    keep={r:0x5500+i for i,r in enumerate(('RAX','RBX','RCX','RDX','RSI','RDI','R8','R9','R10','R11','R12','R14','R15'))}; sp=STK+0x80000
    for r,v in (*keep.items(),('R13',MENU),('RBP',STK+0x70000),('RSP',sp)): e.reg(r,v)
    e.u.mem_write(STK+0x70000-0x20,bytes(range(24))); e.u.reg_write(R['XMM1'],456); e.u.reg_write(R['XMM2'],457); e.u.reg_write(R['XMM3'],458)
    e.u.emu_start(0x1406C3DD6,0x1406C3E03); return [e.reg(r) for r in (*keep,'R13','RBP','RSP')]+[e.u.reg_read(R['XMM%d'%i]) for i in range(4)]
for worn,holds in ((0,{2:96}),(0x1e,{2:119,40:7}),(9,{})):
    for on in (1,0):
        r=[]
        for e in (A,B): setup(e,0); inv(e,[(0,0,3,0x1e),(1,0,3,worn),(1,1,6,1),(0,1,6,2),(1,3,9,62)]); want(e,pairs); e.i(NOTES+0x10,on); r.append((arrive(e),bytearray(game(e))))
        eq(r[0][0],r[1][0]); x=r[0][1]
        for s,i in ({**holds,5:8,94:11} if on else {}).items(): x[0x38f0+22*s:0x38f0+22*s+22]=skill(i)
        eq(bytes(x),bytes(r[1][1]),worn,on)
for f in (lambda e:e.b(MENU+0x5350,77),lambda e:e.b(MENU+0x5346,0),lambda e:e.b(MENU+0x51e8,0),lambda e:e.b(MENU+0x190,0),lambda e:e.q(NOTES,0)):
    setup(B,0); inv(B,[(1,0,3,0)]); want(B,pairs); f(B); g=B.mem(LIST,96*22); arrive(B); eq(B.mem(LIST,96*22),g)
# --- the player sets a shortcut ---
for slot in (0,5,31,32,64,95):
    for k in (0,1,2,3,4,5):
        d=bytes([k])+bytes(range(1,22)); r=[]
        for e in (A,B):
            setup(e,1,slot); e.b(MENU+0x51ea,1); want(e,{s:skill(7) for s in range(96)}); e.u.mem_write(OUT+0x500,d); e.call(0x140710380,MENU,OUT+0x500); r.append(game(e))
        eq(r[0],r[1]); eq(B.mem(LIST+22*slot,22),d); eq(events(B),[(1,slot,d)]); eq(live(B),[s for s in range(96) if s!=slot]); eq(events(A),[])
        if slot>=32: inv(B,gear); frame(B); eq(B.mem(LIST+22*slot,22),d)                                                     # the old choice doesn't come back
# --- the Shortcuts menu: with every state, row and button it does what it did, and Square is noted ---
cleared=squares=0
for st in (0,1,2,3,4,5,6,7):
    for row in (0,1,2,3):
        for held,press in [(h,p) for h in (0,4,8) for p in (0,0x10,0x20,0x40,0x80,0xA0,0xC0,0x1000,0x4000,0x2000)]:
            for ready in ((2,1) if st==1 and not held else (2,)):
                r=[]
                for e in (A,B):
                    setup(e,st,37); e.q(MENU+0x4438,1); e.q(MENU+0x1620,row); e.i(MENU+0x1634,ready); e.b(MENU+0x164c,2)
                    want(e,{s:skill(7) for s in range(96)}); e.u.mem_write(OUT+0x600,struct.pack('<5I',held,press,0,press&0xf000,0)); 
                    try: e.call(0x1407139F0,MENU,OUT+0x600)
                    except AssertionError as x: r.append('stopped'); continue
                    r.append((game(e),list(e.sounds)))
                if r[0]=='stopped': eq(r[1],'stopped'); continue
                eq(r[0][0],r[1][0],st,row,held,press); ev=events(B); sq=st==1 and press==0x80 and ready==2
                eq(r[1][1],([0x11] if sq else [])+r[0][1])
                if sq: eq(ev,[(3,37,bytes(22))]); squares+=1
                elif any(k==2 for k,_,_ in ev): eq([x[:2] for x in ev],[(2,32)]); eq(live(B),[*range(32),*range(64,96)]); eq(sum(B.mem(LIST+22*s,1)[0] for s in range(32,64)),0); cleared+=1
                elif ev: eq([x[0] for x in ev],[1])
                else: eq(B.mem(LIST,96*22),A.mem(LIST,96*22))
eq(cleared>0 and squares>0,True)
setup(B,1,3); B.i(NOTES+0x10,0); B.u.mem_write(OUT+0x600,struct.pack('<5I',0,0x80,0,0,0)); B.call(0x1407139F0,MENU,OUT+0x600); eq((events(B),B.sounds),([],[]))   # plugin off
# --- the box ---
def draw(e,st,slot,pg=None,alpha=0x80,was=None):
    setup(e,st,slot); e.b(MENU+0x1664,st if was is None else was)
    for a in (0x1638,0x163c): e.i(MENU+a,alpha)
    if pg is not None: page(e,pg)
    e.live={}; e.call(0x1406CE140,r9=0x80,stack=(8,)); return e.log,dict(e.live)
draw(A,0,0); draw(B,0,0)                                                                        # the first time, the game reads its item list and keeps it
for st,slot,pg,alpha,shown in ((1,3,3,0x80,1),(1,95,95,0x80,1),(1,3,3,0x20,1),(1,3,4,0x80,0),(1,3,None,0x80,0),(1,3,3,0,0),(0,3,3,0x80,0),(4,3,3,0x80,0)):
    (x,lx),(y,ly)=draw(A,st,slot,None,alpha),draw(B,st,slot,pg,alpha); eq(len(lx),len(ly)); eq(y[-len(x):],x,st,slot)
    if not shown: eq(len(y),len(x)); continue
    box=y[:-len(x)]; eq([b[:4] for b in box[:-1]],[('text',57.0,13.0,'Changes with: Weapon'),('text',57.0,33.0,'Hatchet: Axel Pain')]); eq(box[-1][0],'window'); eq(box[-1][2],0xf2)
    q=box[-1][1]; eq((min(a[0] for a in q),min(a[1] for a in q),max(a[1]+a[3] for a in q)),(39.0,0.0,68.0)); eq({a[4]>>24 for a in q},{alpha})
# three texts: the worn gear's words, then the rest of the line
setup(B,1,3); B.b(MENU+0x1664,1); [B.i(MENU+a,0x80) for a in (0x1638,0x163c)]
B.u.mem_write(PAGE,struct.pack('<IfII',3,0.0,2,3)+b''.join(struct.pack('<ffIIQ',x,y,c,len(l),PAGE+0x100+0x80*i) for i,(x,y,c,l) in enumerate(((57,13,0x20A0A0,'Top'),(57,33,0x40A040,'Hatchet: Axel Pain'),(183,33,0x808080,', B: C')))))
for i,l in enumerate(('Top','Hatchet: Axel Pain',', B: C')): B.u.mem_write(PAGE+0x100+0x80*i,l.encode())
B.q(NOTES+8,PAGE); B.call(0x1406CE140,r9=0x80,stack=(8,)); eq(B.log[:3],[('text',57.0,13.0,'Top','0x20a0a0'),('text',57.0,33.0,'Hatchet: Axel Pain','0x40a040'),('text',183.0,33.0,', B: C','0x808080')]); eq(B.log[3][0],'window')
# --- next to Custom HUD 0.18.5: it takes the Shortcuts page out of the table and cuts off the item details ---
TABLE=0x143954ED8
for pid in range(0,11):                                                                         # every page still goes where it went
    r=[]
    for e in (A,B):
        e.reset(); e.reg('RBP',STK+0x40000); e.reg('RSP',STK+0x30000); e.b(STK+0x40710,pid); e.q(STK+0x405e8,MENU); e.i(MENU+0x1638,0)
        e.reg('RCX',MENU); e.reg('RDX',OUT); e.reg('R8',OUT+64); e.reg('R9',0x80); goal=0x1406D3210 if not 2<=pid<=9 else (TABLE+struct.unpack('<i',e.u.mem_read(TABLE+4*(pid-2),4))[0])
        e.u.ctl_remove_cache(goal,goal+16); e.u.emu_start(0x1406CE1BB,goal,count=4000); r.append([e.reg(x) for x in ('RIP','RAX','RBX','RSP','RBP','RSI','RDI','RDX','R8','R12','R13','R14','R15')]+([e.reg('RCX'),e.reg('R9')] if 2<=pid<=9 else []))
    eq(r[0][0],goal); eq(r[0],r[1],pid)
A0=bytes(B.u.mem_read(TABLE+4*6,4))
for e in (A,B): e.u.mem_write(TABLE+4*6,struct.pack('<i',0x1406D3210-TABLE)); e.u.mem_write(0x1406CE676,b'\xc3')
eq(bytes(B.u.mem_read(0x1406CE67B,15)).hex(),'488b85e80500004883b808160000ff')                   # what it looks for is untouched
(x,lx),(y,ly)=draw(A,1,3),draw(B,1,3,3); eq(x,[]); eq([b[2:4] for b in y if b[0]=='text'],[(13.0,'Changes with: Weapon'),(33.0,'Hatchet: Axel Pain')]); eq(y[-1][0],'window'); eq(len(lx),len(ly))
# with its look: the plugin draws the box, and gets what it needs for that
def like(on,st=1,slot=3,pg=3,alpha=0x60):
    setup(B,st,slot); B.i(NOTES+0xA90,on); B.i(NOTES+0x18,77); B.i(NOTES+0xA94,5); B.b(MENU+0x1664,st); B.i(MENU+0x1638,alpha); B.i(MENU+0x163c,0x40); B.f(MENU+0x5198,1.25); B.b(MENU+0x5379,1); page(B,pg); B.live={}
    B.call(0x1406CE140,r9=0x80,stack=(8,)); return B.log,B.i(NOTES+0xA94),struct.unpack('<IIfI',B.mem(NOTES+0xA98,16))
eq(like(1),([],77,(0x60,0x40,1.25,1)))
for a in (dict(st=0),dict(slot=4),dict(alpha=0)): eq(like(1,**a)[:2],([],5))
log,at,_=like(0); eq(at,5); eq(log[-1][0],'window')
B.u.mem_write(TABLE+4*6,bytes(A0)); log,at,_=like(1); eq(at,5); eq([b for b in log if b[0]=='text'][0][3],'Changes with: Weapon')      # its menus are off: the game's look
setup(B,0); inv(B,gear); frame(B); eq(B.q(NOTES+0xAA8),MENU)
# --- the four buttons on the game screen: the gear being worn is green, everything else is as it was ---
CALL=0x1407125E1
def text(e): e.log.append((e.reg('R8')&0xffffffff,f32(e.reg('XMM3')),f32(e.arg(4)),bytes(e.u.mem_read(e.arg(5),e.arg(6))).decode('utf8','replace'),e.arg(7)&0xffffffff)); e.ret()
def buttons(e,items,swap=0,group=0,sheet=0,on=1,alpha=0x80,change=None):
    """e.holds = the whole list, as shortcuts"""
    setup(e,0); inv(e,items); e.u.mem_write(LIST,b''.join(e.holds))
    if change: change(e)
    if e.patched: frame(e)
    e.i(NOTES+0x10,on); cfg=OUT+0x3000; e.b(OUT+0x3e8,swap)
    e.q(MENU+0x2b50,OUT+0x20000); e.q(MENU+0x2b58,len(items)); e.q(MENU+0x4438,sheet); e.q(MENU+0x4450,group%4); e.q(MENU+0x4440,group//4); e.b(MENU+0x51ef,alpha==0x80); e.b(MENU+0x537a,1); e.i(MENU+0x4fec,alpha*2)
    e.live={}; e.call(0x140711050,MENU,OUT,cfg); return e.log,sorted(e.live.values())
def same(*a,green=(),**k):                                                                     # green = the names that are to be green
    (x,lx),(y,ly)=buttons(A,*a,**k),buttons(B,*a,**k); eq(lx,ly); got=[t[3] for t in x if t[0]!='window' and t[4]==0]
    eq(y,[t[:4]+(0x40A040,) if t[0]!='window' and t[3] in green and t[4] else t for t in x],a,k); return got
for e in (A,B): e.over[0x140716570]=text
item=lambda cat,num,k=3:bytes([k,0])+struct.pack('<HB',num,cat)+bytes(17)
GEAR=[(c,i) for i in range(1,11) for c in range(10)][:96]                                       # a different piece of gear on each of the 96 buttons
for e in (A,B): e.holds=[item(c,i,3+i%2*2) for c,i in GEAR]
buttons(A,[]); buttons(B,[])                                                                    # the first time, the game reads its item list and keeps it
name={}
for sheet in range(3):
    for group in range(8):
        at=sheet*32+group*4
        for swap in (0,1):
            got=same([],swap=swap,group=group,sheet=sheet); eq(len(got),4)
            for k,t in enumerate(got): name.setdefault(GEAR[at+((3,1,2,0)[k] if swap else k)],set()).add(t)
eq(all(len(v)==1 for v in name.values()) and len(name)==96,True); name={k:min(v) for k,v in name.items()}
for i,(c,num) in enumerate(GEAR):                                                               # worn: green there, nowhere else
    at=dict(sheet=i//32,group=i%32//4)
    got=same([(1,0,c,num),(0,0,3,1)],swap=i//7%2,green=[name[c,num]],**at); eq(name[c,num] in got,True)
    same([(0,0,c,num),(1,0,c,num+20)],swap=i//7%2,**at)                                         # only carried
full=[(1,0,3,1),(1,0,6,1),(1,0,7,1),(1,0,8,1),(1,0,9,1)]
for group in range(8): same(full,group=group,green=[name[c,1] for _,_,c,_ in full])
same(full,group=1,alpha=0x40,green=[name[6,1],name[7,1]]); same(full,group=1,on=0)
for f in (lambda e:e.b(MENU+0x5346,0),lambda e:e.b(MENU+0x51e8,0)): same(full,group=1,change=f)   # no character, not loaded
for e in (A,B): e.holds=[bytes([1])+b'hello'+bytes(16),skill(1),item(3,1),bytes(22),skill(1,4),item(10,1),item(13,1,5),bytes([1,0,1,0,3])+b'x'+bytes(16)]+[bytes(22)]*88
for group in (0,1): same([(1,0,3,1)],group=group,green=[name[3,1]])                            # messages, skills, other items and empty buttons
# --- next to Custom HUD 0.18.10: it notes name and colour at 0x140712598, and only if the calls after that are the game's own ---
LABEL,SKIP,HIDE=0x140712598,0x14071261C,(0x140711302,0x140711375)
eq(B.mem(LABEL,140),A.mem(LABEL,140))
for e in (A,B):
    e.holds=[item(c,i) for c,i in GEAR]; e.read=[]
    e.u.mem_write(CAVE+0x8000,A.mem(LABEL,19)+b'\xe9'+struct.pack('<i',LABEL+19-(CAVE+0x8000+24))); e.u.mem_write(CAVE+0x8100,A.mem(LABEL,19)+b'\xe9'+struct.pack('<i',SKIP-(CAVE+0x8100+24)))
    e.u.hook_add(UC_HOOK_CODE,lambda u,a,n,e:e.read.append(e.reg('RSI')&0xffffffff),e,LABEL,LABEL)
def hud(hide):
    for e in (A,B):
        e.u.mem_write(LABEL,b'\xe9'+struct.pack('<i',CAVE+(0x8100 if hide else 0x8000)-(LABEL+5)))
        for h in HIDE: e.u.mem_write(h,b'\xeb\x03' if hide else A.keep[h])
        e.u.ctl_remove_cache(0x140711050,0x140712a17); e.read=[]
A.keep={h:A.mem(h,2) for h in HIDE}
hud(0)                                                                                          # it notes, the game draws: one more text, green and on top
for alpha in (0x80,0x40):
    for swap in (0,1):
        for worn in range(4):
            A.read,B.read=[],[]; (x,lx),(y,ly)=buttons(A,[(1,0,*GEAR[worn])],swap=swap,alpha=alpha),buttons(B,[(1,0,*GEAR[worn])],swap=swap,alpha=alpha); eq(lx,ly); eq(A.read,B.read); eq(len(B.read),4)
            more=[i for i,t in enumerate(y) if t[0]!='window' and t[4]==0x40A040]; eq(len(more),1); i=more[0]; eq(y[i][:4],y[i+1][:4]); eq(y[i][3],name[GEAR[worn]]); eq(y[:i]+y[i+1:],x)
hud(1); A.read,B.read=[],[]                                                                     # it draws: no name from the game, no green one either
(x,lx),(y,ly)=buttons(A,full),buttons(B,full); eq((y,ly),(x,lx)); eq(A.read,B.read); eq(len(B.read),4); eq([t for t in y if t[0]!='window'],[])
print(n,'checks passed; box',sorted({(a[0],a[2]) for a in q}))
