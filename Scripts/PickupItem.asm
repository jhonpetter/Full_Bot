; --- Scripts\PickupItem.asm ---
use32
org {ALLOC_ADDR}

pushad

mov ebx, {ITEM_SERVER_ID}
test ebx, ebx
jz ExitFunc

mov ecx, [0x00E39F5C]
test ecx, ecx
jz ExitFunc
mov ecx, [ecx+0x1C]
test ecx, ecx
jz ExitFunc
mov ecx, [ecx+0x2C]
test ecx, ecx
jz ExitFunc
mov edi, ecx
push {IS_MAT}
push ebx
mov ecx, edi
call 0x007EEC70

ExitFunc:
popad
ret