use32
org {ALLOC_ADDR}

push ebp
mov ebp, esp
push edi
push ebx
push esi

; Zera saidas em {OUT_ADDR} (8 dwords = 32 bytes)
mov edi, {OUT_ADDR}
mov [edi + 0x00], dword 0
mov [edi + 0x04], dword 0
mov [edi + 0x08], dword 0
mov [edi + 0x0C], dword 0
mov [edi + 0x10], dword 0
mov [edi + 0x14], dword 0
mov [edi + 0x18], dword 0
mov [edi + 0x1C], dword 0xFFFFFFFF

; 1. GetRequiredLevel(skillID, nextLvl)
mov eax, {FN_REQ_LVL}
test eax, eax
je SkipReqLvl
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
mov edi, {OUT_ADDR}
mov [edi + 0x00], eax
SkipReqLvl:

; 2. GetRequiredSp(skillID, nextLvl)
mov eax, {FN_REQ_SP}
test eax, eax
je SkipReqSp
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
mov edi, {OUT_ADDR}
mov [edi + 0x04], eax
SkipReqSp:

; 3. GetRequiredMoney(skillID, nextLvl)
mov eax, {FN_REQ_MONEY}
test eax, eax
je SkipReqMoney
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
mov edi, {OUT_ADDR}
mov [edi + 0x08], eax
SkipReqMoney:

; 4. GetRequiredBook(skillID, nextLvl)
mov eax, {FN_REQ_BOOK}
test eax, eax
je SkipReqBook
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
mov edi, {OUT_ADDR}
mov [edi + 0x0C], eax
SkipReqBook:

; 5. GetRequiredRealmLevel(skillID, nextLvl)
mov eax, {FN_REQ_REALM}
test eax, eax
je SkipReqRealm
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
mov edi, {OUT_ADDR}
mov [edi + 0x10], eax
SkipReqRealm:

; 6. ElementSkill::Create(skillID, nextLvl) -> Classe [pStub+0x08], MaxLevel [pStub+0x18], Cultivo [pStub+0x20]
mov eax, {FN_CREATE_SKILL}
test eax, eax
je DoneSkillInfo
push {NEXT_LVL}
push {SKILL_ID}
call eax
add esp, 8
test eax, eax
je DoneSkillInfo

mov esi, eax
mov edi, [esi + 0x04]
test edi, edi
je DestroySkillObj

mov ebx, {OUT_ADDR}
mov ecx, [edi + 0x08]
mov [ebx + 0x1C], ecx
mov ecx, [edi + 0x18]
mov [ebx + 0x18], ecx
mov ecx, [edi + 0x20]
mov [ebx + 0x14], ecx

DestroySkillObj:
mov eax, [esi]
test eax, eax
je DoneSkillInfo
mov eax, [eax]
test eax, eax
je DoneSkillInfo
mov ecx, esi
call eax

DoneSkillInfo:
pop esi
pop ebx
pop edi
mov esp, ebp
pop ebp
ret