using System.Globalization;
using System.Text;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Parser;

/// <summary>Interprets CAD formatting into display runs. RawValue always remains untouched.
/// There is intentionally no legacy Hindi conversion, normalization or character reordering.</summary>
public static class CadTextParser
{
    public static TextRun[] Parse(string raw,FontReference font,bool multiline,double height=1,Action<string>? warning=null)
    {
        var runs=new List<TextRun>(); var stack=new Stack<TextRun>(); var state=new TextRun("",font); var buffer=new StringBuilder();
        void Flush() { if(buffer.Length>0) { runs.Add(state with {Value=buffer.ToString()}); buffer.Clear(); } }
        for(int i=0;i<raw.Length;i++)
        {
            char ch=raw[i];
            if(multiline&&ch=='{') { Flush(); stack.Push(state); continue; }
            if(multiline&&ch=='}') { Flush(); if(stack.Count>0) state=stack.Pop(); continue; }
            if(ch=='%'&&i+2<raw.Length&&raw[i+1]=='%')
            {
                char code=char.ToLowerInvariant(raw[i+2]);
                string? symbol=code switch {'d'=>"°",'p'=>"±",'c'=>"⌀",_=>null};
                if(symbol!=null) { buffer.Append(symbol); i+=2; continue; }
                if(code is 'u' or 'o') { Flush(); state=code=='u'?state with {Underline=!state.Underline}:state with {Overline=!state.Overline}; i+=2; continue; }
            }
            if(ch!='\\'||i+1>=raw.Length) { buffer.Append(ch); continue; }
            char c=raw[i+1];
            if(c=='U'&&i+6<raw.Length&&raw[i+2]=='+'&&ushort.TryParse(raw.AsSpan(i+3,4),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out ushort unicode)) { buffer.Append((char)unicode); i+=6; continue; }
            if(!multiline) { buffer.Append(ch); continue; }
            if(c is '\\' or '{' or '}') { buffer.Append(c); i++; continue; }
            if(c is 'P' or '~') { buffer.Append(c=='P'?'\n':'\u00a0'); i++; continue; }
            if(c is 'L' or 'l' or 'O' or 'o' or 'K' or 'k')
            {
                Flush(); state=c switch {'L'=>state with {Underline=true},'l'=>state with {Underline=false},'O'=>state with {Overline=true},'o'=>state with {Overline=false},'K'=>state with {Strike=true},_=>state with {Strike=false}}; i++; continue;
            }
            int end=raw.IndexOf(';',i+2);
            if(end<0) { buffer.Append(ch); continue; }
            string arg=raw[(i+2)..end]; bool recognized=true; Flush();
            bool Number(out double n) => double.TryParse(arg.TrimEnd('x','X'),NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&double.IsFinite(n);
            switch(c)
            {
                case 'f': case 'F':
                    var parts=arg.Split('|'); var f=new FontReference(font.StyleName,parts[0].Contains('.')?parts[0]:"",parts[0].Contains('.')?"":parts[0]);
                    foreach(string option in parts.Skip(1)) { if(option=="b1") f=f with {Bold=true}; if(option=="i1") f=f with {Italic=true}; }
                    state=state with {Font=f}; break;
                case 'H': if(Number(out var h)&&h>0) state=state with {Height=arg.EndsWith('x')||arg.EndsWith('X')?h:h/height}; else recognized=false; break;
                case 'W': if(Number(out var w)&&w>0) state=state with {Width=w}; else recognized=false; break;
                case 'T': if(Number(out var t)&&t>0) state=state with {Tracking=t}; else recognized=false; break;
                case 'Q': if(Number(out var q)&&Math.Abs(q)<85) state=state with {Oblique=q*Math.PI/180}; else recognized=false; break;
                case 'A': if(int.TryParse(arg,out int a)) state=state with {Alignment=a}; else recognized=false; break;
                case 'c': if(uint.TryParse(arg,out uint rgb)) state=state with {Color=0xff000000u|(rgb&0xffffff)}; else recognized=false; break;
                case 'C':
                    if(short.TryParse(arg,out short index)&&index>=0&&index<=256) { var color=new ACadSharp.Color(index); state=state with {Color=index is 0 or 256?null:0xff000000u|(uint)color.R<<16|(uint)color.G<<8|color.B}; } else recognized=false; break;
                default: recognized=false; break;
            }
            if(!recognized) { buffer.Append(raw.AsSpan(i,end-i+1)); warning?.Invoke($"MTEXT formatting \\{c} is not supported; original content is retained."); }
            i=end;
        }
        Flush(); return runs.ToArray();
    }
}
