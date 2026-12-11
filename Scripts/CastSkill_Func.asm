; --- Scripts\CastSkill_Func.asm ---
use32
org {ALLOC_ADDR}

pushad

mov esi, {SKILL_ID}             ; O runner injeta o uint32 da skill aqui

; 1. Navega até o HostPlayer
mov eax, [0x00E39F5C]
test eax, eax
jz fim

mov eax, [eax + 0x1C]
test eax, eax
jz fim

mov ecx, [eax + 0x2C]           ; ECX = HostPlayer (this)
test ecx, ecx
jz fim

; 2. Lê o Target ID atual do jogador (+0x59C)
mov edx, [ecx + 0x59C]
test edx, edx                   ; Aborta se não houver alvo selecionado
jz fim

; 3. Empilha os 4 parâmetros (nenhuma instrução acima alterou ESI)
push 0x00                       ; Param4 = 0
push edx                        ; TargetID (puxado de [HostPlayer + 0x59C])
push 0x00                       ; bForceAttack = 0
push esi                        ; SkillID passado pelo runner

; 4. Chama ElementClient.exe + 0x3E51A0 (0x00400000 + 0x3E51A0)
mov eax, 0x007E51A0
call eax

fim:
popad
ret