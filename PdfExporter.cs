using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace TiMiniEditor;

/// <summary>
/// Resolve fontes do Windows para o PdfSharp 6.x, que no .NET moderno
/// não acessa automaticamente as fontes do sistema operacional.
/// </summary>
public class WindowsFontResolver : IFontResolver
{
    private static readonly string PastaFontes =
        Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    // Mapeamento de nome-da-face → arquivo .ttf no Windows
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
        // Monta a chave com estilo
        string chave = familyName;
        if (isBold && isItalic) chave += " Bold Italic";
        else if (isBold)        chave += " Bold";
        else if (isItalic)      chave += " Italic";

        if (MapaFontes.ContainsKey(chave))
            return new FontResolverInfo(chave);

        // Fallback: sem estilo
        if (MapaFontes.ContainsKey(familyName))
            return new FontResolverInfo(familyName);

        // Fallback final: Arial regular
        return new FontResolverInfo("Arial");
    }

    public byte[]? GetFont(string faceName)
    {
        if (MapaFontes.TryGetValue(faceName, out var arquivo))
        {
            var caminho = Path.Combine(PastaFontes, arquivo);
            if (File.Exists(caminho))
                return File.ReadAllBytes(caminho);
        }
        // Último recurso: arial.ttf
        var arial = Path.Combine(PastaFontes, "arial.ttf");
        return File.Exists(arial) ? File.ReadAllBytes(arial) : null;
    }
}

/// <summary>
/// Exporta um FlowDocument WPF para um PDF de 58mm de largura
/// respeitando Bold, Italic, Underline, tamanho de fonte e alinhamento.
/// Usa PdfSharp 6.2.0.
/// </summary>
public class PdfExporter
{
    // Largura do papel térmico: 58mm. Área imprimível = 48mm (5mm margem cada lado).
    private const double PapelMmLargura   = 58.0;
    private const double MargemMm         = 5.0;
    private const double ImprimivelMmLarg = PapelMmLargura - (MargemMm * 2); // 48mm

    // Conversão: 1 ponto PDF = 1/72 polegada; 1mm = 72/25.4 pontos ≈ 2.8346 pt
    private const double MmParaPt = 72.0 / 25.4;

    // Dimensões em pontos PDF
    private readonly double _larguraPagPt  = PapelMmLargura * MmParaPt;
    private readonly double _margemPt      = MargemMm * MmParaPt;
    private readonly double _imprimivelPt  = ImprimivelMmLarg * MmParaPt;

    // Espaçamento entre linhas (fator multiplicador do tamanho da fonte)
    private const double FatorLinhaExtra = 1.25;

    /// <summary>
    /// Exporta o documento para o caminho indicado.
    /// </summary>
    public void Export(FlowDocument documento, string caminhoPdf)
    {
        // Registra o resolver de fontes do Windows uma única vez por processo
        GlobalFontSettings.FontResolver ??= new WindowsFontResolver();

        // Coleta todos os parágrafos do documento
        var paragrafos = ColetarParagrafos(documento);

        // Cria o documento PDF
        using var pdf = new PdfDocument();
        pdf.Info.Title = "TiMini Print";

        // Calcula altura total necessária para definir a página
        double alturaTotal = CalcularAlturaTotal(paragrafos);
        // Mínimo de uma "página" visual
        double alturaPagPt = Math.Max(alturaTotal, 100 * MmParaPt);

        var pagina = pdf.AddPage();
        pagina.Width  = new XUnit(_larguraPagPt);
        pagina.Height = new XUnit(alturaPagPt);

        using var gfx = XGraphics.FromPdfPage(pagina);

        double y = _margemPt;

        foreach (var (paraInfo, runs) in paragrafos)
        {
            y = DesenharParagrafo(gfx, paraInfo, runs, y);
            // Pequeno espaço entre parágrafos
            y += 2;
        }

        pdf.Save(caminhoPdf);
    }

    // =========================================================
    // Coleta de parágrafos e runs do FlowDocument
    // =========================================================

    private record RunInfo(
        string Texto,
        double FontSize,
        bool   Bold,
        bool   Italic,
        bool   Underline,
        XColor Cor
    );

