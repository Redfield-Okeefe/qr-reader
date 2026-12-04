using System.Drawing;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SmartformQR.Modern;

internal static class ModernUi
{
    internal static readonly Color Canvas = Color.FromArgb(241, 245, 249);
    internal static readonly Color Ink = Color.FromArgb(15, 23, 42);
    internal static readonly Color Muted = Color.FromArgb(71, 85, 105);
    internal static readonly Color Accent = Color.FromArgb(29, 78, 216);
    internal static readonly Color Border = Color.FromArgb(203, 213, 225);
    private static readonly string[] StatusOriginal = {
        "Pilih file untuk mulai.", "File siap. Klik Baca QR.", "Teks QR disalin.",
        "Papan klip sedang dipakai aplikasi lain. Coba salin lagi.",
        "Pilih nama lain. File sumber tidak dapat ditimpa.", "File tujuan sudah ada. Pilih nama file baru.",
        "Sedang membatalkan proses", "Sedang mengekspor PDF SmartForm", "Sedang membaca QR",
        "PDF tidak bisa diekspor. Periksa kompatibilitas SmartForm dan izin lokasi tujuan.",
        "File tidak bisa dibaca. Periksa format dan apakah file dapat dibuka.", "Proses dibatalkan.",
        "PDF sumber sudah berubah. Klik Baca QR lagi sebelum mengekspor.", "Sedang menyimpan TXT",
        "TXT tidak bisa disimpan. Periksa izin lokasi tujuan dan pilih nama file baru.",
        "Hasil QR disimpan sebagai TXT.", "Salinan PDF SmartForm tersimpan.", "Belum ada file dipilih"
    };
    private static readonly string[] StatusEnglish = {
        "Select a file to begin.", "File ready. Click Read QR.", "QR text copied.",
        "Clipboard busy. Try copying again.", "Choose another name. The source file cannot be overwritten.",
        "Destination already exists. Choose a new name.", "Cancelling operation", "Exporting SmartForm PDF", "Reading QR",
        "PDF export failed. Check SmartForm compatibility and destination permissions.",
        "Cannot read file. Check its format and accessibility.", "Operation cancelled.",
        "Source PDF changed. Read QR again before exporting.", "Saving TXT",
        "Cannot save TXT. Check permissions and choose a new name.", "QR results saved as TXT.",
        "SmartForm PDF copy saved.", "No file selected"
    };

