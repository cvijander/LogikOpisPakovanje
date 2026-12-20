using ClosedXML.Excel;

namespace LogikOpisPakovanje;

public record Artikal(string Barkod, string Sifra, string TekstZaOpis);

public static class Artikli
{
    // Cita list "Pakovanje": kolone "EAN", "Šifra" i "Tekst za Opis ..."
    public static List<Artikal> Ucitaj(string putanja)
    {
        if (!File.Exists(putanja)) throw new FileNotFoundException("Nema Excel fajla: " + Path.GetFullPath(putanja));

        using var wb = new XLWorkbook(putanja);
        var ws = wb.Worksheet("Pakovanje");
        var zaglavlje = ws.Row(1).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber);

        int colEan = zaglavlje["EAN"];
        int colSifra = zaglavlje["Šifra"];
        int colTekst = zaglavlje.First(k => k.Key.StartsWith("Tekst za Opis")).Value;

        var lista = new List<Artikal>();
        foreach (var red in ws.RowsUsed().Skip(1))
        {
            string ean = red.Cell(colEan).GetString().Trim();
            string tekst = red.Cell(colTekst).GetString().Trim();
            if (ean.Length == 0 || tekst.Length == 0) continue;
            // Excel ponekad cuva \n, a Logik (Windows memo) ocekuje \r\n
            tekst = tekst.Replace("\r\n", "\n").Replace("\n", "\r\n");
            lista.Add(new Artikal(ean, red.Cell(colSifra).GetString().Trim(), tekst));
        }
        return lista;
    }
}
