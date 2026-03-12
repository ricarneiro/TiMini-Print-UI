using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
// System.Windows.Forms usado com nome completo para evitar conflitos

namespace TiMiniEditor;

/// <summary>
/// Lógica principal da janela do editor TiMini.
/// </summary>
public partial class MainWindow : Window
{
    private AppSettings _settings = AppSettings.Load();

    // Cor atual selecionada para o texto
    private System.Windows.Media.Color _corAtual = Colors.Black;

    // Flag para evitar loop de eventos ao mudar seleção
    private bool _atualizandoToolbar = false;

    // Buffer acumulado de todo output do Python (todos os disparos)
    private readonly System.Text.StringBuilder _logBuffer = new();

    // Fator de zoom visual atual (1.0 = 100%)
    private double _zoom = 1.0;
    // Passos disponíveis de zoom
    private static readonly double[] PassosZoom = { 0.50, 0.75, 1.00, 1.25, 1.50, 1.75, 2.00, 2.50, 3.00 };

    public MainWindow()
    {
        InitializeComponent();
        AtualizarToolbarPelaSelecao();
    }

    // =========================================================
    // ZOOM VISUAL (não afeta PDF nem impressão)
    // =========================================================

    private void BtnZoomMais_Click(object sender, RoutedEventArgs e)
    {
        // Avança para o próximo passo acima do zoom atual
        var proximo = PassosZoom.FirstOrDefault(z => z > _zoom + 0.01);
        if (proximo == 0) proximo = PassosZoom[^1]; // já no máximo
        _zoom = proximo;
        AplicarZoom();
    }

    private void BtnZoomMenos_Click(object sender, RoutedEventArgs e)
    {
        // Recua para o passo abaixo do zoom atual
        var anterior = PassosZoom.LastOrDefault(z => z < _zoom - 0.01);
        if (anterior == 0) anterior = PassosZoom[0]; // já no mínimo
        _zoom = anterior;
        AplicarZoom();
    }

    private void AplicarZoom()
    {
        EditorZoom.ScaleX = _zoom;
        EditorZoom.ScaleY = _zoom;
        TxtZoom.Text = $"{(int)(_zoom * 100)}%";
    }

    // =========================================================
    // MENU
    // =========================================================

    private void MenuNovo_Click(object sender, RoutedEventArgs e)
    {
        // Limpa o documento
        RichEditor.Document.Blocks.Clear();
        RichEditor.Document.Blocks.Add(new Paragraph(new Run("")));
        TxtStatus.Text = "Novo documento.";
    }

    private void MenuSair_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void MenuConfiguracoes_Click(object sender, RoutedEventArgs e)
    {
        var janela = new SettingsWindow(_settings) { Owner = this };
        if (janela.ShowDialog() == true)
        {
            _settings = janela.Settings;
            _settings.Save();
            TxtStatus.Text = "Configurações salvas.";
        }
    }

    private void MenuSobre_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "TiMini Editor\nVersão 1.0\n\nEditor de texto para impressoras térmicas 58mm.\nUsa PdfSharp 6.2.0 para geração de PDF.",
            "Sobre",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    // =========================================================
    // FORMATAÇÃO — Bold / Italic / Underline
    // =========================================================

    private void BtnBold_Click(object sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        RichEditor.Focus();
        // Alterna negrito na seleção atual
        var peso = ObterPesoSelecao();
        var novoFontWeight = (peso == FontWeights.Bold) ? FontWeights.Normal : FontWeights.Bold;
        AplicarPropriedade(TextElement.FontWeightProperty, novoFontWeight);
    }

    private void BtnItalic_Click(object sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        RichEditor.Focus();
        var estilo = ObterEstiloSelecao();
        var novoEstilo = (estilo == FontStyles.Italic) ? FontStyles.Normal : FontStyles.Italic;
        AplicarPropriedade(TextElement.FontStyleProperty, novoEstilo);
    }

