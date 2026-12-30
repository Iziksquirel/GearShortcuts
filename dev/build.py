# Usage: python3 -I build.py <Epitaph.exe>. Assembles shortcuts.asm and writes ../GearShortcuts/ShortcutCode.cs.
import struct,subprocess,sys
from os.path import dirname,abspath,join
here=dirname(abspath(__file__)); out='/tmp/shortcuts.bin'
subprocess.check_call(['nasm','-f','bin',join(here,'shortcuts.asm'),'-o',out])
b=open(out,'rb').read(); d=open(sys.argv[1],'rb').read()
rd=lambda a,n:d[a-0x140001000+0x400:][:n]                     # all addresses are in the code section, client 0.1.825a
BASE=0x1406BAB90
# What the blocks rely on. None of these overlaps a place that Izik's other addons change.
sites=[('frame',0x1406A5A60,69),('worn gear',0x140694D50,64),('which list',0x1406A6A21,15),('the menu',0x1406A6B40,11),('use a shortcut',0x1406FE446,87),
       ('set a shortcut',0x1406FDEA0,184),('find a shortcut',0x1406FDD50,128),('popup',0x140701300,98),('square is free',0x14070140B,142),('confirm',0x1407017A0,37),('chosen button',0x140701811,56),('clear a set',0x140701A26,48),
       ('loaded',0x1402CD4D5,96),('popup fades',0x1406C9166,48),('gear and skills arrive',0x1406B07D2,132),('draw',0x1406BAB90,167),('draw shortcuts',0x1406BB0CA,46),('draw popup',0x1406BD01D,58),
       ('sound',0x1406A4450,77),('text',0x140703D60,182),('alloc',0x140C0EBC0,16),
       ('row',0x1407EC800,48),('finish',0x14074EE70,48),('screen',0x1406127F0,48),('window',0x1407F4C70,48)]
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
}
'''%(rows(b,' '*8),'\n'.join(f'        // {k}\n        ({"-" if a<BASE else ""}0x{abs(a-BASE):X},\n        [\n            {rows(rd(a,n)," "*12)}\n        ]),' for k,a,n in sites))
open(join(here,'../GearShortcuts/ShortcutCode.cs'),'w').write(s); print(len(b),struct.unpack('<7I',b[:28]))
