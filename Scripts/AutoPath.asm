use32
org {ALLOC_ADDR}

jmp runCode

coordsBuf:
  dd {AUTOPATH_X}
  dd {AUTOPATH_Y}
  dd {AUTOPATH_Z}

npcIdVal:
  dd {AUTOPATH_NPC_ID}

questIdVal:
  dd {AUTOPATH_QUEST_ID}

savedEsp:
  dd 0x0
runCode:
  pushad
  pushfd
  mov [savedEsp], esp

  mov eax, [0x00E39F5C]
  test eax, eax
  jz exitCode
  mov eax, [eax+0x1C]
  test eax, eax
  jz exitCode
  cmp dword ptr [eax+0x6C], 0
  je exitCode

  lea ecx, [coordsBuf]
  mov edx, [npcIdVal]
  mov eax, [questIdVal]
  push eax
  call 0x008D5FC0

exitCode:
  mov esp, [savedEsp]
  popfd
  popad
  ret