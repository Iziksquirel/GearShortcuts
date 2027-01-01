; Gear Specific Shortcuts: shortcut buttons that hold something else with other gear.
; Assembled by build.py into src/ShortcutCode.cs. The plugin fills in the table at the end. All game addresses are for
; client 0.1.825a. The blocks put the plugin's choice into the shortcut list, tell the plugin what the player does in the
; Shortcuts menu, and draw its box. No block ever uses a shortcut: that stays with the game and the player's button press.
bits 64
default rel
; --- the notes, shared with the plugin (src/Shortcuts.cs) ---
N_WANT    equ 0x00                      ; what the buttons should hold, or 0: a character's id (10h), count, then the pairs of gear and button at W_FIRST
N_PAGE    equ 0x08                      ; the box, or 0
N_ON      equ 0x10                      ; 1 while the plugin is on
N_LOOK    equ 0x14                      ; 1 = the look below is new, set to 0 by the plugin when it has read it
N_BEAT    equ 0x18                      ; goes up with every frame
N_EVENTS  equ 0x1C                      ; how many events were noted
N_QUEUE   equ 0x20                      ; the last 16 events, 20h bytes each: kind, button, shortcut (16h)
N_SEEN    equ 0x220                     ; the look: character id (10h), worn gear (5 dwords), 1 if all of it is there, popup open, its button, buttons (96 * 16h)
N_LIKE    equ 0xA90                     ; 1 = the plugin can draw the box in Custom HUD's look
N_DRAWN   equ 0xA94                     ; the beat in which the plugin should have drawn it
N_ALPHA   equ 0xA98                     ; of the popup's window and texts (2 dwords), the menu scale and the screen's shape
N_MENU    equ 0xAA8                     ; the menu, noted every frame
N_WORN    equ 0xAB0                     ; the worn gear as last seen (5 dwords)
W_COUNT   equ 0x10
W_FIRST   equ 0x20
W_SIZE    equ 0x28                      ; each: 1 or 0 if out of date, place of the gear, the gear, button, shortcut (16h)
W_PART    equ 0x04
W_GEAR    equ 0x08
W_BUTTON  equ 0x0C
W_HOLDS   equ 0x10
S_GEAR    equ 0x10
S_READY   equ 0x24
S_POPUP   equ 0x28
S_BUTTON  equ 0x2C
S_LIST    equ 0x30
SET       equ 1                         ; kinds of events
CLEAR     equ 2
SQUARE    equ 3
; --- the menu ---
LEVELOK   equ 0x190
POPSTATE  equ 0x1634                    ; 2 = the popup is fully open
POPALPHA  equ 0x1638                    ; of its window, and +4 of its texts
STATE     equ 0x1663                    ; 0 = pick a button, 1 = the popup for the chosen one
POPUP     equ 0x1664                    ; which popup is or was shown
CHOSEN    equ 0x1665
INVCAP    equ 0x2B30                    ; -1 while there is no inventory
INV       equ 0x2B38                    ; pointer, count; A0h bytes each
LIST      equ 0x38F0                    ; the shortcuts: 96 times 16h bytes
LOADED    equ 0x51E8
OPENING   equ 0x51BA
HASID     equ 0x5346
ID        equ 0x5347
SCALE     equ 0x5198
WIDE      equ 0x5379
HUD_EXIT  equ 0x1406D3210-0x143954ED8   ; what Custom HUD puts in the table for a page that it draws itself

        dd frame, commit, clear, popup, draw, gear, palette, table - $$        ; offsets for the plugin
        align 16
; Every frame, before the game looks at the buttons. rdx = menu
frame:  push rax
        push rcx
        push rdx
        push r8
        push r9
        push r10
        push r11
        push rbx
        push rsi
        push rdi
        sub rsp, 0x20
        movups [rsp], xmm0
        movups [rsp+0x10], xmm1
        mov rbx, [notes]
        inc dword [rbx+N_BEAT]
        mov [rbx+N_MENU], rdx
        cmp dword [rbx+N_ON], 0
        je .end
        call put
.look:  cmp dword [rbx+N_LOOK], 0
        jne .end                        ; the plugin has not read the last one yet
        movups xmm0, [rdx+ID]
        movups [rbx+N_SEEN], xmm0
        movups xmm0, [rbx+N_WORN]
        movups [rbx+N_SEEN+S_GEAR], xmm0
        mov eax, [rbx+N_WORN+16]
        mov [rbx+N_SEEN+S_GEAR+16], eax
        mov [rbx+N_SEEN+S_READY], r11d
        mov dword [rbx+N_SEEN+S_POPUP], 0
        test r11d, r11d
        jz .done
        xor eax, eax
        cmp byte [rdx+0x5384], 8
        jne .list
        cmp byte [rdx+STATE], 1
        sete al
