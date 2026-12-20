using System.Drawing;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace LogikOpisPakovanje;

// Sve sto dira Logik je ovde. Elemente trazimo po imenu i klasi; jedino klik u tabelu
// za pretragu i u listu rezultata ide relativno u odnosu na tu tabelu.
public sealed class Logik : IDisposable
{
    readonly UIA3Automation _auto = new();
    readonly AutomationElement _desktop;
    readonly Window _glavni;
    readonly Podesavanja _pod = Podesavanja.Ucitaj();
    readonly int _procesId;

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr hWnd);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

    public Logik()
    {
        _desktop = _auto.GetDesktop();

        Console.WriteLine("[INFO] Pokrecem Logik: " + _pod.LogikPutanja);
        var app = FlaUI.Core.Application.Launch(_pod.LogikPutanja);
        _procesId = app.ProcessId;

        _glavni = Retry.WhileNull(
                () => _desktop.FindAllChildren(cf => cf.ByClassName("TConsoleForm"))
                              .FirstOrDefault(w => w.Properties.ProcessId.ValueOrDefault == _procesId),
                TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(300)).Result?.AsWindow()
            ?? throw new Exception("Glavni prozor Logika se nije pojavio za 30 s.");
        Thread.Sleep(4500);   // Logik se jos ucitava i posle pojave prozora
        try { _glavni.Patterns.Window.Pattern.SetWindowVisualState(WindowVisualState.Maximized); } catch { }
        Thread.Sleep(800);
        Console.WriteLine("[SUCCESS] Logik pokrenut: " + _glavni.Name);
    }

    public void Dispose() => _auto.Dispose();

    // ---------- modul Proizvodi ----------

    // Svi moduli (Dokumenti, Partneri, Proizvodi...) postoje u isto vreme, jedan preko drugog.
    // Zato ne pitamo "da li postoji" nego "da li je panel Proizvoda ZAISTA na vrhu":
    // pitamo Windows koji prozor je na sredini panela i da li pripada panelu Proizvoda.
    bool ProizvodiNaVrhu()
    {
        var nav = _glavni.FindFirstDescendant(cf => cf.ByClassName("TProductNavigatorForm"));
        if (nav == null) return false;
        IntPtr navH = nav.Properties.NativeWindowHandle.ValueOrDefault;
        var r = nav.BoundingRectangle;
        IntPtr h = WindowFromPoint(new Point(r.Left + r.Width / 2, r.Top + r.Height / 2));
        while (h != IntPtr.Zero)
        {
            if (h == navH) return true;
            h = GetParent(h);
        }
        return false;
    }

    // Zatvara iskacuce "Upozorenje" prozore Logika klikom na "U redu".
    void ZatvoriUpozorenja()
    {
        foreach (var w in _desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window))
                     .Where(w => (w.Name ?? "") == "Upozorenje"
                                 && w.Properties.ProcessId.ValueOrDefault == _procesId))
        {
            w.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button).And(cf.ByName("U redu")))
             ?.AsButton().Invoke();
            Console.WriteLine("[WARNING] Zatvoreno upozorenje Logika.");
            Thread.Sleep(500);
        }
    }

    public void OtvoriProizvode()
    {
        for (int i = 1; i <= 3; i++)
        {
            ZatvoriUpozorenja();
            if (PokusajOtvoriProizvode(i)) return;
            Console.WriteLine($"[WARNING] Pokusaj {i}: Proizvodi nisu na vrhu, probam ponovo...");
            ZatvoriUpozorenja();
            Thread.Sleep(1000);
        }
        throw new Exception("Ni posle 3 pokusaja Proizvodi nisu otvoreni. Nista nije kucano.");
    }

    // Logik u prvi plan i PROVERA da je stvarno u prvom planu (inace bi taster otisao u VS/konzolu)
    bool LogikUPrvomPlanu(IntPtr h)
    {
        for (int i = 0; i < 10; i++)
        {
            SetForegroundWindow(h);
            Thread.Sleep(200);
            if (GetForegroundWindow() == h) return true;
        }
        return false;
    }

    bool PokusajOtvoriProizvode(int pokusaj)
    {
        IntPtr h = _glavni.Properties.NativeWindowHandle.Value;

        // ako su Proizvodi VEC na vrhu, ne diramo nista
        SetForegroundWindow(h);
        Thread.Sleep(300);
        if (ProizvodiNaVrhu())
        {
            Console.WriteLine("[SUCCESS] Proizvodi su vec otvoreni.");
            return true;
        }

        if (!LogikUPrvomPlanu(h))
            throw new Exception("Logik nece da dodje u prvi plan - ne saljem tastere.");

        if (pokusaj < 3)
        {
            // Ctrl+F4 = Proizvodi (po istom redu kao Ctrl+F5 = Dokumenti u starom programu)
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.F4);
            Console.WriteLine("[INFO] Poslat Ctrl+F4 (Proizvodi)");
        }
        else
        {
            // poslednji pokusaj: klik na "Proizvodi" u donjem levom panelu
            var panel = _glavni.FindAllDescendants(cf => cf.ByClassName("TPanel"))
                .Where(p => !p.IsOffscreen
                            && Math.Abs(p.BoundingRectangle.Left - Math.Max(_glavni.BoundingRectangle.Left, 0)) < 15
                            && p.BoundingRectangle.Width < 400)
                .OrderByDescending(p => p.BoundingRectangle.Top)
                .FirstOrDefault()
                ?? throw new Exception("Ne nalazim donji levi panel sa dugmadima modula.");
            var pr = panel.BoundingRectangle;
            Mouse.Click(new Point(pr.Left + 70, pr.Top + 110));
            Console.WriteLine("[INFO] Klik na Proizvodi (panel + 70,110)");
        }

        // 1) cekaj do 6 s: ili se pojavi Prijava, ili su Proizvodi vec na vrhu
        Window? prijava = null;
        var sat = System.Diagnostics.Stopwatch.StartNew();
        while (sat.ElapsedMilliseconds < 6000)
        {
            prijava = _desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window))
                .FirstOrDefault(w => (w.Name ?? "").Contains("Prijava")
                                     && w.Properties.ProcessId.ValueOrDefault == _procesId)?.AsWindow();
            if (prijava != null || ProizvodiNaVrhu()) break;
            Thread.Sleep(250);
        }

        // 2) ako je Prijava, popuni je iz appsettings.json i cekaj da nestane
        if (prijava != null)
        {
            Thread.Sleep(500); // da se polja ucitaju
            var polja = prijava.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit));
            var dugmad = prijava.FindAllDescendants(cf => cf.ByControlType(ControlType.Button));
            polja[0].AsTextBox().Text = _pod.Lozinka;        // isti redosled kao u starom programu
            polja[1].AsTextBox().Text = _pod.KorisnickoIme;
            dugmad[1].Click();
            Console.WriteLine("[INFO] Prijava popunjena za: " + _pod.KorisnickoIme);

            var cekaj = System.Diagnostics.Stopwatch.StartNew();
            while (cekaj.ElapsedMilliseconds < 10000)
            {
                bool josTu = _desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window))
                    .Any(w => (w.Name ?? "").Contains("Prijava")
                              && w.Properties.ProcessId.ValueOrDefault == _procesId);
                if (!josTu) break;
                Thread.Sleep(250);
            }
        }

        // 3) cekaj do 10 s da Proizvodi stvarno budu na vrhu
        var s3 = System.Diagnostics.Stopwatch.StartNew();
        while (s3.ElapsedMilliseconds < 10000)
        {
            SetForegroundWindow(h);
            if (ProizvodiNaVrhu())
            {
                Console.WriteLine("[SUCCESS] Otvoren modul Proizvodi.");
                Thread.Sleep(500);
                return true;
            }
            if (_desktop.FindAllChildren(cf => cf.ByControlType(ControlType.Window))
                    .Any(w => (w.Name ?? "") == "Upozorenje" && w.Properties.ProcessId.ValueOrDefault == _procesId))
                return false;   // Logik je otvorio pogresan modul i bunio se
            Thread.Sleep(300);
        }
        return false;
    }

    // ---------- pretraga ----------

    // Upise barkod u levu tabelu pretrage (red "Barkod" = treci red) i klikne Pronađi.
    // Radi kao tvoj EnterReservationNumber: strelica dole do reda, pa upis u polje za izmenu
    // (TInplaceEditList), i PROVERA da je barkod stvarno upisan pre pretrage.
    // Vraca true samo ako je nadjen TACNO jedan artikal.
    public bool NadjiPoBarkodu(string barkod)
    {
        var nav = _glavni.FindFirstDescendant(cf => cf.ByClassName("TProductNavigatorForm"))
                  ?? throw new Exception("Nisam nasao panel za pretragu proizvoda.");
        var tabela = nav.FindFirstDescendant(cf => cf.ByClassName("TValueListEditor"))
                     ?? throw new Exception("Nisam nasao tabelu za pretragu.");
        var pronadji = nav.FindFirstDescendant(cf => cf.ByName("Pronađi"))?.AsButton()
                       ?? throw new Exception("Nisam nasao dugme Pronađi.");
        LogikUPrvomPlanu(_glavni.Properties.NativeWindowHandle.Value);   // vrati Logik u prvi plan

        if (!ProizvodiNaVrhu())
            throw new Exception("Modul Proizvodi nije na vrhu - ne kucam barkod.");

        var r = tabela.BoundingRectangle;
        // klik u desnu kolonu prvog reda ("Ime"), Home da budemo sigurno na vrhu, pa 2x dole -> "Barkod"
        Mouse.Click(new Point(r.Left + r.Width * 2 / 3, r.Top + 9));
        Thread.Sleep(300);
        Keyboard.Press(VirtualKeyShort.ESCAPE); Keyboard.Release(VirtualKeyShort.ESCAPE);
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.HOME);
        Thread.Sleep(150);
        Keyboard.Type(VirtualKeyShort.DOWN);
        Thread.Sleep(150);
        Keyboard.Type(VirtualKeyShort.DOWN);
        Thread.Sleep(200);
        Keyboard.Type(barkod);               // kucanje samo otvara celiju za izmenu
        Thread.Sleep(400);

        var ed = Retry.WhileNull(
            () => nav.FindAllDescendants(cf => cf.ByClassName("TInplaceEditList")).FirstOrDefault(e => !e.IsOffscreen),
            TimeSpan.FromSeconds(3), TimeSpan.FromMilliseconds(150)).Result
            ?? throw new Exception("Posle kucanja nije se otvorilo polje za upis barkoda u pretrazi.");

        // provera da smo u TRECEM redu (Barkod): polje mora biti ~2 reda ispod vrha tabele
        int pomak = ed.BoundingRectangle.Top - r.Top;
        int visinaReda = Math.Max(ed.BoundingRectangle.Height, 16) + 1;
        if (pomak < visinaReda * 1.5 || pomak > visinaReda * 2.5)
            throw new Exception($"Polje za upis nije u redu Barkod (pomak {pomak}px, red ~{visinaReda}px). Nista nije pretrazeno.");

        var tb = ed.AsTextBox();
        try { tb.Text = barkod; }
        catch
        {
            ed.Focus();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            Keyboard.Type(barkod);
        }
        Thread.Sleep(200);
        string upisano = (tb.Text ?? "").Trim();
        if (upisano != barkod)
        {
            ed.Focus();
            Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
            Keyboard.Type(barkod);
            Thread.Sleep(200);
            upisano = (tb.Text ?? "").Trim();
        }
        if (upisano != barkod)
            throw new Exception($"Barkod se nije upisao u pretragu (u polju pise '{upisano}').");
        Console.WriteLine("[INFO] Barkod upisan u pretragu: " + upisano);

        // potvrdi celiju (Enter), pa cekaj da Pronađi postane aktivno
        Keyboard.Type(VirtualKeyShort.ENTER);
        Thread.Sleep(300);
        var sat = System.Diagnostics.Stopwatch.StartNew();
        while (!pronadji.IsEnabled && sat.ElapsedMilliseconds < 3000)
            Thread.Sleep(200);
        if (pronadji.IsEnabled) pronadji.Invoke();
        else Mouse.Click(pronadji.GetClickablePoint());
        Thread.Sleep(2000);

        string status = BrojStavki();
        Console.WriteLine("[INFO] " + status);
        return status == "Broj stavki: 1";
    }

    public string BrojStavki()
    {
        var t = _glavni.FindAllDescendants(cf => cf.ByControlType(ControlType.Text))
                       .FirstOrDefault(x => (x.Name ?? "").StartsWith("Broj stavki"));
        return t?.Name ?? "(nema statusa)";
    }

    // Dvoklik na prvi red rezultata, pa ceka prozor "Proizvod".
    public Window OtvoriPrviRezultat()
    {
        var viewer = _glavni.FindFirstDescendant(cf => cf.ByClassName("TProductViewerForm"))
                     ?? throw new Exception("Nisam nasao listu proizvoda.");
        var grid = viewer.FindFirstDescendant(cf => cf.ByClassName("TDBGrid"))
                   ?? throw new Exception("Nisam nasao tabelu rezultata.");
        var r = grid.BoundingRectangle;

        // Logik ume da bude spor: dva pokusaja, svaki ceka do 20 s
        for (int pokusaj = 1; pokusaj <= 2; pokusaj++)
        {
            if (_desktop.FindFirstChild(cf => cf.ByClassName("TProductDetailForm")) == null)
                Mouse.DoubleClick(new Point(r.Left + 300, r.Top + 27)); // prvi red ispod zaglavlja

            var kartica = Retry.WhileNull(
                () => _desktop.FindFirstChild(cf => cf.ByClassName("TProductDetailForm")),
                TimeSpan.FromSeconds(20), TimeSpan.FromMilliseconds(300)).Result;
            if (kartica != null)
            {
                Thread.Sleep(1200);
                return kartica.AsWindow();
            }
            Console.WriteLine($"   [INFO] Kartica se nije otvorila (pokusaj {pokusaj}), probam ponovo...");
        }
        throw new Exception("Kartica artikla se nije otvorila ni posle 2 pokusaja.");
    }

    // ---------- kartica ----------

    // Na tabu Opšte proverava da li je otvoren bas artikal sa tim barkodom.
    public static bool KarticaImaBarkod(Window kartica, string barkod)
    {
        return kartica.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit))
            .Any(e => e.Patterns.Value.IsSupported && e.Patterns.Value.Pattern.Value.Value?.Trim() == barkod);
    }

    public static void IdiNaDetalje(Window kartica)
    {
        var tab = kartica.FindFirstDescendant(cf => cf.ByControlType(ControlType.TabItem).And(cf.ByName("Detalji")))
                  ?? throw new Exception("Nema taba Detalji.");
        tab.Click();
        Thread.Sleep(800);
    }

    // Opis je NAJGORNJI od tri TDBMemo polja na tabu Detalji (Opis, Karakteristike, Specifikacije).
    public static AutomationElement PoljeOpis(Window kartica)
    {
        var memoi = kartica.FindAllDescendants(cf => cf.ByClassName("TDBMemo"))
                           .OrderBy(m => m.BoundingRectangle.Top).ToList();
        if (memoi.Count < 3) throw new Exception($"Ocekivao sam 3 tekstualna polja na Detaljima, nasao {memoi.Count}.");
        return memoi[0];
    }

    public static string Procitaj(AutomationElement polje) =>
        polje.Patterns.Value.Pattern.Value.Value ?? "";

    // Logik je stari (ANSI) Delphi program: nasa slova cuva u srednjoevropskoj tabeli (1250).
    // Kucanje preko tastature prolazi kroz raspored tastature i usput kvari č/ć/đ.
    // Zato tekst ubacujemo DIREKTNO u polje porukom EM_REPLACESEL (kao "nalepi na mesto kursora"),
    // sa bajtovima u tabeli 1250 - bez tastature i bez clipboarda.
    [DllImport("user32.dll", EntryPoint = "SendMessageA")]
    static extern IntPtr SendMessageA(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    const uint EM_REPLACESEL = 0x00C2;
    const uint EM_SETSEL = 0x00B1;
    static void UbaciNaKursor(AutomationElement polje, string tekst)
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        byte[] bajtovi = System.Text.Encoding.GetEncoding(1250).GetBytes(tekst + "\0");
        IntPtr mem = Marshal.AllocHGlobal(bajtovi.Length);
        try
        {
            Marshal.Copy(bajtovi, 0, mem, bajtovi.Length);
            IntPtr hwnd = polje.Properties.NativeWindowHandle.Value;
            SendMessageA(hwnd, EM_REPLACESEL, (IntPtr)1, mem);
        }
        finally { Marshal.FreeHGlobal(mem); }
    }

    public static void DodajNaKraj(AutomationElement polje, string dodatak)
    {
        polje.Click();
        Thread.Sleep(300);
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.END);   // kursor na kraj teksta
        Thread.Sleep(200);
        UbaciNaKursor(polje, dodatak);
        Thread.Sleep(500);
    }

    // Za "vrati": oznaci SVE u polju (Ctrl+Home, Ctrl+Shift+End), obrisi i otkucaj original.
    public static void ZameniSve(AutomationElement polje, string tekst)
    {
        polje.Click();
        Thread.Sleep(300);
        // oznaci CEO tekst porukom (ne tastaturom - Ctrl+Shift+End nije pouzdano oznacavao)
        SendMessageA(polje.Properties.NativeWindowHandle.Value, EM_SETSEL, IntPtr.Zero, (IntPtr)(-1));
        Thread.Sleep(200);
        UbaciNaKursor(polje, tekst);   // zameni oznaceno originalom
        Thread.Sleep(500);
    }

    public static void Klikni(Window kartica, string ime)
    {
        var b = kartica.FindFirstDescendant(cf => cf.ByControlType(ControlType.Button).And(cf.ByName(ime)))?.AsButton()
                ?? throw new Exception($"Nema dugmeta '{ime}'.");
        b.Invoke();
        Thread.Sleep(1200);
    }
}