    private record ParaInfo(
        TextAlignment Alinhamento,
        double        EspacoAntesPt  // espaço extra antes do parágrafo
    );

    private List<(ParaInfo Para, List<RunInfo> Runs)> ColetarParagrafos(FlowDocument doc)
    {
        var resultado = new List<(ParaInfo, List<RunInfo>)>();

        foreach (var bloco in doc.Blocks)
        {
            if (bloco is not Paragraph para) continue;

            var paraInfo = new ParaInfo(
                para.TextAlignment,
                para.Margin.Top
            );

            var runs = new List<RunInfo>();
            foreach (var inline in para.Inlines)
                ExtrairRuns(inline, runs, para);

            resultado.Add((paraInfo, runs));
        }

        return resultado;
    }

    /// <summary>Extrai runs recursivamente de Spans aninhados.</summary>
    private void ExtrairRuns(Inline inline, List<RunInfo> runs, Paragraph paraContexto)
    {
        if (inline is Run run)
        {
            runs.Add(CriarRunInfo(run, paraContexto));
        }
        else if (inline is Span span)
        {
            foreach (var filho in span.Inlines)
                ExtrairRuns(filho, runs, paraContexto);
        }
        else if (inline is LineBreak)
        {
            // Quebra de linha dentro do parágrafo — representamos como run vazio especial
            runs.Add(new RunInfo("\n", 12, false, false, false, XColors.Black));
        }
    }

    private RunInfo CriarRunInfo(Run run, Paragraph para)
    {
        // FontSize: Run > Paragraph > default 12
        double fontSize = run.FontSize;
        if (double.IsNaN(fontSize) || fontSize <= 0)
            fontSize = para.FontSize;
        if (double.IsNaN(fontSize) || fontSize <= 0)
            fontSize = 12;

        // Bold
        FontWeight fw = run.FontWeight;
        bool bold = fw == FontWeights.Bold || fw == FontWeights.SemiBold || fw == FontWeights.DemiBold;

        // Italic
        bool italic = run.FontStyle == FontStyles.Italic || run.FontStyle == FontStyles.Oblique;

        // Underline
        bool underline = run.TextDecorations?.Count > 0 &&
                         run.TextDecorations.Contains(TextDecorations.Underline[0]);

        // Cor
        XColor cor = XColors.Black;
        if (run.Foreground is SolidColorBrush scb)
        {
            var c = scb.Color;
            cor = XColor.FromArgb(c.A, c.R, c.G, c.B);
        }

        return new RunInfo(run.Text ?? "", fontSize, bold, italic, underline, cor);
    }

    // =========================================================
    // Cálculo de altura total (pré-renderização)
    // =========================================================

    private double CalcularAlturaTotal(List<(ParaInfo Para, List<RunInfo> Runs)> paragrafos)
    {
        double total = _margemPt * 2;
        foreach (var (_, runs) in paragrafos)
        {
            double maxFontSize = runs.Count > 0
                ? runs.Max(r => r.FontSize)
                : 12;
            total += maxFontSize * FatorLinhaExtra + 2;
        }
        return total;
    }

    // =========================================================
    // Desenho de parágrafo com quebra de linha (word-wrap)
    // =========================================================

    private double DesenharParagrafo(
        XGraphics gfx,
        ParaInfo paraInfo,
        List<RunInfo> runs,
        double y)
    {
        if (runs.Count == 0)
        {
            // Parágrafo vazio — adiciona espaço de linha
            y += 12 * FatorLinhaExtra;
            return y;
        }

        // Para simplificar o word-wrap com múltiplos runs, convertemos
        // para uma lista de "palavras com formatação" e depois montamos linhas.
        var tokens = TokenizarRuns(runs);
        var linhas = QuebrarEmLinhas(tokens, gfx);

        foreach (var linha in linhas)
        {
            double alturaLinha = linha.Max(t => t.Run.FontSize) * FatorLinhaExtra;
            DesenharLinha(gfx, linha, paraInfo.Alinhamento, y, alturaLinha);
            y += alturaLinha;
        }

        return y;
    }

    // =========================================================
    // Tokenização: expande runs em tokens (palavras + espaços)
    // =========================================================

    private record Token(RunInfo Run, string Texto, bool EhQuebra);