.list:  mov [rbx+N_SEEN+S_POPUP], eax
        movzx eax, byte [rdx+CHOSEN]
        mov [rbx+N_SEEN+S_BUTTON], eax
        lea rsi, [rdx+LIST]
        lea rdi, [rbx+N_SEEN+S_LIST]
        mov ecx, 96*0x16/8
        rep movsq
.done:  mov dword [rbx+N_LOOK], 1
.end:   movups xmm0, [rsp]
        movups xmm1, [rsp+0x10]
        add rsp, 0x20
        pop rdi
        pop rsi
        pop rbx
        pop r11
        pop r10
        pop r9
        pop r8
        pop rdx
        pop rcx
        pop rax
        mov rdi, rdx
        mov rsi, rcx
        jmp [frame_back]

; The server's list of the player's gear and usable skills has just been put into the menu, both at once. The buttons follow
; right here, so that no picture has the new weapon with the old weapon's skills. r13 = menu
gear:   mov [r13+0x2BA0], rax           ; replaced instruction
        push rax
        push rcx
        push rdx
        push r8
        push r9
        push r10
        push r11
        push rbx
        push rsi
        push rdi
        sub rsp, 0x20
        movups [rsp], xmm0
        mov rbx, [notes]
        cmp dword [rbx+N_ON], 0
        je .end
        mov rdx, r13
        call put
.end:   movups xmm0, [rsp]
        add rsp, 0x20
        pop rdi
        pop rsi
        pop rbx
        pop r11
        pop r10
        pop r9
        pop r8
        pop rdx
        pop rcx
        pop rax
        jmp [gear_back]

; Notes the worn gear and puts in what the plugin wants with it, for this character only. rdx = menu, rbx = notes.
; Gives r11d = 1 if everything is loaded. Uses rax, rcx, rsi, rdi, r8 to r10 and xmm0
put:    xor r11d, r11d
        xor eax, eax
        mov [rbx+N_WORN], rax
        mov [rbx+N_WORN+8], rax
        mov [rbx+N_WORN+16], eax
        cmp byte [rdx+HASID], 1
        jne .out
        test byte [rdx+LEVELOK], 1
        jz .out
        cmp byte [rdx+LOADED], 1
        jne .out
        cmp qword [rdx+INVCAP], -1
        je .out
        mov r11d, 1
        ; worn gear: category (0 to 5 weapon, 6 head, 7 body, 8 hands, 9 feet) and number
        mov rsi, [rdx+INV]
        mov rcx, [rdx+INV+8]
.item:  sub rcx, 1
        jc .worn
        cmp byte [rsi+0x40], 0
        jne .other
        movzx eax, byte [rsi+0x99]
        cmp eax, 9
        ja .other
        mov r8d, eax
        sub r8d, 5
        jnc .part
        xor r8d, r8d
.part:  shl eax, 16
        mov ax, [rsi+0x86]
        or eax, 0x1000000               ; so that it is never 0
        mov [rbx+r8*4+N_WORN], eax
.other: add rsi, 0xA0
        jmp .item
.worn:  mov rsi, [rbx+N_WANT]
        test rsi, rsi
        jz .out
        mov rax, [rsi]
        cmp rax, [rdx+ID]
        jne .out
        mov rax, [rsi+8]
        cmp rax, [rdx+ID+8]
        jne .out
        mov ecx, [rsi+W_COUNT]
        add rsi, W_FIRST
.next:  sub ecx, 1
        jc .out
        cmp dword [rsi], 0
        je .skip
        mov eax, [rsi+W_PART]
        mov eax, [rbx+rax*4+N_WORN]
        cmp eax, [rsi+W_GEAR]
        jne .skip
        imul edi, [rsi+W_BUTTON], 0x16
        lea rdi, [rdx+rdi+LIST]
        movups xmm0, [rsi+W_HOLDS]
        mov rax, [rsi+W_HOLDS+0x0E]
        movups [rdi], xmm0
        mov [rdi+0x0E], rax
.skip:  add rsi, W_SIZE
        jmp .next
.out:   ret

; What the plugin wanted for some buttons is out of date. r11d = the first one, r10d = how many. Uses r9 and r10
forget: push rcx
        push rax
        mov r9, [notes]
        mov r9, [r9+N_WANT]
        test r9, r9
        jz .out
        mov ecx, [r9+W_COUNT]
        add r9, W_FIRST
