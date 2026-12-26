using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;

internal static class TextFixture
{
    public static void Write()
    {
        var doc=new CadDocument(); var hindi=new TextStyle("Hindi") {Filename="krutidev-010-hindi-font-download.ttf"};
        var english=new TextStyle("English") {Filename="Barlow-Regular.ttf"};
        doc.Entities.Add(new TextEntity("esjk uke") {Style=hindi,Height=8,InsertPoint=new XYZ(10,90,0)});
        doc.Entities.Add(new TextEntity("English 126 / 10 ft 6 in") {Style=english,Height=5,InsertPoint=new XYZ(10,72,0)});
        doc.Entities.Add(new MText(@"English {\fKruti Dev 010|b0|i0;esjk uke}\PEnglish again") {Style=english,Height=5,InsertPoint=new XYZ(10,60,0),RectangleWidth=120,LineSpacing=1.2});
        doc.Entities.Add(new TextEntity("esjk uke") {Style=hindi,Height=5,WidthFactor=.7,ObliqueAngle=.2,Rotation=.2,InsertPoint=new XYZ(10,20,0)});
        var block=new BlockRecord("legacy inner"); block.Entities.Add(new TextEntity("esjk uke") {Style=hindi,Height=5});
        var outer=new BlockRecord("legacy outer"); outer.Entities.Add(new Insert(block) {XScale=.8,YScale=1.1,Rotation=.1});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(10,5,0)});
        doc.Entities.Add(new Line(XYZ.Zero,new XYZ(126,0,0))); doc.Entities.Add(new Line(new XYZ(0,100,0),new XYZ(126,100,0)));
        DxfWriter.Write("artifacts/Text-compatibility.dxf",doc,false);
    }
}
