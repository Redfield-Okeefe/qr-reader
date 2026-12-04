using System;
using System.Linq;
using System.Text;
namespace Aosf.QrReader
{
    public static class Base64Tool
    {
        public static byte[] Decode(string input)
        {
            if(input==null||input.Length>8000000)throw new FormatException("Invalid input size.");
            var s=new string(input.Where(c=>!char.IsWhiteSpace(c)).ToArray()).Replace('-','+').Replace('_','/');
            if(s.Length==0)throw new FormatException("Empty input.");
            if(!s.Contains("=")){if(s.Length%4==1)throw new FormatException("Invalid Base64 length.");s+=new string('=',(4-s.Length%4)%4);}
            return Convert.FromBase64String(s);
        }
        public static string DecodeText(byte[] bytes,int charset)
        {Encoding e=charset==1?new UnicodeEncoding(false,false,true):charset==2?new UnicodeEncoding(true,false,true):charset==3?Encoding.GetEncoding(1252):new UTF8Encoding(false,true);return e.GetString(bytes);}
    }
}
