use32
org {ALLOC_ADDR}

push ebp
mov ebp, esp
sub esp, 16
push edi
push ebx
push esi

push 0x0E
mov ecx, 0x00E12D64
call 0x0098E9B0
mov esi, eax
test esi, esi
je 0x0077D7F2

mov ecx, [0x00E39F5C]
test ecx, ecx
je 0x0077D7F2

mov eax, 0x00000025
push esi
mov [esi], ax
push 0x000000B7
mov [esi + 0x02], dword 0x00000009
mov [esi + 0x06], dword 0x00000004
mov [esi + 0x0A], dword {SKILL_ID}
mov ecx, [ecx + 0x20]
push 0x000000A9
call 0x00909B50

mov ecx, esi
call 0x0098BDF0

pop esi
pop ebx
pop edi
mov esp, ebp
pop ebp
ret