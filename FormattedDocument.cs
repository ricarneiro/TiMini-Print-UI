namespace TiMiniEditor;

/// <summary>
/// Alinhamento de parágrafo — sem dependência de WPF ou Avalonia.
/// </summary>
public enum TextAlign { Left, Center, Right }

/// <summary>
/// Estilo de formatação de uma linha no editor.
/// No modelo simplificado do editor térmico, cada linha tem um único estilo.
/// </summary>
public class ParagraphStyle
{
    public bool Bold      { get; set; }
    public bool Italic    { get; set; }
    public bool Underline { get; set; }
    public double FontSize { get; set; } = 12;
    public string HexColor { get; set; } = "#000000";
    public TextAlign Alignment { get; set; } = TextAlign.Left;

    public ParagraphStyle Clone() => new()
    {
        Bold = Bold, Italic = Italic, Underline = Underline,
        FontSize = FontSize, HexColor = HexColor, Alignment = Alignment
    };
}

/// <summary>
/// Documento formatado: texto completo + estilo por linha (1-based).
/// Substitui FlowDocument do WPF de forma portável (sem dependência de UI).
/// </summary>
public class FormattedDocument
{
    /// <summary>Texto completo do editor (linhas separadas por \n).</summary>
    public string FullText { get; set; } = "";

    /// <summary>Estilos indexados por número de linha (1-based). Linhas sem entrada usam estilo padrão.</summary>
    public Dictionary<int, ParagraphStyle> LineStyles { get; set; } = new();

    public ParagraphStyle GetStyleForLine(int lineNumber)
        => LineStyles.TryGetValue(lineNumber, out var s) ? s : new ParagraphStyle();

    public void SetStyleForLine(int lineNumber, ParagraphStyle style)
        => LineStyles[lineNumber] = style;

    /// <summary>Retorna cada linha com seu estilo (para PDF export, etc.).</summary>
    public IEnumerable<(string Text, ParagraphStyle Style)> GetLines()
    {
        if (string.IsNullOrEmpty(FullText))
        {
            yield return ("", new ParagraphStyle());
            yield break;
        }
        var lines = FullText.Split('\n');
        for (int i = 0; i < lines.Length; i++)
            yield return (lines[i].TrimEnd('\r'), GetStyleForLine(i + 1));
    }
}
