using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
namespace Aosf.QrReader.PureCore
{
    public sealed class QrExportItem
    {
        public int SourcePage {get;private set;}
        public int QrIndex {get;private set;}
        public MatrixResult Result {get;private set;}
        public QrExportItem(int sourcePage,int qrIndex,MatrixResult result){if(sourcePage<1||qrIndex<1)throw new ArgumentOutOfRangeException();if(result==null)throw new ArgumentNullException("result");SourcePage=sourcePage;QrIndex=qrIndex;Result=result;}
    }
    // A static QR-only PDF report, NOT a replacement of the original PDF pages.
    // PDF 1.4: vector rectangles, explicit xref, no external PDF library.
    public static class QrPdfExporter
    {
        static string N(double n){return n.ToString("0.######",CultureInfo.InvariantCulture);}
        static byte[] A(string s){return Encoding.ASCII.GetBytes(s);}
        static void Write(Stream stream,string s){byte[] b=A(s);stream.Write(b,0,b.Length);}
        public static void Export(string path,IList<QrExportItem> items)
        {
            if(items==null||items.Count==0||items.Count>1000)throw new ArgumentException("Select 1 to 1000 verified QR codes");
            // Re-decode every reconstructed symbol and compare raw bytes before writing.
            foreach(var item in items){if(item==null)throw new ArgumentException("Missing QR item");var check=MatrixDecoder.Decode(item.Result.RepairedMatrix);if(check.ErrorsCorrected!=0||!Equal(check.Bytes,item.Result.Bytes))throw new InvalidDataException("QR verification failed");}
            string full=Path.GetFullPath(path);string temp=full+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    var offsets=new List<long>{0};
                    Write(stream,"%PDF-1.4\n");
                    Action<string> obj=(content)=>{offsets.Add(stream.Position);Write(stream,(offsets.Count-1).ToString(CultureInfo.InvariantCulture)+" 0 obj\n"+content+"\nendobj\n");};
                    obj("<< /Type /Catalog /Pages 2 0 R >>");
                    var kids=new StringBuilder();for(int i=0;i<items.Count;i++)kids.Append((4+2*i).ToString(CultureInfo.InvariantCulture)+" 0 R ");
                    obj("<< /Type /Pages /Count "+items.Count.ToString(CultureInfo.InvariantCulture)+" /Kids ["+kids+"] >>");
                    obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
                    for(int i=0;i<items.Count;i++){
                        var item=items[i];int contentId=5+2*i;
                        obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents "+contentId.ToString(CultureInfo.InvariantCulture)+" 0 R >>");
                        var matrix=item.Result.RepairedMatrix;int n=matrix.GetLength(0);double step=480.0/(n+8);double left=(595-480)/2+4*step,top=680-4*step;
                        var c=new StringBuilder("BT /F1 16 Tf 50 785 Td (AOSF - Verified QR export) Tj ET\n");
                        c.Append("BT /F1 11 Tf 50 755 Td (Source page "+item.SourcePage.ToString(CultureInfo.InvariantCulture)+" / QR "+item.QrIndex.ToString(CultureInfo.InvariantCulture)+" / Version "+item.Result.Version.ToString(CultureInfo.InvariantCulture)+" / ECC "+item.Result.ErrorCorrectionLevel+") Tj ET\n0 g\n");
                        // Horizontal runs reduce PDF size; 4-module quiet zone on every side.
                        for(int y=0;y<n;y++)for(int x=0;x<n;){if(!matrix[y,x]){x++;continue;}int start=x;while(x<n&&matrix[y,x])x++;c.Append(N(left+start*step)+" "+N(top-(y+1)*step)+" "+N((x-start)*step)+" "+N(step)+" re f\n");}
                        string content=c.ToString();obj("<< /Length "+A(content).Length.ToString(CultureInfo.InvariantCulture)+" >>\nstream\n"+content+"endstream");
                    }
                    long xref=stream.Position;Write(stream,"xref\n0 "+offsets.Count.ToString(CultureInfo.InvariantCulture)+"\n0000000000 65535 f \n");
                    for(int i=1;i<offsets.Count;i++)Write(stream,offsets[i].ToString("D10",CultureInfo.InvariantCulture)+" 00000 n \n");
                    Write(stream,"trailer\n<< /Size "+offsets.Count.ToString(CultureInfo.InvariantCulture)+" /Root 1 0 R >>\nstartxref\n"+xref.ToString(CultureInfo.InvariantCulture)+"\n%%EOF\n");
                }
                // Refuse overwrite, including source PDF. Move only complete output.
                File.Move(temp,full);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        static bool Equal(byte[] a,byte[] b){if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
    }
}
