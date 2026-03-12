using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using System.IO;

namespace TiMiniEditor;

/// <summary>
/// Resolve fontes do Windows para o PdfSharp 6.x, que no .NET moderno
/// não acessa automaticamente as fontes do sistema operacional.
/// </summary>
public class WindowsFontResolver : IFontResolver
{
    private static readonly string PastaFontes =
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    private static readonly Dictionary<string, string> MapaFontes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "Arial",             "arial.ttf"   },
            { "Arial Bold",        "arialbd.ttf" },
            { "Arial Italic",      "ariali.ttf"  },
            { "Arial Bold Italic", "arialbi.ttf" },
        };

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        string chave = familyName;
        if (isBold && isItalic) chave += " Bold Italic";
        else if (isBold)        chave += " Bold";
        else if (isItalic)      chave += " Italic";

        if (MapaFontes.ContainsKey(chave))   return new FontResolverInfo(chave);
        if (MapaFontes.ContainsKey(familyName)) return new FontResolverInfo(familyName);
        return new FontResolverInfo("Arial");
    }

    public byte[]? GetFont(string faceName)
    {
        if (MapaFontes.TryGetValue(faceName, out var arquivo))
        {
            var caminho = Path.Combine(PastaFontes, arquivo);
            if (File.Exists(caminho)) return File.ReadAllBytes(caminho);
        }
        var arial = Path.Combine(PastaFontes, "arial.ttf");
        return File.Exists(arial) ? File.ReadAllBytes(arial) : null;
    }
}

/// <summary>
/// Exporta um FormattedDocument para PDF de 58mm de largura.
/// Usa PdfSharp 6.2.0. Sem dependência de WPF ou Avalonia.
/// </summary>
public class PdfExporter
{
    private const double PapelMmLargura   = 58.0;
    private const double MargemMm         = 5.0;
    private const double ImprimivelMmLarg = PapelMmLargura - (MargemMm * 2);
    private const double MmParaPt         = 72.0 / 25.4;
    private const double FatorLinhaExtra  = 1.35;

    private readonly double _larguraPagPt = PapelMmLargura   * MmParaPt;
    private readonly double _margemPt     = MargemMm         * MmParaPt;
    private readonly double _imprimivelPt = ImprimivelMmLarg * MmParaPt;

    // ── Tipos internos ────────────────────────────────────────

    private record RunInfo(
        string Texto,
        double FontSize,
        bool   Bold,
        bool   Italic,
        bool   Underline,
        XColor Cor);

    private record ParaInfo(TextAlign Alinhamento);

    // ── Export ────────────────────────────────────────────────

    public void Export(FormattedDocument documento, string caminhoPdf)
    {
        GlobalFontSettings.FontResolver ??= new WindowsFontResolver();

        var paragrafos = ColetarParagrafos(documento);
        double alturaTotal = CalcularAlturaTotal(paragrafos);
        double alturaPagPt = Math.Max(alturaTotal, 80 * MmParaPt);

        using var pdf = new PdfDocument();
        pdf.Info.Title = "TiMini Print";

        var pagina = pdf.AddPage();
        pagina.Width  = new XUnit(_larguraPagPt);
        pagina.Height = new XUnit(alturaPagPt);

        using var gfx = XGraphics.FromPdfPage(pagina);
        double y = _margemPt;

        foreach (var (paraInfo, runs) in paragrafos)
            y = DesenharParagrafo(gfx, paraInfo, runs, y);

        pdf.Save(caminhoPdf);
    }

    // ── Coleta de parágrafos ──────────────────────────────────

    private List<(ParaInfo Para, List<RunInfo> Runs)> ColetarParagrafos(FormattedDocument doc)
    {
        var resultado = new List<(ParaInfo, List<RunInfo>)>();
        foreach (var (text, style) in doc.GetLines())
        {
            var cor  = ParseHexColor(style.HexColor);
            var run  = new RunInfo(text, style.FontSize, style.Bold, style.Italic, style.Underline, cor);
            var para = new ParaInfo(style.Alignment);
            resultado.Add((para, new List<RunInfo> { run }));
        }
        return resultado;
    }

    private static XColor ParseHexColor(string hex)
    {
        try
        {
            hex = hex.TrimStart('#');
            var r = Convert.ToByte(hex[0..2], 16);
            var g = Convert.ToByte(hex[2..4], 16);
            var b = Convert.ToByte(hex[4..6], 16);
            return XColor.FromArgb(255, r, g, b);
        }
        catch { return XColors.Black; }
    }

    // ── Cálculo de altura total ───────────────────────────────

    private double CalcularAlturaTotal(List<(ParaInfo, List<RunInfo> Runs)> paragrafos)
    {
        double total = _margemPt * 2;
        foreach (var (_, runs) in paragrafos)
        {
            double maxSize = runs.Count > 0 ? runs.Max(r => r.FontSize) : 12;
            total += maxSize * FatorLinhaExtra + 2;
        }
        return total;
    }

