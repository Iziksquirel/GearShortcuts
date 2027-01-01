# Usage: python3 -I build.py <Epitaph.exe>. Assembles shortcuts.asm and writes ../GearShortcuts/ShortcutCode.cs.
import struct,subprocess,sys
from os.path import dirname,abspath,join
here=dirname(abspath(__file__)); out='/tmp/shortcuts.bin'
subprocess.check_call(['nasm','-f','bin',join(here,'shortcuts.asm'),'-o',out])
b=open(out,'rb').read(); d=open(sys.argv[1],'rb').read()
rd=lambda a,n:d[a-0x140001000+0x400:][:n]                     # all addresses are in the code section, client 0.1.825a
BASE=0x1406CE140
# What the blocks rely on. None of these overlaps a place that Izik's other addons change.
sites=[('frame',0x1406B8FF0,69),('worn gear',0x1406A7F50,64),('which list',0x1406B9FB1,15),('the menu',0x1406BA0D0,11),('use a shortcut',0x140710926,87),
       ('set a shortcut',0x140710380,184),('find a shortcut',0x140710230,128),('popup',0x1407139F0,98),('square is free',0x140713AFB,142),('confirm',0x140713E90,37),('chosen button',0x140713F01,56),('clear a set',0x140714116,48),
       ('loaded',0x14022AAA7,31),('popup fades',0x1406DD5C6,48),('gear and skills arrive',0x1406C3D82,132),('draw',0x1406CE140,168),('draw shortcuts',0x1406CE67B,37),('draw popup',0x1406D16E2,51),
       ('sound',0x1406B79E0,77),('text',0x140716570,182),('alloc',0x140C30D30,16),
       ('row',0x1407DE920,48),('finish',0x140761680,48),('screen',0x14062C350,48),('window',0x1407FAAE0,48)]
# The buttons on the game screen. Custom HUD changes other places in the same function, so these leave them out.
palette=[('which button',0x140711590,40),('swapped buttons',0x1407115B8,64),('where they begin',0x140711521,11),('its shortcut',0x14071173D,48),('the list',0x1407114BE,43),('its name',0x140712570,40),('draw its name',0x14071259D,74)]
hx=lambda x:', '.join(f'0x{c:02X}' for c in x)
rows=lambda x,p,n=24:(',\n'+p).join(hx(x[i:i+n]) for i in range(0,len(x),n))
s='''namespace GearShortcuts;

// Written by dev/build.py from dev/shortcuts.asm. Do not edit.
internal static class ShortcutCode
{
    /// <summary>The blocks. Starts with the offsets of the blocks and of the table.</summary>
    public static readonly byte[] Code =
    [
        %s
    ];

    /// <summary>What the game's code must look like, by distance from its function that draws the player's menus.</summary>
    public static readonly (int At, byte[] Code)[] Expected =
    [
%s
    ];

    /// <summary>The same for the buttons on the game screen. If it is different, only the green names there are left out.</summary>
    public static readonly (int At, byte[] Code)[] Palette =
    [
%s
    ];
}
'''%(rows(b,' '*8),*('\n'.join(f'        // {k}\n        ({"-" if a<BASE else ""}0x{abs(a-BASE):X},\n        [\n            {rows(rd(a,n)," "*12)}\n        ]),' for k,a,n in x) for x in (sites,palette)))
open(join(here,'../GearShortcuts/ShortcutCode.cs'),'w').write(s); print(len(b),struct.unpack('<8I',b[:32]))
