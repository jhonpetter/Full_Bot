[ENABLE]

alloc(SmartMoveToNPC, 2048)
label(ExitSmartNPC)

SmartMoveToNPC:
  push ebp
  mov ebp, esp
  sub esp, 16
  push edi
  push ebx
  push esi

  push 12
  mov ecx, ElementClient.exe+A12D64
  call ElementClient.exe+58E9B0
  mov esi, eax
  test esi, esi
  je ExitSmartNPC
  mov ecx, [ElementClient.exe+A39F5C]
  mov eax, 00000025
  mov [esi], ax
  push esi
  mov word ptr [esi+0A], QUEST_ID
  push 000000BB
  mov dword ptr [esi+02], 00000006
  mov dword ptr [esi+06], 00000008
  mov dword ptr [esi+0E], REWARD_ITEM_INDEX
  mov ecx, [ecx+20]
  push 000000A9
  call ElementClient.exe+509B50
  mov ecx, esi
  call ElementClient.exe+58BDF0

ExitSmartNPC:
  pop esi
  pop ebx
  pop edi
  mov esp, ebp
  pop ebp
  ret

createthread(SmartMoveToNPC)

[DISABLE]

unregistersymbol(SmartMoveToNPC)
dealloc(SmartMoveToNPC)