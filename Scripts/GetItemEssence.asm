use32
org {ALLOC_ADDR}

jmp ThreadBuscaEssence

Resultado_Essence:
  dd 0x0
Resultado_DataType:
  dd 0x0
Iter_Buffer:
  dd 0x0, 0x0, 0x0
Busca_ItemID:
  dd {ESSENCE_ITEM_ID}
ThreadBuscaEssence:
  pushad

  mov eax, [0x00E39F5C]
  test eax, eax
  je Fim_Thread

  mov ebx, [eax+0x00000224]
  test ebx, ebx
  je Fim_Thread

  lea edi, [ebx+0x00000D60]
  mov ecx, edi

  lea eax, [Busca_ItemID]
  push eax
  lea eax, [Iter_Buffer]
  push eax
  call 0x00490F80

  mov ecx, [eax+0x08]
  test ecx, ecx
  je Nao_Encontrou
  cmp ecx, edi
  je Nao_Encontrou

  mov edx, [ecx+0x08]
  test edx, edx
  je Nao_Encontrou
  cmp edx, 0x00000080
  jae Nao_Encontrou
  mov [Resultado_DataType], edx

  mov esi, [ecx+0x0C]

  mov eax, [ebx+0x00000E60]
  test eax, eax
  je Nao_Encontrou
  mov ecx, [eax+edx*4]
  imul ecx, esi

  mov eax, [ebx+0x00000E50]
  test eax, eax
  je Nao_Encontrou
  mov eax, [eax+edx*4]
  test eax, eax
  je Nao_Encontrou
  add eax, ecx

  cmp edx, 0x3B
  jne Salva_Resultado
  mov eax, [eax]

Salva_Resultado:
  mov [Resultado_Essence], eax
  jmp Fim_Thread

Nao_Encontrou:
  mov dword ptr [Resultado_Essence], 0x0
  mov dword ptr [Resultado_DataType], 0xFFFFFFFF

Fim_Thread:
  popad
  ret