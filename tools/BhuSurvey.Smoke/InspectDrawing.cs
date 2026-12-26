using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using System.Text.Json;

internal static class InspectDrawing
{
    public static void Run(string path)
    {
        foreach(bool retain in new[] { false,true })
        {
            var notes=new List<string>();
            using var reader=new DwgReader(path);
            reader.Configuration.KeepUnknownNonGraphicalObjects=retain;
            reader.Configuration.KeepUnknownEntities=true;
            reader.OnNotification+=(_,e)=>notes.Add(e.Message);
            var doc=reader.Read();
            var styles=doc.TextStyles.Select(s=>new {s.Name,s.Handle,s.Filename,s.BigFontFilename,s.Height,s.Width,s.ObliqueAngle,s.TrueType,
                xdata=s.ExtendedData.Select(x=>new {app=x.Key.Name,records=x.Value.Records.Select(r=>new {code=r.Code.ToString(),value=r.RawValue})})});
            var text=new List<object>();
            foreach(var block in doc.BlockRecords)
            foreach(var e in block.Entities)
            {
                if(e is IText t) text.Add(new {block=block.Name,type=e.ObjectName,e.Handle,style=t.Style.Name,raw=t.Value});
                if(e is Insert insert) foreach(var a in insert.Attributes) text.Add(new {block=block.Name,type=a.ObjectName,a.Handle,style=a.Style.Name,raw=a.Value});
                if(e is MultiLeader leader) text.Add(new {block=block.Name,type=e.ObjectName,e.Handle,style=leader.ContextData.TextStyle?.Name,raw=leader.ContextData.TextLabel});
            }
            var dictionaries=new List<object>();
            void Dictionary(CadDictionary d)
            {
                dictionaries.Add(new {d.Name,d.Handle,entries=d.Select(x=>new {key=x.Name,x.Handle,type=x.ObjectName,owner=x.Owner?.Handle}).ToArray()});
                foreach(var entry in d) if(entry is CadDictionary child) Dictionary(child);
            }
            Dictionary(doc.RootDictionary);
            var scene=new BhuSurvey.Parser.SceneBuilder().Build(doc);
            string output=$"artifacts/inspection-retain-{retain}.json";
            File.WriteAllText(output,JsonSerializer.Serialize(new {path,retain,notes,styles,text,dictionaries,geometry=scene.Primitives.Length,layers=scene.Layers.Length},new JsonSerializerOptions {WriteIndented=true}));
            Console.WriteLine($"{output}: {scene.Primitives.Length} geometry, {scene.Layers.Length} layers; {string.Join(" | ",notes)}");
        }
    }
}

