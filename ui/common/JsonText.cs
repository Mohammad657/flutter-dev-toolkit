using FlutterAuthGen;

namespace Toolkit
{
    /// <summary>Text that must be JSON, with a note next to it.</summary>
    public class JsonText : Notify
    {
        string text = ""; bool enabled = true;
        public string Text { get => text; set { if (Set(ref text, value ?? "")) Raise(nameof(Check), nameof(Bad), nameof(Good)); } }
        public bool Enabled { get => enabled; set => Set(ref enabled, value); }
        bool Valid { get { try { Analyzer.Parse(text, ""); return true; } catch (InputException) { return false; } } }
        public bool Bad => text.Trim().Length > 0 && !Valid; public bool Good => text.Trim().Length > 0 && Valid;
        public string Check => text.Trim().Length == 0 ? "" : Valid ? Lang.T("JSON صالح") : Lang.T("JSON غير مكتمل");
    }
}