    internal static void Apply(Form form)
    {
        // Reuse the actual controls (not copies) so original click handlers, async
        // operations, selection, enabled states and cancellation remain attached.
        var pick = Field<Button>(form, "_pick");
        var read = Field<Button>(form, "_read");
        var copy = Field<Button>(form, "_copy");
        var save = Field<Button>(form, "_save");
        var export = Field<Button>(form, "_export");
        var cancel = Field<Button>(form, "_cancel");
        var file = Field<Control>(form, "_file");
        var status = Field<Control>(form, "_status");
        var grid = Field<DataGridView>(form, "_results");
        var raw = Field<TextBoxBase>(form, "_text");
        var progress = Field<ProgressBar>(form, "_progress");
        form.SuspendLayout();
        try
        {
            // Detach original controls before resizing or styling them in a new layout.
            DetachOriginal(form, pick, read, copy, save, export, cancel, file, status, grid, raw, progress);
            form.Text = "SmartformQR 0.3.1 | Pembaca QR / QR Reader";
            form.Font = new Font("Segoe UI", 10f);
            form.BackColor = Canvas;
            form.ForeColor = Ink;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MinimumSize = new Size(720, 520);
            form.ClientSize = new Size(1120, 740);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            var root = Table(1, 5);
            root.Padding = new Padding(22, 18, 22, 18);
            root.BackColor = Canvas;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var header = Table(1, 2);
            header.AutoSize = true;
            header.Margin = new Padding(0, 0, 0, 14);
            header.Controls.Add(Label("SmartformQR", 25, true), 0, 0);
            header.Controls.Add(Label("Pembaca QR / QR Reader  ·  PDF, JPEG, BMP, PNG", 10, false, Muted), 0, 1);
            root.Controls.Add(header, 0, 0);

            StyleButton(pick, "Pilih File / Open File", true);
            read.Visible = false;
            read.TabStop = false;
            StyleButton(copy, "Salin / Copy");
            StyleButton(save, "Simpan TXT / Save TXT");
            StyleButton(export, "Ekspor PDF / Export PDF");
            StyleButton(cancel, "Batalkan / Cancel");
            var tool = NewButton("Base64 Decode", false);
            tool.Click += (_, _) => OpenDecoder(form, "");
            var fromQr = NewButton("Decode QR Base64", true);
            fromQr.Enabled = raw.TextLength > 0;
            fromQr.Click += (_, _) => OpenDecoder(form, raw.Text);
            raw.TextChanged += (_, _) => fromQr.Enabled = raw.TextLength > 0;

            var fileCard = Card(3);
            fileCard.AutoSize = true;
            fileCard.Controls.Add(Label("01  Dokumen / Document", 12, true), 0, 0);
            file.Dock = DockStyle.Fill;
            file.AutoSize = false;
            file.Height = 32;
            file.Margin = new Padding(0, 5, 0, 7);
            file.ForeColor = Muted;
            if (file is Label pathLabel) { pathLabel.AutoEllipsis = true; pathLabel.TextAlign = ContentAlignment.MiddleLeft; }
            BindTranslation(file);
            fileCard.Controls.Add(file, 0, 1);
            fileCard.Controls.Add(Actions(pick, cancel, tool), 0, 2);
            root.Controls.Add(fileCard, 0, 1);

            var results = Card(2);
            results.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            results.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            results.Controls.Add(Label("02  Hasil pembacaan / Scan Results", 12, true), 0, 0);
            grid.Dock = DockStyle.Fill;
            grid.Margin = new Padding(0, 10, 0, 0);
            StyleGrid(grid);
            results.Controls.Add(grid, 0, 1);
            root.Controls.Add(results, 0, 2);

            var details = Card(3);
            details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            details.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            details.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            details.Controls.Add(Label("03  Teks QR asli / Original QR Text", 12, true), 0, 0);
            raw.Dock = DockStyle.Fill;
            raw.Margin = new Padding(0, 10, 0, 10);
            raw.Font = new Font("Consolas", 10);
            raw.BackColor = Color.White;
            raw.ForeColor = Ink;
            raw.BorderStyle = BorderStyle.FixedSingle;
            details.Controls.Add(raw, 0, 1);
            details.Controls.Add(Actions(fromQr, copy, save, export), 0, 2);
            root.Controls.Add(details, 0, 3);

            var footer = Table(1, 3);
            footer.AutoSize = true;
            footer.Margin = new Padding(0);
            footer.Controls.Add(Label("Status / Status", 9, true), 0, 0);
            status.Dock = DockStyle.Fill;
            status.AutoSize = true;
            status.Margin = new Padding(0, 3, 0, 5);
            status.ForeColor = Muted;
            BindAutoScan(form, read, status);
            BindTranslation(status);
            footer.Controls.Add(status, 0, 1);
            progress.Dock = DockStyle.Top;
            progress.Height = 6;
            progress.Margin = new Padding(0);
            footer.Controls.Add(progress, 0, 2);
            footer.SizeChanged += (_, _) => { if (status is Label s) s.MaximumSize = new Size(Math.Max(100, footer.ClientSize.Width - 5), 0); };
            root.Controls.Add(footer, 0, 4);
            // Old layout contains no remaining functional controls after reparenting.
            // Keep it undisposed to avoid side effects in the original application.
            form.Controls.Clear();
            AttachScrollable(form, root, 690);
            form.AcceptButton = null;
            form.Shown += (_, _) => FitWorkingArea(form);
        }
        finally { form.ResumeLayout(true); }
    }

    private static void DetachOriginal(Form form, params Control[] controls)
    {
        var parents = new HashSet<Control>();
        foreach (var control in controls)
            for (Control? p = control.Parent; p != null && p != form; p = p.Parent)
                parents.Add(p);
        foreach (var p in parents)
        {
            p.SuspendLayout();
            if (p is TableLayoutPanel table) table.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
        }
        foreach (var control in controls) control.Parent?.Controls.Remove(control);
        form.Controls.Clear();
        foreach (var p in parents) p.ResumeLayout(false);
    }