    private void BtnUnderline_Click(object sender, RoutedEventArgs e)
    {
        if (_atualizandoToolbar) return;
        RichEditor.Focus();
        // Verifica se já há sublinhado
        var decoracao = RichEditor.Selection.GetPropertyValue(Inline.TextDecorationsProperty);
        bool temSublinhado = decoracao is TextDecorationCollection col && col.Count > 0;
        if (temSublinhado)
            RichEditor.Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, null);
        else
            RichEditor.Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, TextDecorations.Underline);
    }

    // =========================================================
    // FORMATAÇÃO — Tamanho de fonte
    // =========================================================

    private void CmbFontSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_atualizandoToolbar || RichEditor == null) return;
        if (CmbFontSize.SelectedItem is ComboBoxItem item &&
            double.TryParse(item.Content?.ToString(), out double tamanho))
        {
            RichEditor.Focus();
            AplicarPropriedade(TextElement.FontSizeProperty, tamanho);
        }
    }

    // =========================================================
    // FORMATAÇÃO — Cor do texto
    // =========================================================

    private void BtnCor_Click(object sender, RoutedEventArgs e)
    {
        // Usa o ColorDialog do Windows Forms (nome completo para evitar conflito)
        using var dialog = new System.Windows.Forms.ColorDialog();
        dialog.Color = System.Drawing.Color.FromArgb(_corAtual.A, _corAtual.R, _corAtual.G, _corAtual.B);
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            var c = dialog.Color;
            _corAtual = System.Windows.Media.Color.FromArgb(c.A, c.R, c.G, c.B);
            RectCorAtual.Fill = new SolidColorBrush(_corAtual);
            RichEditor.Focus();
            AplicarPropriedade(TextElement.ForegroundProperty, new SolidColorBrush(_corAtual));
        }
    }

    // =========================================================
    // FORMATAÇÃO — Alinhamento
    // =========================================================

    private void BtnAlign_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Primitives.ToggleButton btn) return;
        var alinhamento = btn.Tag?.ToString() switch
        {
            "Center" => TextAlignment.Center,
            "Right"  => TextAlignment.Right,
            _        => TextAlignment.Left
        };

        // Desmarca todos e marca apenas o clicado
        BtnAlignLeft.IsChecked   = (alinhamento == TextAlignment.Left);
        BtnAlignCenter.IsChecked = (alinhamento == TextAlignment.Center);
        BtnAlignRight.IsChecked  = (alinhamento == TextAlignment.Right);

        // Aplica alinhamento nos parágrafos da seleção
        var start = RichEditor.Selection.Start;
        var end   = RichEditor.Selection.End;
        var bloco = start.Paragraph;
        while (bloco != null)
        {
            bloco.TextAlignment = alinhamento;
            if (bloco.ContentEnd.CompareTo(end) >= 0) break;
            bloco = bloco.NextBlock as Paragraph;
        }
        RichEditor.Focus();
    }

    // =========================================================
    // SELEÇÃO MUDOU — atualiza toolbar
    // =========================================================

    private void RichEditor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        AtualizarToolbarPelaSelecao();
    }

    private void AtualizarToolbarPelaSelecao()
    {
        if (RichEditor == null) return;
        _atualizandoToolbar = true;
        try
        {
            // Bold
            var peso = ObterPesoSelecao();
            BtnBold.IsChecked = (peso == FontWeights.Bold);

            // Italic
            var estilo = ObterEstiloSelecao();
            BtnItalic.IsChecked = (estilo == FontStyles.Italic);

            // Underline
            var dec = RichEditor.Selection.GetPropertyValue(Inline.TextDecorationsProperty);
            BtnUnderline.IsChecked = dec is TextDecorationCollection col && col.Count > 0;

            // Tamanho de fonte
            var tamObj = RichEditor.Selection.GetPropertyValue(TextElement.FontSizeProperty);
            if (tamObj is double tam)
            {
                foreach (ComboBoxItem ci in CmbFontSize.Items)
                {
                    if (double.TryParse(ci.Content?.ToString(), out double v) && Math.Abs(v - tam) < 0.5)
                    {
                        CmbFontSize.SelectedItem = ci;
                        break;
                    }
                }
            }

            // Alinhamento (do parágrafo atual)
            var paraAtual = RichEditor.Selection.Start.Paragraph;
            if (paraAtual != null)
            {
                BtnAlignLeft.IsChecked   = (paraAtual.TextAlignment == TextAlignment.Left);
                BtnAlignCenter.IsChecked = (paraAtual.TextAlignment == TextAlignment.Center);
                BtnAlignRight.IsChecked  = (paraAtual.TextAlignment == TextAlignment.Right);
            }
        }
        finally
        {
            _atualizandoToolbar = false;
        }
    }

    // =========================================================
    // HELPERS de formatação
    // =========================================================

    private FontWeight ObterPesoSelecao()
    {
        var v = RichEditor.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        return v is FontWeight fw ? fw : FontWeights.Normal;
    }

    private System.Windows.FontStyle ObterEstiloSelecao()
    {
        var v = RichEditor.Selection.GetPropertyValue(TextElement.FontStyleProperty);
        return v is System.Windows.FontStyle fs ? fs : FontStyles.Normal;
    }

    private void AplicarPropriedade(DependencyProperty prop, object valor)
    {
        if (RichEditor.Selection.IsEmpty)
        {
            // Aplica ao parágrafo inteiro se não há seleção
            RichEditor.Selection.ApplyPropertyValue(prop, valor);
        }
        else
        {
            RichEditor.Selection.ApplyPropertyValue(prop, valor);
        }
    }

    // =========================================================
    // GERAR PDF (com SaveFileDialog)
    // =========================================================

    private void BtnGerarPdf_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "PDF Files (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = "documento_termica"
        };
        if (dlg.ShowDialog() == true)
        {
            GerarPdfEm(dlg.FileName);
        }
    }

    private void GerarPdfEm(string caminho)
    {
        try
        {
            TxtStatus.Text = "Gerando PDF...";
            var exporter = new PdfExporter();
            exporter.Export(RichEditor.Document, caminho);
            TxtStatus.Text = $"PDF salvo: {Path.GetFileName(caminho)}";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Erro ao gerar PDF.";
            MessageBox.Show($"Erro ao gerar PDF:\n{ex.Message}", "Erro",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // =========================================================
    // IMPRIMIR — gera PDF temp e chama Python
    // =========================================================

    private async void BtnImprimir_Click(object sender, RoutedEventArgs e)
    {
        BtnImprimir.IsEnabled = false;
        TxtStatus.Text = "Preparando impressão...";

        try
        {
            // Cria PDF temporário
            // PDF fixo na pasta do exe — sobrescreve a cada impressão, fácil de inspecionar
            var tmpPdf = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ultimo_envio.pdf");
            var exporter = new PdfExporter();
            exporter.Export(RichEditor.Document, tmpPdf);

            TxtStatus.Text = "Enviando para impressão...";

            // Monta argumentos
            var scriptPath = _settings.TiMiniScriptPath;
            if (!Path.IsPathRooted(scriptPath))
                scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, scriptPath);

            // Roda como: python3 timiniprint.py [flags opcionais] arquivo.pdf
            // PDF é argumento posicional — sem --pdf (ambíguo com --pdf-pages/--pdf-page-gap)
            // WorkingDirectory = pasta do script, igual ao uso manual no terminal
            var scriptDir  = Path.GetDirectoryName(scriptPath)!;
            var scriptFile = Path.GetFileName(scriptPath);

            var args = scriptFile;
            // --bluetooth só é passado se o campo estiver preenchido nas configurações
            if (!string.IsNullOrWhiteSpace(_settings.BluetoothName))
                args += $" --bluetooth \"{_settings.BluetoothName}\"";
            // PDF sempre por último, como argumento posicional [path]
            args += $" {tmpPdf}";

            var resultado = await ExecutarPythonAsync(_settings.PythonPath, args, scriptDir);

            // PDF mantido intencionalmente — sobrescreve na próxima impressão
            // Sempre acumula no log, independente de sucesso ou falha
            AppendLog(DateTime.Now, _settings.PythonPath, args, tmpPdf, resultado.Saida, resultado.Erro, resultado.ExitCode);

            if (resultado.ExitCode == 0 && string.IsNullOrWhiteSpace(resultado.Erro))
                TxtStatus.Text = "Impressão concluída. (ver Log)";
            else
                TxtStatus.Text = resultado.ExitCode != 0
                    ? $"Python saiu com código {resultado.ExitCode}. (ver Log)"
                    : "Impressão concluída com avisos. (ver Log)";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Erro ao imprimir.";
            MessageBox.Show($"Erro ao imprimir:\n{ex.Message}", "Erro",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnImprimir.IsEnabled = true;
        }
    }

    // =========================================================
    // HELPER: executa Python de forma assíncrona
    // =========================================================

    private Task<(int ExitCode, string Saida, string Erro)> ExecutarPythonAsync(
        string python, string args, string workingDir)
    {
        return Task.Run(() =>
        {
            // Roda via cmd /c para herdar o PATH do sistema (igual ao terminal)
            // Comando final: cmd /c python3 timiniprint.py [--bluetooth X] arquivo.pdf
            var cmdCompleto = $"{python} {args}";
            var psi = new ProcessStartInfo
            {
                FileName               = "cmd.exe",
                Arguments              = $"/c {cmdCompleto}",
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
    // HELPERS de log
    // =========================================================

    /// <summary>Acumula uma entrada de log e exibe o botão "Ver Log".</summary>
    private void AppendLog(DateTime quando, string python, string args, string pdfPath,
                           string saida, string erro, int exitCode)
    {
        _logBuffer.AppendLine(new string('─', 60));
        _logBuffer.AppendLine($"[{quando:yyyy-MM-dd HH:mm:ss}]  exit={exitCode}");
        _logBuffer.AppendLine($"pdf: {pdfPath}");
        _logBuffer.AppendLine($"cmd: {python} {args}");

        if (!string.IsNullOrWhiteSpace(saida))
        {
            _logBuffer.AppendLine("── stdout ──");
            _logBuffer.AppendLine(saida.TrimEnd());
        }
        if (!string.IsNullOrWhiteSpace(erro))
        {
            _logBuffer.AppendLine("── stderr ──");
            _logBuffer.AppendLine(erro.TrimEnd());
        }
        if (string.IsNullOrWhiteSpace(saida) && string.IsNullOrWhiteSpace(erro))
            _logBuffer.AppendLine("(sem saída)");

        _logBuffer.AppendLine();

        // Torna o botão visível na barra
        BtnVerLog.Visibility = Visibility.Visible;
    }

    /// <summary>Abre o modal de log com todo o histórico acumulado.</summary>
    private void AbrirJanelaLog()
    {
        var conteudo = _logBuffer.Length > 0
            ? _logBuffer.ToString()
            : "(nenhum comando executado ainda)";

        var win = new Window
        {
            Title  = "Log de impressão",
            Width  = 560,
            Height = 420,
            Owner  = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var txt = new System.Windows.Controls.TextBox
        {
            Text                          = conteudo,
            IsReadOnly                    = true,
            AcceptsReturn                 = true,
            VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily                    = new System.Windows.Media.FontFamily("Consolas"),
            FontSize                      = 11,
            Margin                        = new Thickness(6, 6, 6, 4)
        };
        // Rola para o final automaticamente
        txt.Loaded += (_, _) => txt.ScrollToEnd();
        Grid.SetRow(txt, 0);

        var btnFechar = new System.Windows.Controls.Button
        {
            Content             = "Fechar",
            Width               = 90,
            Height              = 26,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Margin              = new Thickness(0, 0, 8, 6)
        };
        btnFechar.Click += (_, _) => win.Close();
        Grid.SetRow(btnFechar, 1);

        var btnLimpar = new System.Windows.Controls.Button
        {
            Content             = "Limpar log",
            Width               = 90,
            Height              = 26,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Margin              = new Thickness(8, 0, 0, 6)
        };
        btnLimpar.Click += (_, _) =>
        {
            _logBuffer.Clear();
            txt.Text = "(log limpo)";
            BtnVerLog.Visibility = Visibility.Collapsed;
        };
        Grid.SetRow(btnLimpar, 1);

        grid.Children.Add(txt);
        grid.Children.Add(btnFechar);
        grid.Children.Add(btnLimpar);
        win.Content = grid;
        win.ShowDialog();
    }

    private void BtnVerLog_Click(object sender, RoutedEventArgs e) => AbrirJanelaLog();
    private void MenuVerLog_Click(object sender, RoutedEventArgs e) => AbrirJanelaLog();
}