.next:  sub ecx, 1
        jc .out
        mov eax, [r9+W_BUTTON]
        sub eax, r11d
        cmp eax, r10d
        jae .skip
        mov dword [r9], 0
.skip:  add r9, W_SIZE
        jmp .next
.out:   pop rax
        pop rcx
        ret

; Notes an event down. r10d = kind, r11d = button, r9 = shortcut or 0. Uses r9 to r11 and xmm5
event:  push rax
        push rbx
        push rcx
        mov rbx, [notes]
        mov eax, [rbx+N_EVENTS]
        and eax, 15
        shl eax, 5
        lea rcx, [rbx+rax+N_QUEUE]
        mov [rcx], r10d
        mov [rcx+4], r11d
        test r9, r9
        jz .count
        movups xmm5, [r9]
        movups [rcx+8], xmm5
        mov rax, [r9+0x0E]
        mov [rcx+8+0x0E], rax
.count: inc dword [rbx+N_EVENTS]
        pop rcx
        pop rbx
        pop rax
        ret

; The player set or deleted a shortcut: it is about to be written. al = eax = button, rcx = menu, rdx = shortcut
commit: cmp eax, 0x60
        jae .bad
        push r9
        push r10
        push r11
        mov r10d, SET
        mov r11d, eax
        mov r9, rdx
        call event
        mov r10d, 1
        call forget
        pop r11
        pop r10
        pop r9
        jmp [commit_back]
.bad:   jmp [commit_bad]

; The player cleared a whole set. rax = its first button
clear:  cmp rax, 0x60
        jae .bad
        push r9
        push r10
        push r11
        mov r10d, CLEAR
        mov r11d, eax
        xor r9d, r9d
        call event
        mov r10d, 32
        call forget
        pop r11
        pop r10
        pop r9
        jmp [clear_back]
.bad:   jmp [clear_bad]

; A frame of the Shortcuts menu. rcx = menu, rdx = buttons (+4 pressed now)
popup:  mov r9, [notes]
        cmp dword [r9+N_ON], 0
        je .game
        cmp byte [rcx+STATE], 1
        jne .game
        cmp dword [rcx+POPSTATE], 2
        jne .game
        movzx eax, word [rcx+OPENING]
        dec eax
        cmp eax, 1
        ja .game
        mov eax, [rdx+4]
        and eax, 0xE0                   ; square, and neither cross nor circle
        cmp eax, 0x80
        jne .game
        mov r10d, SQUARE
        movzx r11d, byte [rcx+CHOSEN]
        xor r9d, r9d
        call event
        push rcx
        push rdx
        sub rsp, 0x20
        mov edx, 0x11
        call [sound]
        add rsp, 0x20
        pop rdx
        pop rcx
.game:  movzx eax, word [rcx+OPENING]
        jmp [popup_back]

; One of the four buttons on the game screen, not a message, is about to get its name: the gear that the player is wearing is
; green, like in the box. rbp = the game's frame, esi = the name's colour, xmm10 and xmm7 + xmm11 = its place.
; Custom HUD notes the name and its colour a little later (at label) and hides the game's buttons while it draws its own. It takes
; any but the usual colour for "can't be used", and it leaves the buttons to the game for good if the calls after that place are
; changed. So nothing is changed there, and with Custom HUD in that place the colour stays and a green name is put on top.
P_TURN    equ 0                         ; which of the four, from 1
P_FIRST   equ 8                         ; the first of them in the list
P_LIST    equ 0x10                      ; the list
P_ALPHA   equ 0x1BC
P_TEXT    equ 0x1C8                     ; the name: pointer, length
P_TO      equ 0x1F8                     ; where to draw, and +10h
P_SWAPPED equ 0x224                     ; 1 = the first and the last have changed places
GREEN     equ 0x40A040
palette: mov rax, [notes]
        cmp dword [rax+N_ON], 0
        je .game
        mov r10, [rbp+P_TURN]
        dec r10
        cmp r10, 3
        ja .game
        cmp byte [rbp+P_SWAPPED], 0
        je .place
        test r10d, r10d
        jz .swap
        cmp r10d, 3
        jne .place
.swap:  xor r10d, 3
.place: add r10, [rbp+P_FIRST]
        cmp r10, 0x5F
        ja .game
        imul r10, r10, 0x16
        add r10, [rbp+P_LIST]
        movzx r11d, byte [r10]
        cmp r11d, 3                     ; 3 and 5 are items
        je .item
        cmp r11d, 5
        jne .game
.item:  movzx r11d, byte [r10+4]
        cmp r11d, 9
        ja .game
        mov r9d, r11d
        shl r9d, 16
        mov r9w, [r10+2]
        or r9d, 0x1000000               ; as in N_WORN
        sub r11d, 5
        jnc .part
        xor r11d, r11d
