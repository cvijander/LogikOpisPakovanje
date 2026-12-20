using System.Text;

namespace LogikOpisPakovanje;

// Dodaje tekst o pakovanju na KRAJ polja Opis u Logiku (kartica proizvoda -> Detalji).
//
// Rezimi (pokreces iz foldera projekta):
//   dotnet run -- istrazi                      zapise polja otvorene kartice u logik_polja.txt
//   dotnet run -- suvo 8716309088596           SUVI PROLAZ za jedan artikal: nadje, otvori, napravi backup, pokaze sta bi dodao, Otkazi
//   dotnet run -- suvo                         suvi prolaz za sve iz Excela
//   dotnet run -- upisi 8716309088596          PRAVI UPIS za jedan artikal + ponovo otvori i proveri
//   dotnet run -- upisi-sve                    pravi upis za sve (staje na prvoj gresci)
//   dotnet run -- vrati 8716309088596          vrati originalni Opis iz backupa
//
// Excel: pakovanje_50_artikala.xlsx pored programa (ili putanja kao treci argument).
internal class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string rezim = args.Length > 0 ? args[0].ToLower() : "";
        string? barkod = args.Length > 1 ? args[1] : null;
        string excel = args.Length > 2 ? args[2] : "pakovanje_50_artikala.xlsx";

        try
        {
            switch (rezim)
            {
                case "istrazi": Istrazivac.Istrazi(); break;
                case "suvo": Obrada.Pokreni(excel, barkod, upisi: false, sve: barkod == null); break;
                case "upisi":
                    if (barkod == null) { Console.WriteLine("Navedi barkod: dotnet run -- upisi 8716309088596"); break; }
                    Obrada.Pokreni(excel, barkod, upisi: true, sve: false); break;
                case "upisi-sve":
                    Console.Write("PRAVI UPIS za SVE artikle iz Excela. Ukucaj DA za nastavak: ");
                    if (Console.ReadLine()?.Trim().ToUpper() == "DA") Obrada.Pokreni(excel, null, upisi: true, sve: true);
                    break;
                case "vrati":
                    if (barkod == null) { Console.WriteLine("Navedi barkod: dotnet run -- vrati 8716309088596"); break; }
                    Obrada.Vrati(barkod); break;
                default:
                    Console.WriteLine("Rezimi: istrazi | suvo [barkod] | upisi <barkod> | upisi-sve | vrati <barkod>");
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("GRESKA: " + ex.Message);
            Console.ResetColor();
        }

        Console.WriteLine("Pritisni Enter za izlaz.");
        Console.ReadLine();
    }
}
