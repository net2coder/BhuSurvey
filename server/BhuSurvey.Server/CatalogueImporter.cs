using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BhuSurvey.Server;

/// <summary>Operator-only CLI; no public catalogue upload endpoint or bundled private drawings.</summary>
public static class CatalogueImporter
{
    public sealed record Input(string Id,string Title,string Description,string Category,string Location,long PricePaise,string? FilePath,string Verification,int? PlanDays=null,long? OfferEndsAt=null,bool Published=false,string[]? IncludedProductIds=null);
    public static async Task Import(string manifest,StoreDb db,StoragePaths paths)
    {
        var entries=JsonSerializer.Deserialize<Input[]>(await File.ReadAllTextAsync(manifest),new JsonSerializerOptions {PropertyNameCaseInsensitive=true})??throw new ArgumentException("Expected a JSON array.");
        foreach(var item in entries) {
            if(!Guid.TryParseExact(item.Id,"N",out _)||string.IsNullOrWhiteSpace(item.Title)||item.Title.Length>200||item.Description.Length>10000||item.Verification.Length>10000||item.PricePaise<0||item.PricePaise>100000000||item.Category is not ("map" or "report" or "bantwara" or "plan")||item.PlanDays is <1 or >3650) throw new ArgumentException("Invalid catalogue entry: "+item.Id);
            if((item.Category=="plan")!=(item.PlanDays!=null)) throw new ArgumentException("Plans require a duration; resources must not have one.");
            if(item.PlanDays!=null) {
                if(item.IncludedProductIds is not {Length:>0 and <=100}) throw new ArgumentException("A plan must grant 1–100 explicitly listed resources.");
                foreach(string id in item.IncludedProductIds) if(!entries.Any(e=>e.Id==id&&e.PlanDays==null)&&!await db.Products.AnyAsync(p=>p.Id==id&&p.PlanDays==null)) throw new ArgumentException("Unknown plan resource: "+id);
            }
            if(await db.Products.AnyAsync(p=>p.Id==item.Id)) throw new ArgumentException("Catalogue IDs are immutable. Publish a new version with a new ID.");
            var p=new Product {Id=item.Id,Title=item.Title,Description=item.Description,Category=item.Category,Location=item.Location,PricePaise=item.PricePaise,Verification=item.Verification,PlanDays=item.PlanDays,OfferEndsAt=item.OfferEndsAt,Published=item.Published,IncludedProductsJson=JsonSerializer.Serialize(item.IncludedProductIds??[])};
            if(item.PlanDays==null) {
                if(string.IsNullOrEmpty(item.FilePath)) throw new ArgumentException("A resource needs a local file path.");
                string source=Path.GetFullPath(item.FilePath,Path.GetDirectoryName(Path.GetFullPath(manifest))!); string ext=Path.GetExtension(source).ToLowerInvariant();
                if(ext is not (".dwg" or ".dxf" or ".html" or ".csv")) throw new ArgumentException("Only DWG, DXF, HTML and CSV resources are accepted.");
                p.Size=new FileInfo(source).Length; if(p.Size<=0||p.Size>512L*1024*1024) throw new ArgumentException("Resource must be between 1 byte and 512 MB.");
                p.FileName=Path.GetFileName(source); p.StorageName=p.Id+ext;
                using(var input=File.OpenRead(source)) p.Sha256=Convert.ToHexString(await SHA256.HashDataAsync(input));
                File.Copy(source,paths.Resource(p.StorageName),false);
            }
            db.Products.Add(p);
        }
        await db.SaveChangesAsync(); Console.WriteLine($"Imported {entries.Length} operator-supplied catalogue records.");
    }
}
