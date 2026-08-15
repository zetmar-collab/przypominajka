using System.Drawing.Drawing2D;

namespace Przypominajka;

/// <summary>Paleta i pomocniki wygladu (jasny/ciemny).</summary>
public class Motyw
{
    public Color Tlo { get; init; }
    public Color Panel { get; init; }
    public Color Tekst { get; init; }
    public Color TekstSlaby { get; init; }
    public Color Akcent { get; init; }
    public Color AkcentTekst { get; init; }
    public Color Ramka { get; init; }
    public Color Podswietlenie { get; init; }

    public static readonly Motyw Jasny = new()
    {
        Tlo = Color.FromArgb(248, 250, 252),
        Panel = Color.White,
        Tekst = Color.FromArgb(17, 24, 39),
        TekstSlaby = Color.FromArgb(107, 114, 128),
        Akcent = Color.FromArgb(37, 99, 235),
        AkcentTekst = Color.White,
        Ramka = Color.FromArgb(226, 232, 240),
        Podswietlenie = Color.FromArgb(219, 234, 254),
    };

    public static readonly Motyw Ciemny = new()
    {
        Tlo = Color.FromArgb(17, 24, 39),
        Panel = Color.FromArgb(31, 41, 55),
        Tekst = Color.FromArgb(243, 244, 246),
        TekstSlaby = Color.FromArgb(156, 163, 175),
        Akcent = Color.FromArgb(59, 130, 246),
        AkcentTekst = Color.White,
        Ramka = Color.FromArgb(55, 65, 81),
        Podswietlenie = Color.FromArgb(30, 58, 138),
    };

    public static Motyw Dla(MotywApp m) => m == MotywApp.Ciemny ? Ciemny : Jasny;

    public void Zastosuj(Control root, bool tloPanelu = false)
    {
        root.BackColor = tloPanelu ? Panel : Tlo;
        root.ForeColor = Tekst;
        foreach (Control c in root.Controls) ZastosujDo(c);
    }

    private void ZastosujDo(Control c)
    {
        switch (c)
        {
            case Button b:
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Ramka;
                b.FlatAppearance.BorderSize = 1;
                if (b.Tag as string == "primary")
                {
                    b.BackColor = Akcent;
                    b.ForeColor = AkcentTekst;
                    b.FlatAppearance.BorderColor = Akcent;
                }
                else
                {
                    b.BackColor = Panel;
                    b.ForeColor = Tekst;
                }
                b.Cursor = Cursors.Hand;
                break;
            case TextBox or NumericUpDown or ComboBox or DateTimePicker:
                c.BackColor = Panel;
                c.ForeColor = Tekst;
                break;
            case ListView lv:
                lv.BackColor = Panel;
                lv.ForeColor = Tekst;
                break;
            case Panel p:
                p.BackColor = p.Tag as string == "card" ? Panel : Tlo;
                p.ForeColor = Tekst;
                break;
            case GroupBox g:
                g.ForeColor = Tekst;
                g.BackColor = Tlo;
                break;
            case Label l:
                l.BackColor = Color.Transparent;
                l.ForeColor = l.Tag as string == "muted" ? TekstSlaby : Tekst;
                break;
            case CheckBox or RadioButton:
                c.BackColor = Color.Transparent;
                c.ForeColor = Tekst;
                break;
            default:
                c.ForeColor = Tekst;
                break;
        }

        foreach (Control child in c.Controls) ZastosujDo(child);
    }

    public static GraphicsPath ZaokraglonyProstokat(Rectangle r, int promien)
    {
        var path = new GraphicsPath();
        int d = promien * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
