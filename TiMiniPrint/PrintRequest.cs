namespace TiMiniPrint;

public class PrintRequest
{
    public string PdfPath { get; set; }
    public string DeviceName { get; set; }
    public IProgress<string>? Progress { get; set; }

    public List<string> KnownPrefixes { get; set; } = new() { "MX06", "GB02", "GB03" };
    public int TargetWidth { get; set; } = 384;
    public int DevDpi { get; set; } = 200;
    public int Speed { get; set; } = 33;
    public int Energy { get; set; } = 8000;
    public int Blackening { get; set; } = 3;
    public bool Compress { get; set; } = true;
    public bool LsbFirst { get; set; } = true;
    public bool NewFormat { get; set; } = false;
    public int Mtu { get; set; } = 20;
    public int IntervalMs { get; set; } = 0;

    public PrintRequest(string pdfPath, string deviceName, IProgress<string>? Progress = null)
    {
        PdfPath = pdfPath;
        DeviceName = deviceName;
        this.Progress = Progress;
    }
}
