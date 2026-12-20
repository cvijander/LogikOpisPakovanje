using System.Text;

namespace LogikOpisPakovanje;

public static class Backup
{
    public const string Folder = @"D:\LogikBackup\Opis";

    // Prvi backup se NIKAD ne prepisuje: tako uvek ostaje pravi original.
    public static bool SacuvajOriginal(string barkod, string opis)
    {
        Directory.CreateDirectory(Folder);
        string putanja = Path.Combine(Folder, $"{barkod}_original.txt");
        if (!File.Exists(putanja)) File.WriteAllText(putanja, opis, Encoding.UTF8);
        return File.Exists(putanja);
    }

    public static void SacuvajNovi(string barkod, string opis)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, $"{barkod}_novi.txt"), opis, Encoding.UTF8);
    }

    public static string? UcitajOriginal(string barkod)
    {
        string putanja = Path.Combine(Folder, $"{barkod}_original.txt");
        return File.Exists(putanja) ? File.ReadAllText(putanja, Encoding.UTF8) : null;
    }

    public static void Zapisnik(string barkod, string sifra, string status, string poruka)
    {
        Directory.CreateDirectory(Folder);
        string putanja = Path.Combine(Folder, "zapisnik.csv");
        bool nov = !File.Exists(putanja);
        using var w = new StreamWriter(putanja, append: true, Encoding.UTF8);
        if (nov) w.WriteLine("Vreme;Barkod;Sifra;Status;Poruka");
        w.WriteLine($"{DateTime.Now:dd.MM.yyyy HH:mm:ss};{barkod};{sifra};{status};{poruka.Replace(';', ',')}");
    }
}
