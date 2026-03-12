using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace TiMiniEditor;

/// <summary>
/// Aplica formatação visual por linha no TextEditor do AvaloniaEdit,
/// lendo os estilos do FormattedDocument.
/// </summary>
public class LineFormattingTransformer : DocumentColorizingTransformer
{
    private FormattedDocument _doc = new();

    /// <summary>Atualiza o documento de referência e força re-renderização.</summary>
    public void Update(FormattedDocument doc) => _doc = doc;

    protected override void ColorizeLine(DocumentLine line)
    {
        var style = _doc.GetStyleForLine(line.LineNumber);

        // Sem formatação não-padrão: sai rápido
        if (!style.Bold && !style.Italic && !style.Underline
            && style.HexColor == "#000000" && Math.Abs(style.FontSize - 12) < 0.1)
            return;

        ChangeLinePart(line.Offset, line.EndOffset, element =>
        {
            // Negrito / Itálico via Typeface
            var tf     = element.TextRunProperties.Typeface;
            var weight = style.Bold   ? FontWeight.Bold   : FontWeight.Normal;
            var fstyle = style.Italic ? FontStyle.Italic  : FontStyle.Normal;
            element.TextRunProperties.SetTypeface(
                new Typeface(tf.FontFamily, fstyle, weight));

            // Cor
            if (style.HexColor != "#000000")
            {
                try
                {
                    var cor = Color.Parse(style.HexColor);
                    element.TextRunProperties.SetForegroundBrush(new SolidColorBrush(cor));
                }
                catch { /* cor inválida: ignora */ }
            }

            // Tamanho de fonte: converte pt → DIPs (96/72) para coincidir com a escala do PDF
            if (Math.Abs(style.FontSize - 12) > 0.1)
                element.TextRunProperties.SetFontRenderingEmSize(style.FontSize * (96.0 / 72.0));

            // Sublinhado
            if (style.Underline)
                element.TextRunProperties.SetTextDecorations(TextDecorations.Underline);
        });
    }
}
