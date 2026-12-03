use32
org {ALLOC_ADDR}

  push ebp
  mov ebp, esp
  sub esp, 0x10
  push edi
  push ebx
  push esi

  mov ecx, 0x00E12D64
  push 0x12
  call 0x0098E9B0
  mov edi, eax
  test edi, edi
  je ExitDistributeStatus
  mov ecx, [0x00E39F5C]
  mov eax, 0x00000016
  mov [edi], ax
  mov dword ptr [edi+0x02], {POINTS_CON}
  push edi
  mov dword ptr [edi+0x06], {POINTS_INT}
  push 0x000000BB
  mov dword ptr [edi+0x0A], {POINTS_FOR}
  mov dword ptr [edi+0x0E], {POINTS_DES}
  mov ecx, [ecx+0x20]
  push 0x000000A9
  call 0x00909B50
  mov ecx, edi

ExitDistributeStatus:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret