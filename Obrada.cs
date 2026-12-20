using FlaUI.Core.AutomationElements;

namespace LogikOpisPakovanje;

public static class Obrada
{
    const string Oznaka = "Količina u kartonu";   // ako ovo vec pise u Opisu, artikal je vec obradjen

    public static void Pokreni(string excel, string? samoBarkod, bool upisi, bool sve)
    {
        var lista = Artikli.Ucitaj(excel);
        if (samoBarkod != null)
        {
            // moze i vise barkodova odvojenih zarezom: upisi 111,222,333
            var trazeni = samoBarkod.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            lista = lista.Where(a => trazeni.Contains(a.Barkod)).ToList();
        }
        if (lista.Count == 0) { Console.WriteLine("Nema artikala za obradu (proveri barkod/Excel)."); return; }

        Console.WriteLine($"{(upisi ? "PRAVI UPIS" : "SUVI PROLAZ")} za {lista.Count} artikal(a). Skloni ruke sa misa i tastature!");
        Thread.Sleep(2000);

        using var logik = new Logik();
        logik.OtvoriProizvode();

        int ok = 0, preskoceno = 0;
        bool greska = false;
        foreach (var a in lista)
        {
            Console.WriteLine($"--- {a.Sifra} ({a.Barkod})");
            string rez = ObradiJedan(logik, a, upisi);
            Console.WriteLine("    " + rez);
            if (rez.StartsWith("GRESKA"))
            {
                Console.WriteLine("Stajem zbog greske. Proveri Logik pa pokreni ponovo (obradjeni se preskacu).");
                greska = true;
                break;
            }
            if (rez.StartsWith("PRESKOCENO")) preskoceno++; else ok++;
        }
        Baner(greska, $"Obradjeno: {ok}, preskoceno: {preskoceno}. Zapisnik: {Backup.Folder}\\zapisnik.csv");
    }

