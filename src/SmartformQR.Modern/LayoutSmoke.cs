namespace SmartformQR.Modern;

// Synthetic fixture matches the original fields and successful PickFile status.
// This exercises the actual overlay and WinForms layout on Windows without customer files.
internal static class LayoutSmoke
{
    private sealed class Fixture : Form
    {
        private readonly Button _pick = new(), _read = new(), _copy = new(), _save = new(), _export = new(), _cancel = new();
        private readonly Label _file = new(), _status = new();
        private readonly DataGridView _results = new();
        private readonly TextBox _text = new() { Multiline = true };
        private readonly ProgressBar _progress = new();
        internal int Reads;
        internal Fixture()
        {
            var t = new TableLayoutPanel { ColumnCount = 1, RowCount = 11, GrowStyle = TableLayoutPanelGrowStyle.FixedSize, Dock = DockStyle.Fill };
            t.SuspendLayout();
            Control[] controls = { _pick, _read, _copy, _save, _export, _cancel, _file, _status, _results, _text, _progress };
            for (int i=0;i<controls.Length;i++) t.Controls.Add(controls[i],0,i);
            Controls.Add(t);
            t.ResumeLayout(false);
            _results.Columns.Add("page","Halaman");
            _results.Columns.Add("method","Metode");
            _results.Columns.Add("text","Teks QR");
            _status.Text = "Pilih file untuk mulai.";
            _read.Enabled = false;
            _pick.Click += (_,_) => { _file.Text = "synthetic.pdf"; _status.Text = "File siap. Klik Baca QR."; _read.Enabled = true; };
            _read.Click += (_,_) => { Reads++; _status.Text = "Sedang membaca QR"; _results.Rows.Add("1","Langsung","SGVsbG8="); _text.Text = "SGVsbG8="; _status.Text = "1 QR terbaca dari 1 halaman."; };
        }
        internal void SelectSyntheticFile() => _pick.PerformClick();
        internal bool ReadButtonHidden => !_read.Visible && _read.Parent == null;
    }

    internal static void Run()
    {
        using var form = new Fixture();
        ModernUi.Apply(form);
        form.Show();
        Application.DoEvents();
        if (!form.ReadButtonHidden) throw new Exception("Read button still visible");
        if (form.Reads != 0) throw new Exception("Scan started before selection");
        form.SelectSyntheticFile();
        Application.DoEvents();
        if (form.Reads != 1) throw new Exception("Expected exactly one scan on selection");
        form.SelectSyntheticFile();
        Application.DoEvents();
        if (form.Reads != 2) throw new Exception("Expected exactly one scan on reselection");
        foreach (var size in new[] { new System.Drawing.Size(720,520),new System.Drawing.Size(1120,740),new System.Drawing.Size(900,600) })
        {
            form.ClientSize = size; form.PerformLayout(); Application.DoEvents();
        }
        using var decoder = new Base64Dialog("SGVsbG8=");
        decoder.Show(form); decoder.PerformLayout(); Application.DoEvents(); decoder.Close();
        form.Close();
    }
}
