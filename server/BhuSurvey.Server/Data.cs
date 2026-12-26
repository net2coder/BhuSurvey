using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using BhuSurvey.Contracts;

namespace BhuSurvey.Server;

public sealed class StoreDb(DbContextOptions<StoreDb> options):IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Product> Products=>Set<Product>();
    public DbSet<Purchase> Purchases=>Set<Purchase>();
    public DbSet<Notice> Notices=>Set<Notice>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); b.Entity<Purchase>().HasIndex(o=>new {o.UserId,o.RequestId}).IsUnique();
        b.Entity<Purchase>().HasIndex(o=>o.ProviderId); b.Entity<Notice>().HasIndex(n=>new {n.UserId,n.EventId}).IsUnique();
    }
}
public sealed class Product
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public string Title {get;set;}="";
    public string Description {get;set;}="";
    public string Category {get;set;}="map";
    public string Location {get;set;}="";
    public long PricePaise {get;set;}
    public string Currency {get;set;}="INR";
    public string FileName {get;set;}="";
    public string StorageName {get;set;}="";
    public string Sha256 {get;set;}="";
    public long Size {get;set;}
    public string Verification {get;set;}="";
    public int? PlanDays {get;set;}
    public long? OfferEndsAt {get;set;}
    public bool Published {get;set;}
    public string IncludedProductsJson {get;set;}="[]";
    public string[] IncludedProducts()=>System.Text.Json.JsonSerializer.Deserialize<string[]>(IncludedProductsJson)??[];
    public ProductInfo Info()=>new(Id,Title,Description,Category,Location,PricePaise,Currency,FileName,Size,Sha256,Verification,PlanDays,OfferEndsAt,IncludedProducts());
}
public sealed class Purchase
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public string UserId {get;set;}="";
    public string RequestId {get;set;}="";
    public string ProductId {get;set;}="";
    public string Title {get;set;}="";
    public long AmountPaise {get;set;}
    public string Currency {get;set;}="INR";
    public string Status {get;set;}="Pending";
    public string? ProviderId {get;set;}
    public string? CheckoutUrl {get;set;}
    public long CreatedAt {get;set;}=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public long? PaidAt {get;set;}
    public long? ExpiresAt {get;set;}
    public int? PlanDays {get;set;}
    public OrderInfo Info()=>new(Id,ProductId,Title,AmountPaise,Currency,Status,CheckoutUrl,CreatedAt,ExpiresAt);
}
public sealed class Notice
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public string UserId {get;set;}="";
    public string EventId {get;set;}="";
    public string Title {get;set;}="";
    public string Message {get;set;}="";
    public long CreatedAt {get;set;}=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public bool Read {get;set;}
    public NoticeInfo Info()=>new(Id,Title,Message,CreatedAt,Read);
}
public sealed class StoragePaths
{
    public string Root {get;}
    public string Resources=>Path.Combine(Root,"resources");
    public string Keys=>Path.Combine(Root,"keys");
    public string Outbox=>Path.Combine(Root,"outbox");
    public StoragePaths(IConfiguration config,IHostEnvironment env)
    {
        Root=Path.GetFullPath(config["Storage:Root"]??Path.Combine(env.ContentRootPath,"App_Data"));
        Directory.CreateDirectory(Root); Directory.CreateDirectory(Resources); Directory.CreateDirectory(Keys);
    }
    public string Resource(string name)
    {
        if(string.IsNullOrEmpty(name)||name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0) throw new InvalidOperationException("Invalid resource identifier.");
        return Path.Combine(Resources,name);
    }
}
