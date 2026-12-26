using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Objects;
using ACadSharp.Tables;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Parser;

public static class DrawingMetadata
{
    public static FontReference Font(TextStyle style)
    {
        string family=""; int flags=(int)style.TrueType;
        foreach(var app in style.ExtendedData)
        if(app.Key.Name.Equals("ACAD",StringComparison.OrdinalIgnoreCase))
        foreach(var r in app.Value.Records)
        {
            if((int)r.Code==1000 && r.RawValue is string name) family=name;
            if((int)r.Code==1071 && r.RawValue is int value) flags=value;
        }
        return new(style.Name,style.Filename??"",family,style.BigFontFilename??"",(flags&0x2000000)!=0,(flags&0x1000000)!=0);
    }
    public static void Capture(CadDocument doc,DrawingScene scene)
    {
        scene.TextStyles=doc.TextStyles.Select(s=>new TextStyleInfo(s.Handle,Font(s),s.Height,s.Width,s.ObliqueAngle,(int)s.MirrorFlag,(int)s.TrueType)).ToArray();
        var annotationStyles=doc.DimensionStyles.Select(s=>new AnnotationStyleInfo(s.Handle,"DIMSTYLE",s.Name,Font(s.Style))).ToList();
        if(doc.MLeaderStyles!=null) annotationStyles.AddRange(doc.MLeaderStyles.Select(s=>new AnnotationStyleInfo(s.Handle,"MLEADERSTYLE",s.Name,Font(s.TextStyle))));
        scene.AnnotationStyles=annotationStyles.ToArray();
        var refs=new List<TextReferenceInfo>();
        void Text(Entity e,IText t,string block)
        {
            refs.Add(new(e.Handle,e.ObjectName,block,t.Style.Name,t.Value,CadTextParser.Parse(t.Value,Font(t.Style),t is MText,t.Height).Select(r=>r.Font).Where(f=>f!=Font(t.Style)).Select(f=>f.DisplayName).Distinct().ToArray()));
            if(e is AttributeBase {MText:not null} a && t==e) Text(a,a.MText,block+"/embedded MTEXT");
        }
        foreach(var b in doc.BlockRecords)
        foreach(var e in b.Entities)
        {
            if(e is IText t) Text(e,t,b.Name);
            if(e is Insert ins) foreach(var a in ins.Attributes) Text(a,a,b.Name);
            if(e is Dimension d) refs.Add(new(e.Handle,e.ObjectName,b.Name,d.Style.Style.Name,d.Text??"",[]));
            if(e is MultiLeader m) refs.Add(new(e.Handle,e.ObjectName,b.Name,(m.ContextData.TextStyle??m.TextStyle??m.Style.TextStyle).Name,m.ContextData.TextLabel??"",[]));
        }
        scene.TextReferences=refs.ToArray();
        var objects=new List<RetainedObjectInfo>(); var entries=new List<DictionaryEntryInfo>(); var seen=new HashSet<ulong>();
        void Dictionary(CadDictionary d)
        {
            if(!seen.Add(d.Handle)) return;
            foreach(var o in d)
            {
                entries.Add(new(d.Handle,d.Name,o.Name,o.Handle,o.ObjectName));
                if(o is UnknownNonGraphicalObject u) objects.Add(new(o.Handle,o.Owner?.Handle,o.ObjectName,u.DxfClass?.CppClassName??"",o.Name,
                    o.ExtendedData.SelectMany(x=>x.Value.Records.Select(r=>$"{x.Key.Name}:{(int)r.Code}:{r.RawValue}")).ToArray()));
                if(o is CadDictionary child) Dictionary(child);
            }
        }
        if(doc.RootDictionary!=null) Dictionary(doc.RootDictionary);
        scene.RetainedObjects=objects.ToArray(); scene.DictionaryEntries=entries.ToArray();
    }
}
