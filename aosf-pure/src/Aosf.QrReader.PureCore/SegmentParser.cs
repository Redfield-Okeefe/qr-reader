using System;
using System.Collections.Generic;
using System.Globalization;
namespace Aosf.QrReader.PureCore
{
    internal static class SegmentParser
    {
        const string Alpha="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";
        sealed class Bits
        {
            readonly byte[] bytes; int offset;
            internal Bits(byte[] data){bytes=data;}
            internal int Remaining {get{return bytes.Length*8-offset;}}
            internal int Take(int count){if(count<0||count>24||count>Remaining)throw new FormatException("Truncated QR segment");int v=0;while(count-->0){v=(v<<1)|((bytes[offset/8]>>(7-offset%8))&1);offset++;}return v;}
        }
        static int CountBits(int mode,int version){int g=version<=9?0:version<=26?1:2;switch(mode){case 1:return 10+2*g;case 2:return 9+2*g;case 4:return g==0?8:16;case 8:case 13:return 8+2*g;default:throw new FormatException("Unsupported QR mode");}}
        static void Digits(List<byte> output,int value,int count){int max=count==3?1000:count==2?100:10;if(value>=max)throw new FormatException("Invalid numeric group");foreach(char c in value.ToString(CultureInfo.InvariantCulture).PadLeft(count,'0'))output.Add((byte)c);}
        internal static byte[] Parse(byte[] data,int version)
        {
            var b=new Bits(data);var output=new List<byte>();bool fnc1=false;
            while(b.Remaining>=4){int mode=b.Take(4);if(mode==0)return output.ToArray();
                if(mode==5){fnc1=true;continue;}if(mode==9){fnc1=true;b.Take(8);continue;}
                if(mode==3){throw new FormatException("Structured append requires explicit assembly; not supported in this phase");}
                if(mode==7){int e=b.Take(8);if((e&128)==0)continue;if((e&192)==128){b.Take(8);continue;}if((e&224)==192){b.Take(16);continue;}throw new FormatException("Invalid ECI");}
                if(mode==13&&b.Take(4)!=1)throw new FormatException("Unsupported Hanzi subset");
                int count=b.Take(CountBits(mode,version));
                switch(mode){
                    case 1:while(count>=3){Digits(output,b.Take(10),3);count-=3;}if(count>0)Digits(output,b.Take(count==2?7:4),count);break;
                    case 2:var segment=new List<char>();while(count>=2){int pair=b.Take(11);if(pair>=45*45)throw new FormatException("Invalid alphanumeric pair");segment.Add(Alpha[pair/45]);segment.Add(Alpha[pair%45]);count-=2;}if(count==1){int c=b.Take(6);if(c>=45)throw new FormatException("Invalid alphanumeric");segment.Add(Alpha[c]);}for(int i=0;i<segment.Count;i++){char c=segment[i];if(fnc1&&c=='%'){if(i+1<segment.Count&&segment[i+1]=='%'){output.Add(37);i++;}else output.Add(29);}else output.Add((byte)c);}break;
                    case 4:for(int i=0;i<count;i++)output.Add((byte)b.Take(8));break;
                    case 8:case 13:for(int i=0;i<count;i++){int v=b.Take(13),x;if(mode==8){x=((v/192)<<8)|(v%192);x+=x<0x1F00?0x8140:0xC140;}else{x=((v/96)<<8)|(v%96);x+=x<0x0A00?0xA1A1:0xA6A1;}output.Add((byte)(x>>8));output.Add((byte)x);}break;
                    default:throw new FormatException("Unsupported segment mode");
                }
            }
            if(b.Remaining>0&&b.Take(b.Remaining)!=0)throw new FormatException("Invalid shortened terminator");return output.ToArray();
        }
    }
}