    // ── Desenho de parágrafo ──────────────────────────────────

    private double DesenharParagrafo(XGraphics gfx, ParaInfo paraInfo, List<RunInfo> runs, double y)
    {
        if (runs.Count == 0 || (runs.Count == 1 && string.IsNullOrEmpty(runs[0].Texto)))
        {
            double emptySize = runs.Count > 0 ? runs[0].FontSize : 12;
            return y + emptySize * FatorLinhaExtra;
        }

        var tokens  = TokenizarRuns(runs);
        var linhas  = QuebrarEmLinhas(tokens, gfx);

        foreach (var linha in linhas)
        {
            double alturaLinha = linha.Max(t => t.Run.FontSize) * FatorLinhaExtra;
            DesenharLinha(gfx, linha, paraInfo.Alinhamento, y, alturaLinha);
            y += alturaLinha;
        }
        return y + 2;
    }

    // ── Tokenização ───────────────────────────────────────────

    private record Token(RunInfo Run, string Texto, bool EhQuebra);

    private List<Token> TokenizarRuns(List<RunInfo> runs)
    {
        var tokens = new List<Token>();
        foreach (var run in runs)
        {
            if (run.Texto == "\n") { tokens.Add(new Token(run, "\n", true)); continue; }
            foreach (var p in SplitMantenendoEspacos(run.Texto))
                tokens.Add(new Token(run, p, p == "\n"));
        }
        return tokens;
    }

    private static List<string> SplitMantenendoEspacos(string texto)
    {
        var lista  = new List<string>();
        var atual  = new System.Text.StringBuilder();
        foreach (char c in texto)
        {
            if (c == ' ' || c == '\t')
            {
                if (atual.Length > 0) { lista.Add(atual.ToString()); atual.Clear(); }
                lista.Add(c.ToString());
            }
            else if (c == '\n')
            {
                if (atual.Length > 0) { lista.Add(atual.ToString()); atual.Clear(); }
                lista.Add("\n");
            }
            else atual.Append(c);
        }
        if (atual.Length > 0) lista.Add(atual.ToString());
        return lista;
    }

    // ── Quebra de linhas ──────────────────────────────────────

    private List<List<Token>> QuebrarEmLinhas(List<Token> tokens, XGraphics gfx)
    {
        var linhas       = new List<List<Token>>();
        var linhaAtual   = new List<Token>();
        double largAtual = 0;

        foreach (var token in tokens)
        {
            if (token.EhQuebra)
            {
                linhas.Add(linhaAtual);
                linhaAtual = new List<Token>();
                largAtual  = 0;
                continue;
            }
            var fonte = CriarXFont(token.Run);
            double w  = gfx.MeasureString(token.Texto, fonte).Width;

            if (largAtual + w > _imprimivelPt && linhaAtual.Count > 0)
            {
                linhas.Add(linhaAtual);
                linhaAtual = new List<Token>();
                largAtual  = 0;
                if (token.Texto.Trim().Length == 0) continue;
            }
            linhaAtual.Add(token);
            largAtual += w;
        }
        if (linhaAtual.Count > 0) linhas.Add(linhaAtual);
        return linhas;
    }

    // ── Desenho de linha ──────────────────────────────────────

    private void DesenharLinha(XGraphics gfx, List<Token> linha,
                               TextAlign alinhamento, double y, double alturaLinha)
    {
        if (linha.Count == 0) return;

        double largTotal = 0;
        var medidas = new List<(Token t, XFont f, double w)>();
        foreach (var token in linha)
        {
            var fonte = CriarXFont(token.Run);
            double w  = gfx.MeasureString(token.Texto, fonte).Width;
            medidas.Add((token, fonte, w));
            largTotal += w;
        }

        double x = alinhamento switch
        {
            TextAlign.Center => _margemPt + (_imprimivelPt - largTotal) / 2.0,
            TextAlign.Right  => _margemPt + _imprimivelPt - largTotal,
            _                => _margemPt
        };
        x = Math.Max(x, _margemPt);

        double baseline = y + alturaLinha * 0.82;

        foreach (var (token, fonte, w) in medidas)
        {
            var brush = new XSolidBrush(token.Run.Cor);
            gfx.DrawString(token.Texto, fonte, brush, new XPoint(x, baseline));
            if (token.Run.Underline)
                gfx.DrawLine(new XPen(token.Run.Cor, 0.5), x, baseline + 1.5, x + w, baseline + 1.5);
            x += w;
        }
    }

    // ── Cria XFont ────────────────────────────────────────────

    private static XFont CriarXFont(RunInfo run)
    {
        var estilo = XFontStyleEx.Regular;
        if (run.Bold && run.Italic) estilo = XFontStyleEx.BoldItalic;
        else if (run.Bold)          estilo = XFontStyleEx.Bold;
        else if (run.Italic)        estilo = XFontStyleEx.Italic;
        return new XFont("Arial", run.FontSize, estilo);
    }
}
