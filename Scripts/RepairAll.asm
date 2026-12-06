; =========================================================
; RepairAll.asm - Dispara Repair All via ElementClient.exe+509B50
; Pacote (16 bytes): 25 00 03 00 00 00 06 00 00 00 FF FF FF FF 00 00
; =========================================================

[BITS 32]

pushad                  ; Salva EAX, ECX, EDX, EBX, ESP, EBP, ESI, EDI
pushfd                  ; Salva flags do processador

sub esp, 0x10           ; Reserva 16 bytes na pilha para montar o pacote
mov esi, esp            ; ESI aponta para o início do buffer de 16 bytes

; [esi+00] -> WORD 0x0025 (37 dec): 25 00
mov word [esi+0x00], 0x0025

; [esi+02] -> DWORD 0x00000003 (3 dec): 03 00 00 00
mov dword [esi+0x02], 0x00000003

; [esi+06] -> DWORD 0x00000006 (6 dec): 06 00 00 00
mov dword [esi+0x06], 0x00000006

; [esi+0A] -> DWORD 0xFFFFFFFF: FF FF FF FF
mov dword [esi+0x0A], 0xFFFFFFFF

; [esi+0E] e [esi+0F] -> 2 bytes zerados (00 00)
mov word [esi+0x0E], 0x0000
; =========================================================
; Envio do pacote para ElementClient.exe+509B50
; =========================================================

mov ecx, [0x00A39F5C]   ; Ponteiro base global do jogador/cliente (ajuste com base do módulo se necessário)
mov ecx, [ecx+0x20]     ; Sub-estrutura usada antes da chamada

push esi                ; Ponteiro para o buffer de 16 bytes
push 0x000000B9         ; Parâmetro fixo da função
push 0x000000A9         ; Parâmetro fixo da função
call 0x00509B50         ; Chama a rotina de envio/ação do cliente (ajustar para base + 0x509B50)

add esp, 0x10           ; Libera os 16 bytes do buffer local montado em ESI

popfd                   ; Restaura flags
popad                   ; Restaura registradores gerais
ret                     ; Retorna ao ponto de chamada / thread stub