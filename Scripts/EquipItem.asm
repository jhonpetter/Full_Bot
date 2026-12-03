; --- Scripts\EquipItem.asm ---
use32
org {ALLOC_ADDR}

push ebp
mov ebp, esp
sub esp, 0x08
push edi
push ebx
push esi

mov eax, {BAG_INDEX}
mov [ebp-0x04], eax
mov ebx, {EQUIP_INDEX}
mov [ebp-0x08], ebx

mov ecx, 0x00E12D64
push 0x04
call 0x0098E9B0
mov esi, eax
test esi, esi
je ExitFunc

mov word [esi], 0x0011
mov eax, [ebp-0x04]
mov [esi+0x02], al
mov ebx, [ebp-0x08]
mov [esi+0x03], bl

mov ecx, [0x00E39F5C]
test ecx, ecx
je FreeBuffer
mov ecx, [ecx+0x20]
test ecx, ecx
je FreeBuffer

push esi
push 0x000000AD
push 0x000000A9
call 0x00909B50

mov ecx, esi
call 0x0098BDF0
jmp ExitFunc

FreeBuffer:
mov ecx, esi
call 0x0098BDF0

ExitFunc:
pop esi
pop ebx
pop edi
mov esp, ebp
pop ebp
ret 4