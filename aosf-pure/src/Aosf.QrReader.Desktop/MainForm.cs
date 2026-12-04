using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Aosf.QrReader.Desktop
{
    sealed class MainForm:Form
    {
        static readonly Color Ink=Color.FromArgb(15,23,42),Muted=Color.FromArgb(71,85,105),Canvas=Color.FromArgb(241,245,249),Blue=Color.FromArgb(29,78,216);
        readonly Button open=Button("Pilih File / Open File",true),cancel=Button("Batalkan / Cancel"),copy=Button("Salin / Copy"),save=Button("Simpan Byte / Save Bytes"),report=Button("Ekspor QR PDF / Export QR PDF"),repair=Button("Ekspor Formulir / Export Form",true),to64=Button("Buka Base64 / Open Base64");
        readonly Label file=Label("Belum ada file / No file selected"),status=Label("Siap / Ready"),detail=Label("Pilih hasil QR / Select a QR result");
        readonly ProgressBar progress=new ProgressBar{Height=7,Dock=DockStyle.Top};
        readonly DataGridView grid=new DataGridView{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,Dock=DockStyle.Fill};
        readonly TextBox raw=TextArea(true),payload=TextArea(true),baseInput=TextArea(false),baseOutput=TextArea(true);
        readonly ComboBox charset=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
        readonly CheckBox lines=new CheckBox{Text="Per baris / Per line",AutoSize=true};
        readonly CheckBox live=new CheckBox{Text="Otomatis / Live",AutoSize=true};
        readonly CheckBox aosf=new CheckBox{Text="Koreksi AOSF v19 / AOSF v19 repair",Checked=true,AutoSize=true};
        readonly Label baseStatus=Label("Siap / Ready");
        readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill};
        readonly TabPage readerTab=new TabPage("Pembaca QR / QR Reader"),baseTab=new TabPage("Base64 Decode");
        readonly System.Windows.Forms.Timer debounce=new System.Windows.Forms.Timer{Interval=300};
        FileScanResult result;
        CancellationTokenSource cts;
        byte[] decoded;
        bool busy;
        internal MainForm()
        {
            Text="AOSF QR Reader 1.0.0 | Pembaca QR / QR Reader";Font=new Font("Segoe UI",10);BackColor=Canvas;ForeColor=Ink;
            AutoScaleMode=AutoScaleMode.Dpi;StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(720,520);ClientSize=new Size(1140,780);
            var root=Table(1);root.Padding=new Padding(16);
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowCount=2;
            var header=Table(1);header.AutoSize=true;header.Dock=DockStyle.Top;header.Controls.Add(new Label{Text="AOSF QR Reader",Font=new Font("Segoe UI",23,FontStyle.Bold),AutoSize=true,ForeColor=Ink});header.Controls.Add(Label("Pemrosesan lokal / Offline processing  ·  Pure QR engine"));root.Controls.Add(header,0,0);
            tabs.TabPages.Add(readerTab);tabs.TabPages.Add(baseTab);root.Controls.Add(tabs,0,1);Controls.Add(root);
            BuildReader();BuildBase();
            open.Click+=async (_,__)=>await Choose();cancel.Click+=(_,__)=>{if(cts!=null){cts.Cancel();status.Text="Membatalkan / Cancelling";}};
            grid.SelectionChanged+=(_,__)=>SelectQr();
            copy.Click+=(_,__)=>{var q=Selected();if(q!=null)ClipboardSafe(()=>Clipboard.SetText(q.Payload.Text??""));};
            save.Click+=(_,__)=>{var q=Selected();if(q!=null)SaveBytes(q.Bytes,"qr.bin");};
            to64.Click+=(_,__)=>{var q=Selected();if(q!=null){OpenQrInBase64(q);}};
            report.Click+=async (_,__)=>await Export(false);repair.Click+=async (_,__)=>await Export(true);
            FormClosing+=(_,e)=>{if(busy){e.Cancel=true;if(cts!=null)cts.Cancel();}};
            SetBusy(false);
        }
        static Label Label(string s){return new Label{Text=s,AutoSize=true,ForeColor=Muted,Margin=new Padding(0,5,0,6)};}
        static Button Button(string s,bool primary=false){var b=new Button{Text=s,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(105,36),Padding=new Padding(10,4,10,4),Margin=new Padding(0,0,8,6),FlatStyle=FlatStyle.Flat,BackColor=primary?Blue:Color.White,ForeColor=primary?Color.White:Ink};b.FlatAppearance.BorderColor=primary?Blue:Color.FromArgb(203,213,225);return b;}
        static TextBox TextArea(bool ro){return new TextBox{Multiline=true,ReadOnly=ro,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font("Consolas",10),BackColor=Color.White};}
        static TableLayoutPanel Table(int cols){var t=new TableLayoutPanel{ColumnCount=cols,RowCount=0,GrowStyle=TableLayoutPanelGrowStyle.AddRows,Dock=DockStyle.Fill,Margin=new Padding(0),Padding=new Padding(0)};for(int i=0;i<cols;i++)t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/cols));return t;}
        static FlowLayoutPanel Actions(params Control[] cs){var f=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Margin=new Padding(0),Padding=new Padding(0)};foreach(var c in cs)f.Controls.Add(c);return f;}
        static void Row(TableLayoutPanel t,Control c,SizeType type,float size=0){int i=t.RowCount;t.RowCount=i+1;t.RowStyles.Add(new RowStyle(type,size));t.Controls.Add(c,0,i);}
        static Label Section(string s){var l=Label(s);l.ForeColor=Ink;l.Font=new Font("Segoe UI",11,FontStyle.Bold);return l;}
        static Control ScrollHost(TableLayoutPanel table,int minHeight){var p=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Canvas};table.Dock=DockStyle.None;p.Controls.Add(table);Action resize=()=>{int h=Math.Max(minHeight,p.ClientSize.Height);int w=Math.Max(200,p.ClientSize.Width-(h>p.ClientSize.Height?SystemInformation.VerticalScrollBarWidth:0));if(table.Width!=w||table.Height!=h)table.Size=new Size(w,h);};p.SizeChanged+=(_,__)=>resize();resize();return p;}
        void BuildReader()
        {
            var t=Table(1);t.Padding=new Padding(12);t.BackColor=Canvas;
            Row(t,Section("01  Dokumen / Document"),SizeType.AutoSize);file.AutoEllipsis=true;file.AutoSize=false;file.Dock=DockStyle.Fill;file.Height=28;Row(t,file,SizeType.Absolute,30);
            Row(t,Actions(open,cancel,aosf),SizeType.AutoSize);
            Row(t,Section("02  Hasil Pembacaan / Scan Results"),SizeType.AutoSize);
            grid.BackgroundColor=Color.White;grid.BorderStyle=BorderStyle.FixedSingle;grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(226,232,240);grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;grid.ColumnHeadersHeight=34;grid.RowTemplate.Height=29;
            grid.Columns.Add("page","Halaman / Page");grid.Columns.Add("qr","QR");grid.Columns.Add("method","Metode / Method");grid.Columns.Add("version","Versi / Version");grid.Columns.Add("ecc","ECC");grid.Columns.Add("format","Format");grid.Columns.Add("bytes","Bytes");
            grid.Columns[0].FillWeight=90;grid.Columns[1].FillWeight=45;grid.Columns[2].FillWeight=180;grid.Columns[3].FillWeight=80;grid.Columns[4].FillWeight=45;grid.Columns[5].FillWeight=120;grid.Columns[6].FillWeight=70;
            Row(t,grid,SizeType.Percent,53);
            Row(t,Section("03  Isi QR / QR Payload"),SizeType.AutoSize);Row(t,detail,SizeType.AutoSize);
            var views=new TabControl{Dock=DockStyle.Fill};var decodedTab=new TabPage("Teks / Decoded Text");var rawTab=new TabPage("Byte asli / Raw Bytes");decodedTab.Controls.Add(payload);rawTab.Controls.Add(raw);views.TabPages.Add(decodedTab);views.TabPages.Add(rawTab);Row(t,views,SizeType.Percent,47);
            Row(t,Actions(copy,save,to64,report,repair),SizeType.AutoSize);Row(t,status,SizeType.AutoSize);Row(t,progress,SizeType.Absolute,10);
            readerTab.Controls.Add(ScrollHost(t,610));
        }
        void BuildBase()
        {
            var t=Table(1);t.Padding=new Padding(14);t.BackColor=Canvas;
            Row(t,Section("Dekode Base64 / Base64 Decode"),SizeType.AutoSize);
            charset.Items.AddRange(new object[]{"UTF-8","UTF-16 LE","UTF-16 BE","Windows-1252"});charset.SelectedIndex=0;Row(t,Actions(Label("Encoding / Charset"),charset,lines,live),SizeType.AutoSize);
            Row(t,Label("Input Base64 / Base64 input"),SizeType.AutoSize);Row(t,baseInput,SizeType.Percent,50);
            var decode=Button("Dekode / Decode",true);var paste=Button("Tempel / Paste");var clear=Button("Bersihkan / Clear");var load=Button("Buka TXT / Open TXT");
            Row(t,Actions(decode,paste,clear,load),SizeType.AutoSize);Row(t,Label("Hasil / Decoded result"),SizeType.AutoSize);Row(t,baseOutput,SizeType.Percent,50);
            var cp=Button("Salin / Copy");var sv=Button("Simpan / Save");
            Row(t,Actions(cp,sv),SizeType.AutoSize);Row(t,baseStatus,SizeType.AutoSize);baseTab.Controls.Add(ScrollHost(t,520));
            baseInput.MaxLength=8000000;decode.Click+=(_,__)=>DecodeBase();paste.Click+=(_,__)=>ClipboardSafe(()=>baseInput.Text=Clipboard.GetText());clear.Click+=(_,__)=>{baseInput.Clear();};
            load.Click+=(_,__)=>{using(var d=new OpenFileDialog{Filter="Text|*.txt;*.b64;*.base64|All files|*.*"})if(d.ShowDialog()==DialogResult.OK)try{if(new FileInfo(d.FileName).Length>8000000)throw new IOException();baseInput.Text=File.ReadAllText(d.FileName);}catch(Exception){baseStatus.Text="File gagal dibaca / Cannot read file";}};
            cp.Click+=(_,__)=>ClipboardSafe(()=>Clipboard.SetText(baseOutput.Text));sv.Click+=(_,__)=>{if(decoded!=null)SaveBytes(decoded,"decoded.bin");};
            EventHandler changed=(_,__)=>{decoded=null;baseOutput.Clear();baseStatus.Text="Siap / Ready";debounce.Stop();if(live.Checked)debounce.Start();};baseInput.TextChanged+=changed;charset.SelectedIndexChanged+=changed;lines.CheckedChanged+=changed;live.CheckedChanged+=changed;
            debounce.Tick+=(_,__)=>{debounce.Stop();DecodeBase();};
        }
        void OpenQrInBase64(ScannedQr q)
        {
            // If the QR itself contains Base64 text, decode that string, not Base64 of that string.
            string text=null;
            try{string candidate=new UTF8Encoding(false,true).GetString(q.Bytes);Base64Tool.Decode(candidate);text=candidate;}
            catch(FormatException){}catch(DecoderFallbackException){}
            bool wasBase64=text!=null;
            baseInput.Text=text??Convert.ToBase64String(q.Bytes);
            tabs.SelectedTab=baseTab;DecodeBase();
            if(!wasBase64)baseStatus.Text+=" · Byte QR dikodekan ke Base64 / Raw QR bytes encoded for inspection";
        }
        void DecodeBase()
        {
            debounce.Stop();decoded=null;baseOutput.Clear();
            try{
                if(lines.Checked){
                    var values=baseInput.Text.Split(new[]{"\r\n","\n","\r"},StringSplitOptions.RemoveEmptyEntries).Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>Base64Tool.DecodeText(Base64Tool.Decode(s),charset.SelectedIndex)).ToArray();
                    baseOutput.Text=string.Join(Environment.NewLine,values);decoded=Encoding.UTF8.GetBytes(baseOutput.Text);
                }else{
                    decoded=Base64Tool.Decode(baseInput.Text);
                    try{baseOutput.Text=Base64Tool.DecodeText(decoded,charset.SelectedIndex);}catch(DecoderFallbackException){baseOutput.Text=BitConverter.ToString(decoded);}
                }
                baseStatus.Text="Berhasil / Success · "+decoded.Length+" bytes";
            }catch(FormatException){baseStatus.Text="Base64 tidak valid / Invalid Base64";decoded=null;}catch(DecoderFallbackException){baseStatus.Text="Encoding tidak cocok / Invalid text encoding";decoded=null;}
        }
        ScannedQr Selected(){return grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as ScannedQr;}
        void SelectQr(){
            var q=Selected();if(q==null){detail.Text="Pilih hasil QR / Select a QR result";raw.Clear();payload.Clear();}
            else{detail.Text="Page "+q.PageNumber+" · QR "+q.Index+" · v"+q.Read.Result.Version+" · "+q.Read.Method+" · Corrected: "+q.Read.Result.ErrorsCorrected;payload.Text=q.Payload.Text;raw.Text="HEX:\r\n"+BitConverter.ToString(q.Bytes)+"\r\n\r\nBASE64:\r\n"+Convert.ToBase64String(q.Bytes);}
            copy.Enabled=save.Enabled=to64.Enabled=!busy&&q!=null;
        }
        void SetBusy(bool value){busy=value;open.Enabled=aosf.Enabled=!value;cancel.Enabled=value;report.Enabled=repair.Enabled=!value&&result!=null&&result.Codes.Count>0;SelectQr();}
        void ClipboardSafe(Action a){try{a();}catch(Exception){MessageBox.Show("Clipboard tidak tersedia / Clipboard unavailable");}}
        void SaveBytes(byte[] b,string name){using(var d=new SaveFileDialog{FileName=name,OverwritePrompt=true,Filter="Binary|*.bin|All files|*.*"})if(d.ShowDialog()==DialogResult.OK)try{using(var fs=new FileStream(d.FileName,FileMode.CreateNew))fs.Write(b,0,b.Length);}catch(Exception){MessageBox.Show("Pilih file baru / Choose a new file.");}}
        void UpdateProgress(int p,int n){if(IsDisposed)return;BeginInvoke((Action)(()=>{progress.Maximum=Math.Max(1,n);progress.Value=Math.Min(p,progress.Maximum);status.Text="Memproses / Processing "+p+" / "+n;}));}
        async Task Choose()
        {
            using(var d=new OpenFileDialog{Filter="PDF and images|*.pdf;*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif|All files|*.*"}){if(d.ShowDialog()!=DialogResult.OK)return;string path=d.FileName;bool allow=aosf.Checked;
                result=null;grid.Rows.Clear();file.Text=path;progress.Value=0;status.Text="Membaca / Scanning";cts=new CancellationTokenSource();SetBusy(true);
                try{
                    result=await Task.Run(()=>QrFileReader.ReadFile(path,allow,cts.Token,UpdateProgress));
                    foreach(var q in result.Codes){int i=grid.Rows.Add(q.PageNumber,q.Index,q.Read.Method,q.Read.Result.Version,q.Read.Result.ErrorCorrectionLevel,q.Payload.Format,q.Bytes.Length);grid.Rows[i].Tag=q;if(q.Read.Recovered)grid.Rows[i].Cells[2].Style.ForeColor=Color.DarkGoldenrod;}
                    if(grid.Rows.Count>0){grid.Rows[0].Selected=true;SelectQr();}
                    status.Text=result.Codes.Count+" QR · "+result.Pages.Count+" halaman / pages"+(result.Warnings.Count>0?" · "+string.Join(" | ",result.Warnings):" · Selesai / Completed");
                }catch(OperationCanceledException){status.Text="Dibatalkan / Cancelled";}catch(Exception ex){status.Text="Pembacaan gagal / Scan failed: "+ex.GetType().Name;}
                finally{cts.Dispose();cts=null;SetBusy(false);}
            }
        }
        async Task Export(bool form)
        {
            if(result==null)return;if(form&&MessageBox.Show("PDF statis: form interaktif, teks selektabel dan tanda tangan digital tidak dipertahankan. QR yang tidak terdeteksi tidak dapat diperbaiki.\nStatic PDF: interactive forms, selectable text and signatures are not preserved. Undetected QR codes cannot be repaired.\nLanjutkan / Continue?","Export",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            using(var d=new SaveFileDialog{Filter="PDF|*.pdf",FileName=Path.GetFileNameWithoutExtension(result.FileName)+(form?"-repaired.pdf":"-qr.pdf"),OverwritePrompt=true}){
                if(d.ShowDialog()!=DialogResult.OK)return;string path=d.FileName;var current=result;cts=new CancellationTokenSource();SetBusy(true);status.Text="Mengekspor / Exporting";
                try{await Task.Run(()=>{if(form)DocumentExporter.ExportRepairedPdf(path,current,cts.Token,UpdateProgress);else DocumentExporter.ExportVerifiedQr(path,current,cts.Token);});status.Text="Ekspor selesai / Export completed";}
                catch(OperationCanceledException){status.Text="Dibatalkan / Cancelled";}
                catch(Exception ex){status.Text="Ekspor ditolak / Export refused: "+ex.Message;}
                finally{cts.Dispose();cts=null;SetBusy(false);}
            }
        }
        protected override void Dispose(bool disposing){if(disposing)debounce.Dispose();base.Dispose(disposing);}
    }
}
