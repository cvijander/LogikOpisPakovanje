using System.Text.Json;

namespace LogikOpisPakovanje;

public class Podesavanja
{
    public string LogikPutanja { get; set; } = "";
    public string KorisnickoIme { get; set; } = "";
    public string Lozinka { get; set; } = "";

    // Isti appsettings.json kao kod AutomationRezToInterV1 - samo ga iskopiraj pored programa.
    public static Podesavanja Ucitaj()
    {
        string putanja = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(putanja))
            throw new Exception("Nema appsettings.json pored programa: " + putanja);
        return JsonSerializer.Deserialize<Podesavanja>(File.ReadAllText(putanja))
               ?? throw new Exception("appsettings.json nije ispravan.");
    }
}