    private List<Token> TokenizarRuns(List<RunInfo> runs)
    {
        var tokens = new List<Token>();
        foreach (var run in runs)
        {
            if (run.Texto == "\n")
            {
                tokens.Add(new Token(run, "\n", true));
                continue;
            }
            // Divide em palavras preservando espaços como tokens
            var partes = SplitMantenendoEspacos(run.Texto);
            foreach (var p in partes)
                tokens.Add(new Token(run, p, false));
        }
        return tokens;
    }

    private static List<string> SplitMantenendoEspacos(string texto)
    {
        var lista = new List<string>();
        var atual = new System.Text.StringBuilder();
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
            else
            {
                atual.Append(c);
            }
        }
        if (atual.Length > 0) lista.Add(atual.ToString());
        return lista;
    }

    // =========================================================
    // Quebra de linhas por largura imprimível
    // =========================================================

    private List<List<Token>> QuebrarEmLinhas(List<Token> tokens, XGraphics gfx)
    {
        var linhas    = new List<List<Token>>();
        var linhaAtual = new List<Token>();
        double larguraAtual = 0;

        foreach (var token in tokens)
        {
            // Quebra forçada
            if (token.EhQuebra)
            {
                linhas.Add(linhaAtual);
                linhaAtual = new List<Token>();
                larguraAtual = 0;
                continue;
            }

            var fonte = CriarXFont(token.Run);
            double w  = gfx.MeasureString(token.Texto, fonte).Width;

            if (larguraAtual + w > _imprimivelPt && linhaAtual.Count > 0)
            {
                // Remove espaço final da linha anterior se houver
                linhas.Add(linhaAtual);
                linhaAtual    = new List<Token>();
                larguraAtual  = 0;

                // Pula espaços no início da nova linha
                if (token.Texto.Trim().Length == 0) continue;
            }

            linhaAtual.Add(token);
            larguraAtual += w;
        }

        if (linhaAtual.Count > 0)
            linhas.Add(linhaAtual);

        return linhas;
    }

    // =========================================================
    // Desenho de uma linha já quebrada
    // =========================================================

    private void DesenharLinha(
        XGraphics gfx,
        List<Token> linha,
        TextAlignment alinhamento,
        double y,
        double alturaLinha)
    {
        if (linha.Count == 0) return;

        // Calcula largura total da linha para alinhamento
        double largTotalLinha = 0;
        var medidas = new List<(Token t, XFont f, double w)>();
        foreach (var token in linha)
        {
            var fonte = CriarXFont(token.Run);
            double w  = gfx.MeasureString(token.Texto, fonte).Width;
            medidas.Add((token, fonte, w));
            largTotalLinha += w;
        }

        // Posição X inicial conforme alinhamento
        double xInicio = alinhamento switch
        {
            TextAlignment.Center => _margemPt + (_imprimivelPt - largTotalLinha) / 2.0,
            TextAlignment.Right  => _margemPt + _imprimivelPt - largTotalLinha,
            _                    => _margemPt
        };
        xInicio = Math.Max(xInicio, _margemPt);

        double x = xInicio;
        // Baseline: posiciona o texto na parte inferior da linha
        double baseline = y + alturaLinha * 0.85;

        foreach (var (token, fonte, w) in medidas)
        {
            var brush = new XSolidBrush(token.Run.Cor);
            gfx.DrawString(token.Texto, fonte, brush, new XPoint(x, baseline));

            // Sublinhado manual
            if (token.Run.Underline)
            {
                double uy = baseline + 1.5;
                gfx.DrawLine(new XPen(token.Run.Cor, 0.5), x, uy, x + w, uy);
            }

            x += w;
        }
    }

    // =========================================================
    // Cria XFont a partir de RunInfo
    // =========================================================

    private static XFont CriarXFont(RunInfo run)
    {
        var estilo = XFontStyleEx.Regular;
        if (run.Bold && run.Italic)
            estilo = XFontStyleEx.BoldItalic;
        else if (run.Bold)
            estilo = XFontStyleEx.Bold;
        else if (run.Italic)
            estilo = XFontStyleEx.Italic;

        // PdfSharp 6 usa XFontStyleEx
        return new XFont("Arial", run.FontSize, estilo);
    }
}
