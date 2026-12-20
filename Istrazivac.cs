using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace LogikOpisPakovanje;

public static class Istrazivac
{
    public static void Istrazi()
    {
        Console.WriteLine("Otvori karticu artikla u Logiku, pa pritisni Enter.");
        Console.ReadLine();
        using var automation = new UIA3Automation();
        var sb = new StringBuilder();
        foreach (var p in automation.GetDesktop().FindAllChildren()
                     .Where(w => (w.ClassName ?? "").StartsWith("T") && ((w.Name ?? "").Contains("Logik") || (w.Name ?? "").Contains("Proizvod"))))
        {
            sb.AppendLine($"=== PROZOR: '{p.Name}'  klasa={p.ClassName}");
            Ispisi(p, 0, sb);
        }
        string fajl = Path.Combine(AppContext.BaseDirectory, "logik_polja.txt");
        File.WriteAllText(fajl, sb.ToString(), Encoding.UTF8);
        Console.WriteLine("Zapisano u: " + fajl);
    }

    static void Ispisi(AutomationElement el, int d, StringBuilder sb)
    {
        if (d > 12) return;
        string v = "";
        try { if (el.Patterns.Value.IsSupported) v = (el.Patterns.Value.Pattern.Value.Value ?? "").Replace("\r", " ").Replace("\n", " "); } catch { }
        if (v.Length > 40) v = v[..40] + "...";
        string S(Func<string?> f) { try { return f() ?? ""; } catch { return ""; } }
        sb.AppendLine($"{new string(' ', d * 2)}{S(() => el.ControlType.ToString())} | ime='{S(() => el.Name)}' | klasa='{S(() => el.ClassName)}' | vrednost='{v}' | pozicija={S(() => el.BoundingRectangle.ToString())}");
        AutomationElement[] deca; try { deca = el.FindAllChildren(); } catch { return; }
        foreach (var c in deca) Ispisi(c, d + 1, sb);
    }
}
