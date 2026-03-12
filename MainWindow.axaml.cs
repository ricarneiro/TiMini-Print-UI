using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AvaloniaEdit;
using System.Diagnostics;
using System.IO;

namespace TiMiniEditor;

public partial class MainWindow : Window
{
    private AppSettings _settings = AppSettings.Load();

    // Documento formatado — texto + estilos por linha
    private readonly FormattedDocument _doc = new();
    // Transformer que aplica estilo visual no AvaloniaEdit
    private readonly LineFormattingTransformer _transformer = new();

    // Cor atual para texto
    private Color _corAtual = Colors.Black;

    // Zoom (escala a fonte do editor — não afeta PDF)
    private double _zoom = 1.0;
    // FonteBase em DIPs = 12pt × (96/72) — mantém proporção com o PDF (que usa pt)
    private const double FonteBase = 16.0;
    private static readonly double[] PassosZoom = { 0.50, 0.75, 1.00, 1.25, 1.50, 1.75, 2.00, 2.50, 3.00 };

    // Log acumulado de saídas do Python
    private readonly System.Text.StringBuilder _logBuffer = new();

    // Evita loop ao atualizar toolbar
    private bool _atualizandoToolbar;

    public MainWindow()
    {
        InitializeComponent();

        // Registra o transformer de formatação no AvaloniaEdit
        Editor.TextArea.TextView.LineTransformers.Add(_transformer);

        // Atualiza toolbar quando o cursor muda de linha
        Editor.TextArea.Caret.PositionChanged += (_, _) => AtualizarToolbarPelaLinha();

        // Sincroniza texto do editor com o FormattedDocument
        Editor.TextChanged += (_, _) => _doc.FullText = Editor.Text;

        // Foca o TextArea interno assim que a janela estiver totalmente renderizada
        Opened += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            Editor.TextArea.Focus(Avalonia.Input.NavigationMethod.Tab);
        }, DispatcherPriority.Background);
    }

    // =========================================================
    // MENU
    // =========================================================

    private void MenuNovo_Click(object? sender, RoutedEventArgs e)
    {
        Editor.Text = "";
        _doc.LineStyles.Clear();
        _transformer.Update(_doc);
        Editor.TextArea.TextView.Redraw();
        TxtStatus.Text = "Novo documento.";
    }

    private void MenuSair_Click(object? sender, RoutedEventArgs e) => Close();

    private async void MenuConfiguracoes_Click(object? sender, RoutedEventArgs e)
    {
        var janela = new SettingsWindow(_settings) { };
        var ok = await janela.ShowDialog<bool>(this);
        if (ok)
        {
            _settings = janela.Settings;
            _settings.Save();
            TxtStatus.Text = "Configurações salvas.";
        }
    }

    private async void MenuSobre_Click(object? sender, RoutedEventArgs e)
    {
        await MostrarMensagem("Sobre",
            "TiMini Editor\nVersão 2.0 (Avalonia)\n\nEditor para impressoras térmicas 58mm.\nPdfSharp 6.2.0 + AvaloniaEdit.");
    }

    private void MenuVerLog_Click(object? sender, RoutedEventArgs e) => AbrirJanelaLog();

    // =========================================================
    // FORMATAÇÃO
    // =========================================================

    private void BtnBold_Click(object? sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        var style = EstiloLinhaAtual();
        style.Bold = BtnBold.IsChecked == true;
        SalvarEstiloLinhaAtual(style);
    }

    private void BtnItalic_Click(object? sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        var style = EstiloLinhaAtual();
        style.Italic = BtnItalic.IsChecked == true;
        SalvarEstiloLinhaAtual(style);
    }

    private void BtnUnderline_Click(object? sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        var style = EstiloLinhaAtual();
        style.Underline = BtnUnderline.IsChecked == true;
        SalvarEstiloLinhaAtual(style);
    }

    private void CmbFontSize_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_atualizandoToolbar || Editor == null) return;
        if (CmbFontSize.SelectedItem is ComboBoxItem item &&
            double.TryParse(item.Content?.ToString(), out double tam))
        {
            var style = EstiloLinhaAtual();
            style.FontSize = tam;
            SalvarEstiloLinhaAtual(style);
        }
    }

    private async void BtnCor_Click(object? sender, RoutedEventArgs e)
    {
        var picker = new ColorPickerWindow(_corAtual);
        var cor = await picker.ShowDialog<Color?>(this);
        if (cor.HasValue)
        {
            _corAtual = cor.Value;
            CorAtualBorder.Background = new SolidColorBrush(_corAtual);
            var style = EstiloLinhaAtual();
            style.HexColor = $"#{_corAtual.R:X2}{_corAtual.G:X2}{_corAtual.B:X2}";
            SalvarEstiloLinhaAtual(style);
        }
    }

    private void BtnAlign_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton btn) return;
        var align = btn.Tag?.ToString() switch
        {
            "Center" => TextAlign.Center,
            "Right"  => TextAlign.Right,
            _        => TextAlign.Left
        };
        BtnAlignLeft.IsChecked   = align == TextAlign.Left;
        BtnAlignCenter.IsChecked = align == TextAlign.Center;
        BtnAlignRight.IsChecked  = align == TextAlign.Right;

        var style = EstiloLinhaAtual();
        style.Alignment = align;
        SalvarEstiloLinhaAtual(style);
    }

    // =========================================================
    // HELPERS DE ESTILO
    // =========================================================

    private int LinhaAtual => Editor?.TextArea.Caret.Line ?? 1;

    private ParagraphStyle EstiloLinhaAtual() =>
        _doc.GetStyleForLine(LinhaAtual).Clone();

    private void SalvarEstiloLinhaAtual(ParagraphStyle style)
    {
        _doc.SetStyleForLine(LinhaAtual, style);
        _transformer.Update(_doc);
        Editor.TextArea.TextView.Redraw();
    }

    private void AtualizarToolbarPelaLinha()
    {
        if (Editor == null) return;
        _atualizandoToolbar = true;
        try
        {
            var style = _doc.GetStyleForLine(LinhaAtual);

            BtnBold.IsChecked      = style.Bold;
            BtnItalic.IsChecked    = style.Italic;
            BtnUnderline.IsChecked = style.Underline;

            BtnAlignLeft.IsChecked   = style.Alignment == TextAlign.Left;
            BtnAlignCenter.IsChecked = style.Alignment == TextAlign.Center;
            BtnAlignRight.IsChecked  = style.Alignment == TextAlign.Right;

            foreach (ComboBoxItem ci in CmbFontSize.Items)
            {
                if (double.TryParse(ci.Content?.ToString(), out double v) &&
                    Math.Abs(v - style.FontSize) < 0.5)
                {
                    CmbFontSize.SelectedItem = ci;
                    break;
                }
            }
        }
        finally { _atualizandoToolbar = false; }
    }

    // =========================================================
    // ZOOM VISUAL
    // =========================================================

    private void BtnZoomMais_Click(object? sender, RoutedEventArgs e)
    {
        var prox = PassosZoom.FirstOrDefault(z => z > _zoom + 0.01);
        _zoom = prox > 0 ? prox : PassosZoom[^1];
        AplicarZoom();
    }

    private void BtnZoomMenos_Click(object? sender, RoutedEventArgs e)
    {
        var ant = PassosZoom.LastOrDefault(z => z < _zoom - 0.01);
        _zoom = ant > 0 ? ant : PassosZoom[0];
        AplicarZoom();
    }

    private void AplicarZoom()
    {
        // Zoom escala a fonte do editor visual — o PDF sempre usa tamanho real
        Editor.FontSize = FonteBase * _zoom;
        TxtZoom.Text = $"{(int)(_zoom * 100)}%";
    }

    // =========================================================
    // GERAR PDF
    // =========================================================

    private async void BtnGerarPdf_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this)!;
        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title           = "Salvar PDF",
            SuggestedFileName = "documento_termica",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("PDF") { Patterns = new[] { "*.pdf" } }
            }
        });
        if (file is null) return;

        var caminho = file.TryGetLocalPath() ?? file.Path.LocalPath;
        GerarPdfEm(caminho);
    }

    private void GerarPdfEm(string caminho)
    {
        try
        {
            TxtStatus.Text = "Gerando PDF...";
            _doc.FullText = Editor.Text;
            new PdfExporter().Export(_doc, caminho);
            TxtStatus.Text = $"PDF salvo: {Path.GetFileName(caminho)}";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Erro ao gerar PDF.";
            _ = MostrarMensagem("Erro ao gerar PDF", ex.Message);
        }
    }

    // =========================================================
    // IMPRIMIR
    // =========================================================

    private async void BtnImprimir_Click(object? sender, RoutedEventArgs e)
    {
        BtnImprimir.IsEnabled = false;
        TxtStatus.Text = "Preparando impressão...";
        try
        {
            var tmpPdf = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ultimo_envio.pdf");
            _doc.FullText = Editor.Text;
            new PdfExporter().Export(_doc, tmpPdf);

            TxtStatus.Text = "Enviando para impressão...";

            var scriptPath = _settings.TiMiniScriptPath;
            if (!Path.IsPathRooted(scriptPath))
                scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, scriptPath);

            var scriptDir  = Path.GetDirectoryName(scriptPath)!;
            var scriptFile = Path.GetFileName(scriptPath);

            var args = scriptFile;
            if (!string.IsNullOrWhiteSpace(_settings.BluetoothName))
                args += $" --bluetooth \"{_settings.BluetoothName}\"";
            args += $" \"{tmpPdf}\"";

            var resultado = await ExecutarPythonAsync(_settings.PythonPath, args, scriptDir);
            AppendLog(DateTime.Now, _settings.PythonPath, args, tmpPdf,
                      resultado.Saida, resultado.Erro, resultado.ExitCode);

            TxtStatus.Text = resultado.ExitCode == 0
                ? "Impressão concluída. (ver Log)"
                : $"Python saiu com código {resultado.ExitCode}. (ver Log)";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Erro ao imprimir.";
            await MostrarMensagem("Erro ao imprimir", ex.Message);
        }
        finally
        {
            BtnImprimir.IsEnabled = true;
        }
    }

    // =========================================================
    // PYTHON
    // =========================================================

    private Task<(int ExitCode, string Saida, string Erro)> ExecutarPythonAsync(
        string python, string args, string workingDir)
    {
        return Task.Run(() =>
        {
            var psi = new ProcessStartInfo
            {
                FileName               = "cmd.exe",
                Arguments              = $"/c {python} {args}",
                WorkingDirectory       = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            };
            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Não foi possível iniciar o processo Python.");
            var saida = proc.StandardOutput.ReadToEnd();
            var erro  = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            return (proc.ExitCode, saida, erro);
        });
    }

    // =========================================================
    // LOG
    // =========================================================

    private void AppendLog(DateTime quando, string python, string args, string pdfPath,
                           string saida, string erro, int exitCode)
    {
        _logBuffer.AppendLine(new string('─', 60));
        _logBuffer.AppendLine($"[{quando:yyyy-MM-dd HH:mm:ss}]  exit={exitCode}");
        _logBuffer.AppendLine($"pdf: {pdfPath}");
        _logBuffer.AppendLine($"cmd: {python} {args}");
        if (!string.IsNullOrWhiteSpace(saida)) { _logBuffer.AppendLine("── stdout ──"); _logBuffer.AppendLine(saida.TrimEnd()); }
        if (!string.IsNullOrWhiteSpace(erro))  { _logBuffer.AppendLine("── stderr ──"); _logBuffer.AppendLine(erro.TrimEnd());  }
        if (string.IsNullOrWhiteSpace(saida) && string.IsNullOrWhiteSpace(erro))
            _logBuffer.AppendLine("(sem saída)");
        _logBuffer.AppendLine();

        Dispatcher.UIThread.Post(() => BtnVerLog.IsVisible = true);
    }

    private void BtnVerLog_Click(object? sender, RoutedEventArgs e) => AbrirJanelaLog();

    private void AbrirJanelaLog()
    {
        var conteudo = _logBuffer.Length > 0
            ? _logBuffer.ToString()
            : "(nenhum comando executado ainda)";

        var txt = new TextBox
        {
            Text                          = conteudo,
            IsReadOnly                    = true,
            AcceptsReturn                 = true,
            FontFamily                    = new FontFamily("Cascadia Mono,Consolas,Courier New"),
            FontSize                      = 11,
            Margin                        = new Thickness(6, 6, 6, 4),
            [ScrollViewer.HorizontalScrollBarVisibilityProperty] = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            [ScrollViewer.VerticalScrollBarVisibilityProperty]   = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        var btnFechar = new Button { Content = "Fechar",     Width = 90, Height = 28, Margin = new Thickness(0, 0, 8, 6), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var btnLimpar = new Button { Content = "Limpar log", Width = 90, Height = 28, Margin = new Thickness(8, 0, 0, 6), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left  };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Grid.SetRow(txt,       0);
        Grid.SetRow(btnFechar, 1);
        Grid.SetRow(btnLimpar, 1);
        grid.Children.AddRange(new Control[] { txt, btnFechar, btnLimpar });

        var win = new Window
        {
            Title  = "Log de impressão",
            Width  = 560, Height = 420,
            Content = grid,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        btnFechar.Click += (_, _) => win.Close();
        btnLimpar.Click += (_, _) =>
        {
            _logBuffer.Clear();
            txt.Text = "(log limpo)";
            BtnVerLog.IsVisible = false;
        };

        // Rola para o fim ao abrir
        txt.AttachedToVisualTree += (_, _) =>
            Dispatcher.UIThread.Post(() => txt.CaretIndex = txt.Text?.Length ?? 0,
                                     DispatcherPriority.Background);

        win.ShowDialog(this);
    }

    // =========================================================
    // DIÁLOGO DE MENSAGEM SIMPLES
    // =========================================================

    // Clique em qualquer área cinza ao redor do papel também foca o editor
    private void EditorPanel_PointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
        => Editor.TextArea.Focus(Avalonia.Input.NavigationMethod.Pointer);

    private Task MostrarMensagem(string titulo, string mensagem)
    {
        var btn  = new Button { Content = "OK", Width = 80, Height = 28, IsDefault = true,
                                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                                Margin = new Thickness(0, 10, 0, 0) };
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var tb = new TextBlock { Text = mensagem, Margin = new Thickness(16), TextWrapping = TextWrapping.Wrap };
        Grid.SetRow(tb,  0);
        Grid.SetRow(btn, 1);
        grid.Children.AddRange(new Control[] { tb, btn });

        var dlg = new Window
        {
            Title   = titulo,
            Width   = 400, Height = 180,
            Content = grid,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        btn.Click += (_, _) => dlg.Close();
        return dlg.ShowDialog(this);
    }
}
