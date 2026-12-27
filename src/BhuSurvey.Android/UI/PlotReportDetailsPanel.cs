using BhuSurvey.Core.Field;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private void EditPlotReportDetails(PlotReportDetails details,Action<PlotReportDetails> apply)
    {
        var panel=Panel();
        panel.AddView(Text("Optional details for this report only. Blank fields stay blank. Land-record entries do not change the calculated CAD measurements.",12,theme.Muted));
        var mauza=FieldInput(panel,"Mauza / मौजा",details.Mauza);
        var thana=FieldInput(panel,"Thana number / थाना नंबर",details.Thana);
        var raiyat=FieldInput(panel,"Raiyat name / रैयत का नाम",details.Raiyat);
        var father=FieldInput(panel,"Father's name / पिता का नाम",details.Father);
        var number=FieldInput(panel,"Report number / प्रतिवेदन संख्या",details.ReportNumber);
        var khata=FieldInput(panel,"Khata number / खाता संख्या",details.Khata);
        var jamabandi=FieldInput(panel,"Jamabandi number / जमाबंदी संख्या",details.Jamabandi);
        var recorded=FieldInput(panel,"Recorded area (decimal) / खतियानी रकबा (डी.)",details.RecordedArea);
        var north=FieldInput(panel,"North boundary / उत्तर",details.NorthNeighbor);
        var south=FieldInput(panel,"South boundary / दक्षिण",details.SouthNeighbor);
        var east=FieldInput(panel,"East boundary / पूरब",details.EastNeighbor);
        var west=FieldInput(panel,"West boundary / पश्चिम",details.WestNeighbor);
        var surveyor=FieldInput(panel,"Surveyor / अमीन का नाम",details.Surveyor);
        var phone=FieldInput(panel,"Mobile / मोबाइल",details.Phone);
        var address=FieldInput(panel,"Address / पता",details.Address);
        foreach(var input in new[]{mauza,thana,raiyat,father,number,khata,jamabandi,recorded,north,south,east,west,surveyor,phone,address})input.SetSingleLine(true);
        AlertDialog? sheet=null;
        sheet=ShowSheet("Report details","Single-page survey form",panel,FilledButton("Apply to PDF",()=>
        {
            var value=new PlotReportDetails
            {
                Mauza=mauza.Text?.Trim()??"",Thana=thana.Text?.Trim()??"",Raiyat=raiyat.Text?.Trim()??"",Father=father.Text?.Trim()??"",
                ReportNumber=number.Text?.Trim()??"",Khata=khata.Text?.Trim()??"",Jamabandi=jamabandi.Text?.Trim()??"",RecordedArea=recorded.Text?.Trim()??"",
                NorthNeighbor=north.Text?.Trim()??"",SouthNeighbor=south.Text?.Trim()??"",EastNeighbor=east.Text?.Trim()??"",WestNeighbor=west.Text?.Trim()??"",
                Surveyor=surveyor.Text?.Trim()??"",Phone=phone.Text?.Trim()??"",Address=address.Text?.Trim()??""
            };
            sheet?.Dismiss();apply(value);
        }));
    }
}
