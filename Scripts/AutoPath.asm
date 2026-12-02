[ENABLE]
alloc(autoPathMem, 128)
alloc(autoPathCode, 256)

label(coordsBuf)
label(npcIdVal)
label(questIdVal)
label(savedEsp)
label(runCode)
label(exitCode)

autoPathMem:
coordsBuf:
  dd AUTOPATH_X
  dd AUTOPATH_Y
  dd AUTOPATH_Z

npcIdVal:
  dd AUTOPATH_NPC_ID

questIdVal:
  dd AUTOPATH_QUEST_ID

savedEsp:
  dd 0

autoPathCode:
runCode:
  pushad
  pushfd
  mov [savedEsp], esp

  mov eax, [BASE_ADDR]
  test eax, eax
  jz exitCode
  mov eax, [eax+1C]
  test eax, eax
  jz exitCode
  cmp dword ptr [eax+6C], 0
  je exitCode

  lea ecx, [coordsBuf]
  mov edx, [npcIdVal]
  push [questIdVal]
  call FUNC_AUTOPATH

exitCode:
  mov esp, [savedEsp]
  popfd
  popad
  ret

createthread(autoPathCode)

[DISABLE]