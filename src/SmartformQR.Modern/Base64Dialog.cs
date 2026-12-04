using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace SmartformQR.Modern;

internal sealed class Base64Dialog : Form
{
    private readonly TextBox input = new() { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = true, MaxLength = Base64Codec.MaxInput };
    private readonly TextBox output = new() { Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = true, ReadOnly = true };
    private readonly ComboBox charset = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly CheckBox lines = new() { Text = "Per baris / Per line", AutoSize = true };
    private readonly CheckBox live = new() { Text = "Otomatis / Live", AutoSize = true };
    private readonly Label status = ModernUi.Label("Masukkan Base64 / Enter Base64", 9, false, ModernUi.Muted);
    private readonly Button decode = ModernUi.NewButton("Dekode / Decode", true);
    private readonly Button copy = ModernUi.NewButton("Salin hasil / Copy result");
    private readonly Button save = ModernUi.NewButton("Simpan file / Save file");
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 300 };
    private byte[]? decodedBytes;
    private string? decodedText;
    private const int PreviewLimit = 500_000;

    internal Base64Dialog(string initial)
    {
        Text = "SmartformQR | Base64 Decode";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10);
        BackColor = ModernUi.Canvas;
        ForeColor = ModernUi.Ink;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 520);
        ClientSize = new Size(900, 650);
        var root = ModernUi.Table(1, 6);
        root.Padding = new Padding(20);
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var header = ModernUi.Table(1, 2);
        header.AutoSize = true;
        header.Margin = new Padding(0, 0, 0, 12);
        header.Controls.Add(ModernUi.Label("Base64 Decode", 22, true), 0, 0);
        header.Controls.Add(ModernUi.Label("Dekode lokal / Offline decoding · Base64 & Base64URL", 10, false, ModernUi.Muted), 0, 1);
        root.Controls.Add(header, 0, 0);
        charset.Items.AddRange(new object[] { "UTF-8", "UTF-16 LE", "UTF-16 BE", "Windows-1252", "ISO-8859-1" });
        charset.SelectedIndex = 0;
        var settings = ModernUi.Actions(ModernUi.Label("Encoding / Charset", 9, true), charset, lines, live);
        settings.Margin = new Padding(0, 0, 0, 8);
        charset.Margin = new Padding(0, 0, 14, 6);
        lines.Margin = live.Margin = new Padding(0, 4, 14, 6);
        root.Controls.Add(settings, 0, 1);
        root.Controls.Add(TextCard("Input Base64 / Base64 Input", input), 0, 2);
        var paste = ModernUi.NewButton("Tempel / Paste");
        var clear = ModernUi.NewButton("Bersihkan / Clear");
        var open = ModernUi.NewButton("Buka TXT / Open TXT");
        var actionRow = ModernUi.Actions(decode, paste, clear, open);
        actionRow.Margin = new Padding(0, 0, 0, 7);
        root.Controls.Add(actionRow, 0, 3);
        root.Controls.Add(TextCard("Hasil decode / Decoded Result", output), 0, 4);
        var close = ModernUi.NewButton("Tutup / Close");
        close.DialogResult = DialogResult.Cancel;
        CancelButton = close;
        var bottom = ModernUi.Table(1, 2);
        bottom.AutoSize = true;
        bottom.Controls.Add(ModernUi.Actions(copy, save, close), 0, 0);
        status.MaximumSize = new Size(820, 0);
        bottom.SizeChanged += (_, _) => status.MaximumSize = new Size(Math.Max(100, bottom.ClientSize.Width - 5), 0);
        bottom.Controls.Add(status, 0, 1);
        root.Controls.Add(bottom, 0, 5);
        ModernUi.AttachScrollable(this, root, 590);
        AcceptButton = decode;
        copy.Enabled = save.Enabled = false;
        decode.Click += (_, _) => RunDecode();
        paste.Click += (_, _) => ClipboardAction(() =>
        {
            string text = Clipboard.GetText();
            if (text.Length > Base64Codec.MaxInput) { SetStatus("Input terlalu panjang / Input too large", true); return; }
            input.Text = text;
        });
        clear.Click += (_, _) => { input.Clear(); ResetResult(); SetStatus("Input dibersihkan / Input cleared"); input.Focus(); };
        open.Click += (_, _) => OpenInput();
        copy.Click += (_, _) => ClipboardAction(() => { if (!string.IsNullOrEmpty(decodedText)) { Clipboard.SetText(decodedText); SetStatus("Hasil disalin / Result copied"); } });
        save.Click += (_, _) => SaveBytes();
        input.TextChanged += (_, _) => InputChanged();
        charset.SelectedIndexChanged += (_, _) => InputChanged();
        lines.CheckedChanged += (_, _) => InputChanged();
        live.CheckedChanged += (_, _) => { decode.Enabled = !live.Checked; InputChanged(); };
        timer.Tick += (_, _) => { timer.Stop(); if (live.Checked && input.TextLength > 0) RunDecode(); };
        if (initial.Length <= Base64Codec.MaxInput) input.Text = initial;
        else SetStatus("Teks QR terlalu panjang / QR text too large", true);
        Shown += (_, _) => { ModernUi.FitWorkingArea(this); input.Focus(); };
    }

    private static TableLayoutPanel TextCard(string title, TextBox box)
    {
        var card = ModernUi.Table(1, 2);
        card.BackColor = Color.White;
        card.Padding = new Padding(12);
        card.Margin = new Padding(0, 0, 0, 10);
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(ModernUi.Label(title, 11, true), 0, 0);
        box.Dock = DockStyle.Fill;
        box.Margin = new Padding(0, 7, 0, 0);
        box.Font = new Font("Consolas", 10);
        box.ForeColor = ModernUi.Ink;
        box.BackColor = Color.White;
        box.BorderStyle = BorderStyle.FixedSingle;
        card.Controls.Add(box, 0, 1);
        return card;
    }
    private void InputChanged()
    {
        ResetResult(); timer.Stop();
        SetStatus(input.TextLength == 0 ? "Masukkan Base64 / Enter Base64" : "Siap decode / Ready to decode");
        if (live.Checked && input.TextLength > 0) timer.Start();
    }
    private void ResetResult()
    {
        decodedBytes = null; decodedText = null; output.Clear(); copy.Enabled = save.Enabled = false;
    }
    private void RunDecode()
    {
        timer.Stop(); ResetResult();
        if (string.IsNullOrWhiteSpace(input.Text)) { SetStatus("Masukkan Base64 / Enter Base64", true); return; }
        try
        {
            Encoding encoding = Base64Codec.GetEncoding(charset.SelectedIndex);
            if (lines.Checked)
            {
                var results = new List<string>(); int lineNo = 0;
                foreach (string line in input.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    lineNo++;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try { results.Add(Base64Codec.DecodeText(Base64Codec.Decode(line), encoding)); }
                    catch (Exception ex) when (ex is FormatException or DecoderFallbackException)
                    { throw new FormatException($"Baris / Line {lineNo}: invalid Base64 or text encoding."); }
                }
                decodedText = string.Join(Environment.NewLine, results);
                decodedBytes = Encoding.UTF8.GetBytes(decodedText);
                save.Enabled = true;
                ShowText(decodedText);
                SetStatus($"Berhasil / Success · {results.Count} baris / lines");
                return;
            }
            decodedBytes = Base64Codec.Decode(input.Text);
            save.Enabled = true;
            try
            {
                decodedText = Base64Codec.DecodeText(decodedBytes, encoding);
                ShowText(decodedText);
                SetStatus($"Berhasil / Success · {decodedBytes.Length:N0} bytes");
            }
            catch (DecoderFallbackException)
            {
                output.Text = "Data biner atau encoding tidak cocok. Pilih encoding lain atau simpan byte asli.\r\nBinary data or incompatible charset. Choose another encoding or save the original bytes.";
                SetStatus($"Byte berhasil didekode / Bytes decoded · {decodedBytes.Length:N0} bytes");
            }
        }
        catch (FormatException ex)
        {
            ResetResult(); SetStatus("Base64 tidak valid / Invalid Base64 · " + ex.Message, true);
        }
    }
    private void ShowText(string text)
    {
        output.Text = text.Length > PreviewLimit ? text[..PreviewLimit] + "\r\n… [Pratinjau / Preview truncated]" : text;
        copy.Enabled = text.Length > 0;
    }
    private void SetStatus(string message, bool error = false)
    {
        status.Text = message;
        status.ForeColor = error ? Color.FromArgb(185, 28, 28) : ModernUi.Muted;
    }
    private void ClipboardAction(Action action)
    {
        try { action(); }
        catch (ExternalException) { SetStatus("Clipboard sibuk / Clipboard busy", true); }
    }
    private void OpenInput()
    {
        using var dialog = new OpenFileDialog { Title = "Buka teks Base64 / Open Base64 text", Filter = "Text files|*.txt;*.b64;*.base64|All files|*.*", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (new FileInfo(dialog.FileName).Length > Base64Codec.MaxInput) { SetStatus("File terlalu besar / File too large", true); return; }
            input.Text = File.ReadAllText(dialog.FileName, new UTF8Encoding(false, true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        { SetStatus("File tidak dapat dibaca / Cannot read file", true); }
    }
    private void SaveBytes()
    {
        if (decodedBytes is null) return;
        using var dialog = new SaveFileDialog { Title = "Simpan byte hasil / Save decoded bytes", FileName = "decoded.bin", Filter = "Binary file|*.bin|Text file|*.txt|All files|*.*", OverwritePrompt = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        // Explicit user-selected destination; do not execute decoded content.
        try { File.WriteAllBytes(dialog.FileName, decodedBytes); SetStatus("File tersimpan / File saved"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SetStatus("Gagal menyimpan / Cannot save file", true); }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
