using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Aosf.QrReader
{
    // Minimal static PDF 1.4: lossless RGB pages, xref, no PDF library.
    internal sealed class StaticPdfWriter:IDisposable
    {
        readonly Stream stream; readonly List<long> offsets=new List<long>{0};readonly int count;int written;
        internal StaticPdfWriter(Stream target,int count)
        {
            stream=target;this.count=count;Write("%PDF-1.4\n");
            Obj("<< /Type /Catalog /Pages 2 0 R >>");
            var kids=new StringBuilder();for(int i=0;i<count;i++)kids.Append((3+i*3)+" 0 R ");
            Obj("<< /Type /Pages /Count "+count+" /Kids ["+kids+"] >>");
        }
        static string N(double value){return value.ToString("0.######",CultureInfo.InvariantCulture);}
        void Write(string s){var b=Encoding.ASCII.GetBytes(s);stream.Write(b,0,b.Length);}
        void Begin(){offsets.Add(stream.Position);Write((offsets.Count-1)+" 0 obj\n");}
        void Obj(string s){Begin();Write(s+"\nendobj\n");}
        void StreamObj(string dict,byte[] data){Begin();Write("<< "+dict+" /Length "+data.Length+" >>\nstream\n");stream.Write(data,0,data.Length);Write("\nendstream\nendobj\n");}
        static byte[] RGB(Bitmap bitmap,CancellationToken ct)
        {
            using(var converted=new Bitmap(bitmap.Width,bitmap.Height,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(converted)){g.Clear(Color.White);g.DrawImageUnscaled(bitmap,0,0);}
                var d=converted.LockBits(new Rectangle(0,0,converted.Width,converted.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try{
                    using(var mem=new MemoryStream()){
                        mem.WriteByte(0x78);mem.WriteByte(0x9c);uint a=1,b=0;var row=new byte[converted.Width*3];
                        using(var deflate=new DeflateStream(mem,CompressionLevel.Optimal,true)){
                            for(int y=0;y<converted.Height;y++){
                                ct.ThrowIfCancellationRequested();Marshal.Copy(IntPtr.Add(d.Scan0,y*d.Stride),row,0,row.Length);
                                for(int x=0;x<row.Length;x+=3){byte t=row[x];row[x]=row[x+2];row[x+2]=t;}
                                foreach(byte z in row){a=(a+z)%65521;b=(b+a)%65521;}deflate.Write(row,0,row.Length);
                            }
                        }
                        uint adler=(b<<16)|a;for(int k=24;k>=0;k-=8)mem.WriteByte((byte)(adler>>k));return mem.ToArray();
                    }
                }finally{converted.UnlockBits(d);}
            }
        }
        internal void Page(Bitmap bitmap,double width,double height,CancellationToken ct)
        {
            if(written>=count||width<=0||height<=0||width>14400||height>14400)throw new InvalidDataException("Invalid page size.");
            int imageId=4+written*3,contentId=imageId+1;
            Obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+N(width)+" "+N(height)+"] /Resources << /XObject << /Im0 "+imageId+" 0 R >> >> /Contents "+contentId+" 0 R >>");
            StreamObj("/Type /XObject /Subtype /Image /Width "+bitmap.Width+" /Height "+bitmap.Height+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode",RGB(bitmap,ct));
            StreamObj("",Encoding.ASCII.GetBytes("q "+N(width)+" 0 0 "+N(height)+" 0 0 cm /Im0 Do Q\n"));written++;
        }
        internal void Finish()
        {
            if(written!=count)throw new InvalidDataException("Incomplete PDF.");
            long xref=stream.Position;Write("xref\n0 "+offsets.Count+"\n0000000000 65535 f \n");
            for(int i=1;i<offsets.Count;i++)Write(offsets[i].ToString("D10",CultureInfo.InvariantCulture)+" 00000 n \n");
            Write("trailer\n<< /Size "+offsets.Count+" /Root 1 0 R >>\nstartxref\n"+xref+"\n%%EOF\n");
        }
        public void Dispose(){}
    }
}