    private static void BindAutoScan(Form form, Button read, Control status)
    {
        // Original PickFile sets this exact status only after successful selection.
        // Defer until PickFile returns and has finished enabling its original read button.
        bool queued = false;
        var click = typeof(Button).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMethodException("Button.OnClick");
        status.TextChanged += (_, _) =>
        {
            if (queued || status.Text != "File siap. Klik Baca QR." || !form.IsHandleCreated) return;
            queued = true;
            form.BeginInvoke((Action)(() =>
            {
                queued = false;
                if (form.IsDisposed || !read.Enabled) return;
                // PerformClick ignores hidden/detached controls. Invoke OnClick to retain
                // the original async scan handler, cancellation and export state.
                click.Invoke(read, new object[] { EventArgs.Empty });
            }));
        };
    }

    internal static void AttachScrollable(Form form, TableLayoutPanel root, int minimumContentHeight)
    {
        var host = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Canvas };
        root.Dock = DockStyle.None;
        root.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        host.Controls.Add(root);
        form.Controls.Add(host);
        void ResizeContent()
        {
            int min = (int)Math.Ceiling(minimumContentHeight * form.DeviceDpi / 96.0);
            int h = Math.Max(host.ClientSize.Height, min);
            int w = Math.Max(100, host.ClientSize.Width - (h > host.ClientSize.Height ? SystemInformation.VerticalScrollBarWidth : 0));
            if (root.Size != new Size(w, h)) root.Size = new Size(w, h);
        }
        host.SizeChanged += (_, _) => ResizeContent();
        form.DpiChanged += (_, _) => ResizeContent();
        ResizeContent();
    }

    internal static void FitWorkingArea(Form form)
    {
        Rectangle area = Screen.FromControl(form).WorkingArea;
        int width = Math.Min(form.Width, area.Width);
        int height = Math.Min(form.Height, area.Height);
        form.MinimumSize = new Size(Math.Min(form.MinimumSize.Width, area.Width), Math.Min(form.MinimumSize.Height, area.Height));
        form.Bounds = new Rectangle(area.Left + (area.Width - width) / 2,
            area.Top + (area.Height - height) / 2, width, height);
    }

    private static T Field<T>(Form form, string name) where T : Control =>
        form.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(form) as T
        ?? throw new MissingFieldException(form.GetType().FullName, name);

    private static void OpenDecoder(Form owner, string input)
    {
        using var dialog = new Base64Dialog(input);
        dialog.ShowDialog(owner);
    }

    internal static TableLayoutPanel Table(int columns, int rows)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows,
            Margin = new Padding(0), GrowStyle = TableLayoutPanelGrowStyle.AddRows };
        for (int i = 0; i < columns; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        return t;
    }
    private static TableLayoutPanel Card(int rows)
    {
        var t = Table(1, rows);
        t.BackColor = Color.White;
        t.Padding = new Padding(16, 12, 16, 12);
        t.Margin = new Padding(0, 0, 0, 12);
        return t;
    }
    internal static Label Label(string text, float size = 10, bool bold = false, Color? color = null) => new()
    {
        Text = text, AutoSize = true, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color ?? Ink, Margin = new Padding(0, 0, 0, 4), Anchor = AnchorStyles.Left
    };
    internal static FlowLayoutPanel Actions(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(0), WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight };
        foreach (var c in controls) row.Controls.Add(c);
        return row;
    }
    internal static Button NewButton(string text, bool primary = false)
    {
        var b = new Button(); StyleButton(b, text, primary); return b;
    }
    private static void StyleButton(Button b, string text, bool primary = false)
    {
        b.Text = text; b.AccessibleName = text;
        b.Dock = DockStyle.None;
        b.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        b.AutoSize = true; b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.MinimumSize = new Size(110, 38); b.Padding = new Padding(10, 5, 10, 5);
        b.Margin = new Padding(0, 0, 8, 5);
        b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        b.FlatStyle = FlatStyle.Flat; b.UseVisualStyleBackColor = false;
        b.FlatAppearance.BorderSize = 1;
        void PaintState()
        {
            b.BackColor = !b.Enabled ? Color.FromArgb(226, 232, 240) : primary ? Accent : Color.White;
            b.ForeColor = !b.Enabled ? Muted : primary ? Color.White : Ink;
            b.FlatAppearance.BorderColor = b.Enabled && primary ? Accent : Border;
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
        }
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(30, 64, 175) : Canvas;
        b.EnabledChanged += (_, _) => PaintState(); PaintState();
    }
    private static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(7, 3, 7, 3);
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
        grid.ColumnHeadersHeight = 43;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.BackColor = Color.White;
        grid.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        grid.RowTemplate.Height = 38;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        int method = -1, page = -1;
        foreach (DataGridViewColumn c in grid.Columns)
        {
            switch (c.HeaderText)
            {
                case "Halaman": c.HeaderText = "Halaman / Page"; c.MinimumWidth = 108; c.FillWeight = 19; page = c.Index; break;
                case "Metode": c.HeaderText = "Metode / Method"; c.MinimumWidth = 175; c.FillWeight = 30; method = c.Index; break;
                case "Teks QR": c.HeaderText = "Teks QR / QR Text"; c.MinimumWidth = 180; c.FillWeight = 51; break;
            }
        }
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.Value is null) return;
            string value = e.Value.ToString() ?? "";
            if (e.ColumnIndex == method)
            {
                if (value is "Langsung" or "Direct") { e.Value = "Langsung / Direct"; e.CellStyle.ForeColor = Color.FromArgb(21, 128, 61); e.FormattingApplied = true; }
                else if (value is "Pemulihan" or "Recovered" or "Recovery") { e.Value = "Pemulihan / Recovery"; e.CellStyle.ForeColor = Color.FromArgb(146, 64, 14); e.FormattingApplied = true; }
            }
            else if (e.ColumnIndex == page && value == "Gambar") { e.Value = "Gambar / Image"; e.FormattingApplied = true; }
        };
    }
    private static void BindTranslation(Control control)
    {
        bool updating = false;
        void Update()
        {
            if (updating) return;
            string original = control.Text;
            string translated = Translate(original);
            if (translated == original) return;
            updating = true;
            try { control.Text = translated; } finally { updating = false; }
        }
        control.TextChanged += (_, _) => Update(); Update();
    }
    private static string Translate(string original)
    {
        if (original == "File siap. Klik Baca QR.") return "File siap, memulai pembacaan / File ready, starting scan";
        if (original == "PDF sumber sudah berubah. Klik Baca QR lagi sebelum mengekspor.") return "PDF sumber berubah. Pilih file kembali / Source PDF changed. Select the file again.";
        for (int i = 0; i < StatusOriginal.Length; i++)
        {
            if (original == StatusOriginal[i]) return original + " / " + StatusEnglish[i];
            if (original.StartsWith(StatusOriginal[i], StringComparison.Ordinal) &&
                original[StatusOriginal[i].Length..].All(c => c is '.' or '…'))
                return original + " / " + StatusEnglish[i] + original[StatusOriginal[i].Length..];
        }
        var count = Regex.Match(original, @"^(\d+) QR terbaca dari (\d+) halaman\.?$");
        if (count.Success) return original + $" / {count.Groups[1]} QR code(s) read from {count.Groups[2]} page(s).";
        var imageCount = Regex.Match(original, @"^(\d+) QR terbaca dari gambar\.?$");
        if (imageCount.Success) return original + $" / {imageCount.Groups[1]} QR code(s) read from image.";
        if (original.StartsWith("Tidak ada kode QR yang terbaca pada ", StringComparison.Ordinal))
            return original + " / No QR code detected.";
        if (original.Contains(" QR terbaca dari ", StringComparison.Ordinal)) return original + " / QR scan completed.";
        return original; // Do not translate a path, arbitrary payload, or unknown state.
    }
}