    static string ObradiJedan(Logik logik, Artikal a, bool upisi)
    {
        string status;
        Window? kartica = null;
        try
        {
            if (!logik.NadjiPoBarkodu(a.Barkod))
                return Zapisi(a, "GRESKA", $"pretraga nije nasla tacno 1 artikal ({logik.BrojStavki()})");

            kartica = logik.OtvoriPrviRezultat();

            if (!Logik.KarticaImaBarkod(kartica, a.Barkod))
            {
                Logik.Klikni(kartica, "Otkaži");
                return Zapisi(a, "GRESKA", "otvorena kartica nema ovaj barkod - nista nije menjano");
            }

            Logik.IdiNaDetalje(kartica);
            var opis = Logik.PoljeOpis(kartica);
            string stari = Logik.Procitaj(opis);

            if (stari.Contains(Oznaka))
            {
                Logik.Klikni(kartica, "Otkaži");
                return Zapisi(a, "PRESKOCENO", "Opis vec sadrzi podatke o pakovanju");
            }

            if (!Backup.SacuvajOriginal(a.Barkod, stari))
            {
                Logik.Klikni(kartica, "Otkaži");
                return Zapisi(a, "GRESKA", "backup nije sacuvan - nista nije menjano");
            }

            string novi = stari.TrimEnd() + (stari.Trim().Length > 0 ? "\r\n\r\n" : "") + a.TekstZaOpis;
            Backup.SacuvajNovi(a.Barkod, novi);

            if (!upisi)
            {
                Logik.Klikni(kartica, "Otkaži");
                Console.WriteLine("    Dodao bih na kraj Opisa:\n      " + a.TekstZaOpis.Replace("\r\n", "\n      "));
                return Zapisi(a, "SUVO", "backup napravljen, nista nije upisano");
            }

            // tacno jedan prazan red izmedju starog teksta i novog bloka, bez obzira na to
            // koliko praznih redova je stari tekst vec imao na kraju
            string razmak;
            if (stari.Trim().Length == 0) razmak = "";
            else if (stari.EndsWith("\r\n\r\n")) razmak = "";
            else if (stari.EndsWith("\r\n")) razmak = "\r\n";
            else razmak = "\r\n\r\n";
            string dodatak = razmak + a.TekstZaOpis;
            Logik.Klikni(kartica, "Promeni");   // dugme dole na Detaljima: tek posle njega polja mogu da se menjaju
            Console.WriteLine("    [INFO] Kliknuto Promeni");
            Logik.DodajNaKraj(opis, dodatak);
            string posle = Logik.Procitaj(opis);
            if (posle != stari + dodatak)
            {
                // DIJAGNOSTIKA: sacuvaj sta je stvarno u polju i pokazi gde se razlikuje
                string ocekivano = stari + dodatak;
                File.WriteAllText(Path.Combine(Backup.Folder, a.Barkod + "_posle.txt"), posle, System.Text.Encoding.UTF8);
                int i = 0;
                while (i < posle.Length && i < ocekivano.Length && posle[i] == ocekivano[i]) i++;
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"    Provera nije prosla. Duzina u polju: {posle.Length}, ocekivano: {ocekivano.Length}, prva razlika na znaku {i}.");
                string Prikaz(string t) => t.Substring(i, Math.Min(40, Math.Max(0, t.Length - i)))
                                            .Replace("\r", "\\r").Replace("\n", "\\n");
                Console.WriteLine("    U polju pise : '" + Prikaz(posle) + "'");
                Console.WriteLine("    Ocekivao sam : '" + Prikaz(ocekivano) + "'");
                Console.WriteLine($"    Sacuvano u {Backup.Folder}\\{a.Barkod}_posle.txt");
                Console.ResetColor();
                Console.WriteLine("    Pogledaj polje Opis u Logiku, pa pritisni Enter (program ce kliknuti Otkaži).");
                Console.ReadLine();

                Logik.Klikni(kartica, "Otkaži");
                return Zapisi(a, "GRESKA", "tekst se nije upisao u polje - kliknuto Otkaži");
            }
            Logik.Klikni(kartica, "Primeni");   // prvo Primeni (sacuva izmenu)...
            Console.WriteLine("    [INFO] Kliknuto Primeni");
            Logik.Klikni(kartica, "U redu");    // ...pa U redu (zatvori karticu)
            Console.WriteLine("    [INFO] Kliknuto U redu");
            kartica = null;

            // provera: ponovo otvori i procitaj
            if (!logik.NadjiPoBarkodu(a.Barkod)) return Zapisi(a, "UPISANO?", "upisano, ali provera nije uspela da nadje artikal");
            var k2 = logik.OtvoriPrviRezultat();
            Logik.IdiNaDetalje(k2);
            bool potvrdjeno = Logik.Procitaj(Logik.PoljeOpis(k2)).Contains(Oznaka);
            Logik.Klikni(k2, "Otkaži");
            status = potvrdjeno ? "UPISANO" : "GRESKA";
            return Zapisi(a, status, potvrdjeno ? "upisano i provereno" : "posle cuvanja Opis NEMA novi tekst");
        }
        catch (Exception ex)
        {
            try { if (kartica != null) Logik.Klikni(kartica, "Otkaži"); } catch { }
            return Zapisi(a, "GRESKA", ex.Message);
        }
    }

    // Veliki obojeni natpis na kraju: ZELENO = sve u redu, CRVENO = stao zbog greske.
    static void Baner(bool greska, string poruka)
    {
        var staraPozadina = Console.BackgroundColor;
        var staraBoja = Console.ForegroundColor;
        Console.BackgroundColor = greska ? ConsoleColor.DarkRed : ConsoleColor.DarkGreen;
        Console.ForegroundColor = ConsoleColor.White;
        string naslov = greska ? "   GRESKA - PROGRAM JE STAO   " : "   GOTOVO - SVE JE U REDU   ";
        Console.WriteLine();
        Console.WriteLine(new string(' ', 60));
        Console.WriteLine(naslov.PadRight(60));
        Console.WriteLine(("   " + poruka).PadRight(60));
        Console.WriteLine(new string(' ', 60));
        Console.BackgroundColor = staraPozadina;
        Console.ForegroundColor = staraBoja;
        Console.WriteLine();
        try { Console.Beep(greska ? 400 : 1000, greska ? 700 : 300); } catch { }
    }

    static string Zapisi(Artikal a, string status, string poruka)
    {
        Backup.Zapisnik(a.Barkod, a.Sifra, status, poruka);
        return status + ": " + poruka;
    }

    public static void Vrati(string barkod)
    {
        string? original = Backup.UcitajOriginal(barkod)
            ?? throw new Exception("Nema backupa za " + barkod);

        Console.Write($"Vracam originalni Opis za {barkod}. Ukucaj DA za nastavak: ");
        if (Console.ReadLine()?.Trim().ToUpper() != "DA") return;

        using var logik = new Logik();
        logik.OtvoriProizvode();
        if (!logik.NadjiPoBarkodu(barkod)) throw new Exception("Nisam nasao tacno jedan artikal.");
        var k = logik.OtvoriPrviRezultat();
        if (!Logik.KarticaImaBarkod(k, barkod)) { Logik.Klikni(k, "Otkaži"); throw new Exception("Pogresna kartica."); }
        Logik.IdiNaDetalje(k);
        var opis = Logik.PoljeOpis(k);
        Logik.Klikni(k, "Promeni");
        Logik.ZameniSve(opis, original);

        // provera pre cuvanja: polje mora biti TACNO kao original
        string posle = Logik.Procitaj(opis);
        if (Norm(posle) != Norm(original))
        {
            File.WriteAllText(Path.Combine(@"D:\LogikBackup\Opis", barkod + "_vrati_greska.txt"), posle);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"GRESKA: tekst u polju nije isti kao original ({posle.Length} umesto {original.Length} znakova).");
            Console.WriteLine("Ne cuvam - klikcem Otkazi. Sadrzaj polja je u " + barkod + "_vrati_greska.txt");
            Console.ResetColor();
            Logik.Klikni(k, "Otkaži");
            Backup.Zapisnik(barkod, "", "GRESKA", "vrati: tekst se ne poklapa sa originalom");
            return;
        }
        Logik.Klikni(k, "Primeni");
        Logik.Klikni(k, "U redu");
        Backup.Zapisnik(barkod, "", "VRACENO", "original vracen iz backupa i proveren");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Original vracen i proveren.");
        Console.ResetColor();
    }

    static string Norm(string t) => t.Replace("\r\n", "\n").TrimEnd();

}