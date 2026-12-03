use32
org {ALLOC_ADDR}

  push ebp
  mov ebp, esp
  sub esp, 0x10
  push edi
  push ebx
  push esi

  push 0x02
  mov ecx, 0x00E12D64
  call 0x0098E9B0
  mov esi, eax
  test esi, esi
  jz ExitStoreMount
  mov ecx, [0x00E39F5C]
  mov eax, 0x00000065
  push esi
  push 0x000000AB
  mov [esi], ax
  mov ecx, [ecx+0x20]
  push 0x000000A9
  call 0x00909B50
  mov ecx, esi
  call 0x0098BDF0

ExitStoreMount:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret