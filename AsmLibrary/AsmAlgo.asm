.DATA
    ; Wyrównanie danych do granicy 16 bajtów (optymalizacja dostêpu dla architektury x64)
    ALIGN 16
    ; Wektor 32-bajtowy (256 bitów) wype³niony wartoœciami FFh (255)
    ; S³u¿y jako odjemna w operacji odejmowania nasyconego (negacji bajtów)
    all_ones    db 32 dup(0FFh)
    
    ; Ponowne wyrównanie dla kolejnej sta³ej
    ALIGN 16
    ; Maska dla 8 pikseli (32 bajty). Wartoœæ FFh znajduje siê na co 4. bajcie (kana³ Alpha)
    ; Zapobiega ona uzyskaniu przezroczystoœci po operacji negacji (wymusza Alpha = 255)
    alpha_mask  db 8 dup(00h, 00h, 00h, 0FFh)
    .CODE

; Definicja procedury ProcessChunk
; Wejœcie: rcx (adres bitmapy), rdx (indeks startowy), r8 (indeks koñcowy)
ProcessChunk PROC
    ; 1. Obliczenie adresu fizycznego pierwszego bajtu: rcx = adres + przesuniêcie
    add rcx, rdx            
    
    ; 2. Obliczenie ca³kowitej liczby bajtów do przetworzenia: r8 = koniec - start
    sub r8, rdx             
    
    ; 3. Sprawdzenie, czy licznik danych jest dodatni; jeœli nie, zakoñcz procedurê
    cmp r8, 0
    jle Done                

    ; 4. Za³adowanie sta³ych z pamiêci do rejestrów YMM (256-bitowych)
    ; VMOVDQU (Move Unaligned) umo¿liwia bezpieczny odczyt danych niezale¿nie od wyrównania adresu
    vmovdqu ymm0, ymmword ptr [all_ones]    ; Rejestr ymm0 wype³niony 255
    vmovdqu ymm2, ymmword ptr [alpha_mask]  ; Rejestr ymm2 z mask¹ kana³u Alpha

; --- Pêtla G³ówna AVX2 (Przetwarzanie 32 bajtów / 8 pikseli jednoczeœnie) ---
ProcessLoopVector:
    ; SprawdŸ, czy pozosta³o jeszcze co najmniej 32 bajty danych
    cmp r8, 32
    ; Jeœli zosta³o mniej ni¿ 32 bajty, przejdŸ do pêtli skalarnej (obs³uga koñcówki)
    jl ProcessLoopScalar

    ; Wczytaj 32 bajty (8 pikseli) z pamiêci obrazu do rejestru ymm1
    vmovdqu ymm1, ymmword ptr [rcx]
    
    ; Wykonaj odejmowanie bajtów: ymm1 = 255 - ymm1 (operacja negacji kolorów)
    vpsubb ymm1, ymm0, ymm1 
    
    ; Napraw kana³ Alpha: logiczny OR z mask¹ (0,0,0,255) przywraca nieprzezroczystoœæ
    vpor ymm1, ymm1, ymm2   
    
    ; Zapisz przetworzony wektor z powrotem do pamiêci RAM
    vmovdqu ymmword ptr [rcx], ymm1
    
    ; Przesuñ wskaŸnik adresu o 32 bajty (8 pikseli dalej)
    add rcx, 32
    ; Zmniejsz licznik pozosta³ych bajtów o 32
    sub r8, 32
    ; Kontynuuj pêtlê wektorow¹, dopóki r8 nie spadnie poni¿ej 32
    jnz ProcessLoopVector 

; --- Pêtla Koñcowa Skalarna (Przetwarzanie pozosta³ych bajtów jeden po drugim) ---
ProcessLoopScalar:
    ; SprawdŸ, czy przetworzono ju¿ wszystkie bajty
    cmp r8, 0
    jle Done

    ; Pobierz pojedynczy bajt (sk³adow¹ koloru) do rejestru 8-bitowego al
    mov al, byte ptr [rcx]
    ; Zaneguj wszystkie bity w rejestrze al (odpowiednik 255 - x)
    not al                  
    ; Zapisz zanegowany bajt z powrotem do pamiêci obrazu
    mov byte ptr [rcx], al

    ; Przesuñ wskaŸnik adresu o 1 bajt
    inc rcx
    ; Zmniejsz licznik o 1
    dec r8
    ; Kontynuuj, dopóki r8 > 0
    jnz ProcessLoopScalar

Done:
    ; Instrukcja vzeroupper czyœci górne czêœci rejestrów YMM
    ; Zapobiega spadkom wydajnoœci (tzw. AVX-SSE penalty) po powrocie do kodu zarz¹dzanego
    vzeroupper 
    ; Powrót z procedury do programu g³ównego
    ret
ProcessChunk ENDP

; Koniec pliku asemblerowego
END