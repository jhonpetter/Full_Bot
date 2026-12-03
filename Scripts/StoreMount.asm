[ENABLE]

alloc(StoreMountMem, 2048)
label(ExitStoreMount)

StoreMountMem:
  push ebp
  mov ebp, esp
  sub esp, 16
  push edi
  push ebx
  push esi

  push 02
  mov ecx, ElementClient.exe+A12D64
  call ElementClient.exe+58E9B0
  mov esi, eax
  test esi, esi
  jz ExitStoreMount
  mov ecx, [ElementClient.exe+A39F5C]
  mov eax, 00000065
  push esi
  push 000000AB
  mov [esi], ax
  mov ecx, [ecx+20]
  push 000000A9
  call ElementClient.exe+509B50
  mov ecx, esi
  call ElementClient.exe+58BDF0

ExitStoreMount:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret

createthread(StoreMountMem)

[DISABLE]

unregistersymbol(StoreMountMem)
dealloc(StoreMountMem)