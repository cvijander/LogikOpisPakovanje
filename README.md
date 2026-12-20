# LogikOpisPakovanje

C# konzolna aplikacija koja automatski dopisuje podatke o transportnom pakovanju na kraj polja **Opis** u Logik ERP-u (stari Delphi program), preko UI automatizacije (FlaUI / UI Automation).

Napravljena za stvaran posao: 50 artikala je trebalo ručno otvoriti u Logiku i nalepiti 6 redova teksta na kraj opisa, jer se samo Opis sinhronizuje sa web sajtom. Program to radi sam, sa backupom i proverom svakog upisa.

## Šta radi

Za svaki artikal iz Excel tabele:

1. pokreće Logik i prijavljuje se (podaci iz `appsettings.json`)
2. otvara modul Proizvodi i traži artikal po **barkodu**
3. otvara karticu i proverava da je otvoren **baš taj** barkod
4. čita trenutni Opis i čuva ga kao backup (`<barkod>_original.txt`, nikad se ne prepisuje)
5. preskače artikal ako je već obrađen
6. dopisuje tekst na kraj, sa tačno jednim praznim redom
7. **pre čuvanja** proverava da je novi Opis tačno `stari + dodatak` – ako nije, ne čuva ništa i staje
8. klikne Primeni / U redu, ponovo otvori artikal i potvrdi da je upisano
9. sve zapisuje u `zapisnik.csv`; na kraju zeleni ili crveni baner

## Zanimljivi problemi koje je trebalo rešiti

- **Naša slova (č, ć, š, đ, ž) u starom ANSI programu.** Kucanje preko tastature je kvarilo slova, `ValuePattern.SetValue` nije podržan, a clipboard je stalno bio zauzet (udaljena veza). Rešenje: tekst se šalje direktno u polje porukom `EM_REPLACESEL` (`SendMessageA`), sa bajtovima u kodnoj strani 1250.
- **Označavanje celog teksta.** `Ctrl+Shift+End` preko tastature nije bio pouzdan – zamenjeno porukom `EM_SETSEL(0, -1)`.
- **Modul "na vrhu".** Svi moduli u Logiku stoje jedan preko drugog; koji je vidljiv proverava se sa `WindowFromPoint` + `GetParent`.
- **Prečice koje "beže".** Ako je Logik već na Proizvodima, ponovni `Ctrl+F4` ga prebacuje na drugi modul – zato provera pre slanja tastera, i provera da je Logik stvarno u prvom planu (inače bi tasteri otišli u drugi prozor).
- **Spor server.** Kartica artikla ume da se otvori i posle 10+ sekundi – čekanje sa ponovnim pokušajem.

## Upotreba

```
dotnet run -- istrazi                    # ispis kontrola u Logiku (za razvoj)
dotnet run -- suvo [barkod]              # samo pokaže šta bi uradio, ništa ne menja
dotnet run -- upisi <barkod[,barkod…]>   # upis za jedan ili više artikala
dotnet run -- upisi-sve                  # svi iz tabele (traži potvrdu DA)
dotnet run -- vrati <barkod>             # vraća originalni Opis iz backupa (uz proveru)
```

Pre prvog pokretanja: kopiraj `appsettings.example.json` u `appsettings.json` i upiši svoje podatke. `appsettings.json` je u `.gitignore`.

Excel tabela (list **Pakovanje**) treba da ima kolone `EAN`, `Šifra` i `Tekst za Opis…`.

## Tehnologije

.NET 10 · C# · FlaUI.UIA3 (UI Automation) · ClosedXML · Win32 API (`SendMessage`, `WindowFromPoint`, `SetForegroundWindow`)

## Napomena

Repozitorijum sadrži samo kod. Podaci firme (tabele, backup opisa, zapisnik) i pristupni podaci nisu deo repozitorijuma.