.part:  cmp [rax+r11*4+N_WORN], r9d
        jne .game
        mov rax, [hidden]
        cmp byte [rax], 0xEB            ; Custom HUD skips the game's texts: it draws the buttons
        je .game
        mov rax, [label]
        cmp byte [rax], 0xE9
        je .top
        mov esi, GREEN
        jmp .game
.top:   movaps xmm3, xmm7               ; what is drawn first is on top
        addss xmm3, xmm11
        movss [rsp+0x20], xmm10
        mov rax, [rbp+P_TEXT]
        mov [rsp+0x28], rax
        mov rax, [rbp+P_TEXT+8]
        mov [rsp+0x30], rax
        mov dword [rsp+0x38], GREEN
        mov rcx, [rbp+P_TO]
        mov rdx, [rbp+P_TO+0x10]
        mov r8d, [rbp+P_ALPHA]
        call [draw_text]
.game:  mov rax, [rbp+P_TEXT+8]         ; replaced instruction
        jmp [palette_back]

; Gives memory back to the game's heap. rcx = memory
free:   push rbx
        sub rsp, 0x20
        mov rbx, rcx
        mov rax, [heap]
        call [rax]
        mov rcx, rax
        xor edx, edx
        mov r8, rbx
        mov rax, [heap_free]
        call [rax]
        add rsp, 0x20
        pop rbx
        ret

; The Shortcuts menu is about to be drawn: what is drawn first is on top. rbp = the game's frame
; This is where the game picks the page to draw: eax = the page, rcx = its row in the table at rdx.
; rsi and r8 = where to draw. Custom HUD takes the Shortcuts
; page out of that table and draws its own, so anything later in the game's own page would not be reached.
V       equ 0x40                        ; the window's parts and look
I       equ 0xC0                        ; walks over the parts
O       equ 0xF0                        ; the finished parts
M       equ 0x110                       ; screen size
draw:   cmp eax, 8
        jne .game
        push rcx
        push r9
        push rbp
        push rsi
        push rdi
        push rbx
        push r12
        push rdx
        push r8
        push rax                        ; keeps the stack even
        sub rsp, 0x140
        mov r12d, [rdx+rcx*4]
        mov rbp, [rbp+0x5E8]
        mov rbx, r8
        mov rax, [notes]
        mov rdi, [rax+N_PAGE]
        test rdi, rdi
        jz .end
        cmp byte [rbp+POPUP], 1
        jne .end
        cmp dword [rbp+POPALPHA], 0
        jle .end
        movzx eax, byte [rbp+CHOSEN]
        cmp [rdi+0x0C], eax             ; a page for another button is a frame old
        jne .end
        mov rax, [notes]
        cmp r12d, HUD_EXIT
        jne .own
        cmp dword [rax+N_LIKE], 0
        je .own
        mov rcx, [rbp+POPALPHA]
        mov [rax+N_ALPHA], rcx
        mov ecx, [rbp+SCALE]
        mov [rax+N_ALPHA+8], ecx
        movzx ecx, byte [rbp+WIDE]
        mov [rax+N_ALPHA+12], ecx
        mov ecx, [rax+N_BEAT]
        mov [rax+N_DRAWN], ecx
        jmp .end
.own:   mov r12d, [rdi]                 ; rsi, rbx = where to draw, rdi = page, rbp = menu
        lea rax, [rdi+0x10]
        mov [rsp+I], rax
.text:  test r12d, r12d
        jz .window
        mov r10, [rsp+I]
        movss xmm3, [r10]
        mov eax, [r10+4]
        mov [rsp+0x20], eax
        mov eax, [r10+8]
        mov [rsp+0x38], eax
        mov eax, [r10+12]
        mov [rsp+0x30], rax
        mov rax, [r10+16]
        mov [rsp+0x28], rax
        mov rcx, rsi
        mov rdx, rbx
        mov r8d, [rbp+POPALPHA+4]
        call [draw_text]
        add qword [rsp+I], 24
        dec r12d
        jmp .text

