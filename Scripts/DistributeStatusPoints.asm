[ENABLE]

alloc(DistributeStatusPointsMem, 2048)
label(ExitDistributeStatus)

DistributeStatusPointsMem:
  push ebp
  mov ebp, esp
  sub esp, 16
  push edi
  push ebx
  push esi

  mov ecx, ElementClient.exe+A12D64
  push 12
  call ElementClient.exe+58E9B0
  mov edi, eax
  test edi, edi
  je ExitDistributeStatus
  mov ecx, [ElementClient.exe+A39F5C]
  mov eax, 00000016
  mov [edi], ax
  mov dword ptr [edi+02], POINTS_CON
  push edi
  mov dword ptr [edi+06], POINTS_INT
  push 000000BB
  mov dword ptr [edi+0A], POINTS_FOR
  mov dword ptr [edi+0E], POINTS_DES
  mov ecx, [ecx+20]
  push 000000A9
  call ElementClient.exe+509B50
  mov ecx, edi

ExitDistributeStatus:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret

createthread(DistributeStatusPointsMem)

[DISABLE]

unregistersymbol(DistributeStatusPointsMem)
dealloc(DistributeStatusPointsMem)