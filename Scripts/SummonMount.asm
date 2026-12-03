[ENABLE]

alloc(SummonMountMem, 2048)
label(ExitSummonMount)

SummonMountMem:
  push ebp
  mov ebp, esp
  sub esp, 16
  push edi
  push ebx
  push esi

  push 06
  mov ecx, ElementClient.exe+A12D64
  call ElementClient.exe+58E9B0
  mov esi, eax
  test esi, esi
  jz ExitSummonMount
  mov ecx, [ElementClient.exe+A39F5C]
  mov eax, 00000064
  push esi
  push 000000AF
  mov [esi], ax
  mov dword ptr [esi+02], MOUNT_INDEX
  mov ecx, [ecx+20]
  push 000000A9
  call ElementClient.exe+509B50
  mov ecx, esi
  call ElementClient.exe+58BDF0

ExitSummonMount:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret

createthread(SummonMountMem)

[DISABLE]

unregistersymbol(SummonMountMem)
dealloc(SummonMountMem)