.window: xor edx, edx
        mov r8d, 0x40*0x78
        call [alloc]
        test rax, rax
        jz .end                         ; no window this frame
        mov [rsp+V+8], rax
        mov qword [rsp+V], 0x40
        xorps xmm0, xmm0
        movups [rsp+V+0x10], xmm0
        movups [rsp+V+0x20], xmm0
        movups [rsp+V+0x30], xmm0       ; also the shift at +38h, or the window lands anywhere
        movups [rsp+V+0x50], xmm0
        movups [rsp+V+0x60], xmm0
        movups [rsp+V+0x68], xmm0
        mov dword [rsp+V+0x28], __float32__(39.0)
        mov eax, [rdi+4]
        mov [rsp+V+0x2C], eax
        mov dword [rsp+V+0x30], __float32__(14.0)
        mov dword [rsp+V+0x34], __float32__(16.0)
        movups xmm0, [cells]
        movups [rsp+V+0x44], xmm0
        mov dword [rsp+V+0x40], 0
        mov dword [rsp+V+0x54], 0x12
        mov eax, [rbp+POPALPHA]
        mov [rsp+V+0x5C], eax
        mov word [rsp+V+0x6F], 0x8080
        mov byte [rsp+V+0x71], 0x80
        mov edx, 1
        xor r8d, r8d
        mov eax, 0x031D0602
        call row
        mov edx, 3
        mov r8d, [rdi+8]
        mov eax, 0x091D0108
        call row
        mov edx, 2
        xor r8d, r8d
        mov eax, 0x051D0704
        call row
        mov rax, [rsp+V+8]
        mov rcx, [rsp+V+0x10]
        mov qword [rsp+V+0x10], 0
        imul rdx, rcx, 0x78
        add rdx, rax
        mov [rsp+I], rax
        mov [rsp+I+8], rdx
        lea rax, [rsp+V]
        mov [rsp+I+0x10], rax
        mov [rsp+I+0x18], rcx
        mov qword [rsp+I+0x20], 0
        lea rcx, [rsp+O]
        lea rdx, [rsp+I]
        call [finish]
        cmp qword [rsp+O+0x10], 0
        je .free
        mov dword [rsp+0x20], __float32__(384.0)
        mov dword [rsp+0x28], __float32__(1.0)
        mov dword [rsp+0x30], 0x3F5B6DB7
        movss xmm3, [width]
        xorps xmm1, xmm1
        xorps xmm2, xmm2
        lea rcx, [rsp+M]
        call [screen]
        mov dword [rsp+0x20], __float32__(1.0)
        lea rax, [rsp+M]
        mov [rsp+0x28], rax
        mov word [rsp+0x30], 0xF2
        mov rcx, [rsp+O+8]
        mov rdx, [rsp+O+0x10]
        mov r8, rsi
        mov r9, rbx
        call [draw_window]
.free:  lea rbx, [rsp+O]
        call drop
        lea rbx, [rsp+V]
        call drop
.end:   add rsp, 0x140
        pop rax
        pop r8
        pop rdx
        pop r12
        pop rbx
        pop rdi
        pop rsi
        pop rbp
        pop r9
        pop rcx
.game:  movsxd rcx, dword [rdx+rcx*4]   ; replaced instructions
        add rcx, rdx
        jmp [draw_back]

; A kind of row: edx = its number, r8d = how often, eax = the pieces it is made of. The caller's [rsp+20h] and on are used.
row:   mov [rsp+8+I], eax
        mov byte [rsp+8+I+4], 0xFF
        mov qword [rsp+8+0x20], 5
        lea rcx, [rsp+8+V]
        lea r9, [rsp+8+I]
        jmp [add_row]

; Frees a list of parts. rbx = the list (capacity, pointer, count)
drop:  push rsi
        push rdi
        push r12
        sub rsp, 0x20
        mov rdi, [rbx+8]
        mov rsi, [rbx+0x10]
        mov r12, rdi
.part:  test rsi, rsi
        jz .rows
        mov rax, [rdi]
        inc rax
        cmp rax, 1
        jbe .skip                       ; -1 or 0: nothing of its own
        mov rcx, [rdi+8]
        call free
.skip:  add rdi, 0x78
        dec rsi
        jmp .part
.rows:  cmp qword [rbx], 0
        je .out
        mov rcx, r12
        call free
.out:   add rsp, 0x20
        pop r12
        pop rdi
        pop rsi
        ret

        align 16
cells:  dd 0xE, 0x10, 0, 0
width:  dd 512.0
        align 8
table:
notes:          dq 0
sound:          dq 0
alloc:          dq 0
heap:           dq 0
heap_free:      dq 0
draw_text:      dq 0
add_row:        dq 0
finish:         dq 0
screen:         dq 0
draw_window:    dq 0
frame_back:     dq 0
commit_back:    dq 0
commit_bad:     dq 0
clear_back:     dq 0
clear_bad:      dq 0
popup_back:     dq 0
draw_back:      dq 0
gear_back:      dq 0
palette_back:   dq 0
label:          dq 0
hidden:         dq 0
