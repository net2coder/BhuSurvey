using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using BhuSurvey.Contracts;
using BhuSurvey.Server;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder=WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(o=> {o.ValidateScopes=true;o.ValidateOnBuild=true;});
builder.Services.AddSingleton<StoragePaths>();
builder.Services.AddDbContext<StoreDb>((services,o)=>o.UseSqlite("Data Source="+Path.Combine(services.GetRequiredService<StoragePaths>().Root,"store.db")));
builder.Services.AddDataProtection().SetApplicationName("BhuSurvey.Store.v1");
builder.Services.AddOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>().Configure<StoragePaths>((o,storage)=>o.XmlRepository=new Microsoft.AspNetCore.DataProtection.Repositories.FileSystemXmlRepository(new DirectoryInfo(storage.Keys),Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance));
builder.Services.AddIdentityApiEndpoints<IdentityUser>(o=> {
    o.SignIn.RequireConfirmedEmail=true; o.User.RequireUniqueEmail=true; o.Password.RequiredLength=12;
    o.Lockout.MaxFailedAccessAttempts=5; o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<StoreDb>();
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme,o=> {o.BearerTokenExpiration=TimeSpan.FromMinutes(15); o.RefreshTokenExpiration=TimeSpan.FromDays(14);});
builder.Services.Configure<DataProtectionTokenProviderOptions>(o=>o.TokenLifespan=TimeSpan.FromHours(2));
builder.Services.AddSingleton<IAccountMail,AccountMail>(); builder.Services.AddSingleton<IEmailSender<IdentityUser>>(s=>s.GetRequiredService<IAccountMail>());
builder.Services.AddHttpClient<IPayments,RazorpayPayments>(h=>h.Timeout=TimeSpan.FromSeconds(20));
builder.Services.AddSingleton<PurchaseGate>(); builder.Services.AddScoped<PurchaseService>(); builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o=> {
    o.RejectionStatusCode=429;
    o.GlobalLimiter=PartitionedRateLimiter.Create<HttpContext,string>(c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new() {PermitLimit=120,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("account",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new() {PermitLimit=12,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
});
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=1024*1024);
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics",LogLevel.Warning);
var app=builder.Build();
var paths=app.Services.GetRequiredService<StoragePaths>();
using(var scope=app.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<StoreDb>(); await db.Database.EnsureCreatedAsync(); }
if(args.Length>=2&&args[0]=="--import-catalogue") { using var scope=app.Services.CreateScope(); await CatalogueImporter.Import(args[1],scope.ServiceProvider.GetRequiredService<StoreDb>(),paths); return; }
if(!app.Environment.IsDevelopment()&&!app.Environment.IsEnvironment("Testing")) {
    if(!Uri.TryCreate(app.Configuration["PublicUrl"],UriKind.Absolute,out var publicUri)||publicUri.Scheme!="https") throw new InvalidOperationException("Production requires PublicUrl with HTTPS.");
    if(string.IsNullOrWhiteSpace(app.Configuration["AllowedHosts"])||app.Configuration["AllowedHosts"]=="*") throw new InvalidOperationException("Production requires explicit AllowedHosts.");
    app.UseHsts(); app.UseHttpsRedirection();
}
app.Use(async(context,next)=> {
    context.Response.Headers["X-Content-Type-Options"]="nosniff"; context.Response.Headers.CacheControl="no-store";
    try { await next(); }
    catch(KeyNotFoundException) { if(!context.Response.HasStarted) {context.Response.StatusCode=404; await context.Response.WriteAsJsonAsync(new {message="Resource not found."});} }
    catch(Exception ex) when(ex is HttpRequestException or IOException or InvalidOperationException) {
        if(!context.Response.HasStarted) {context.Response.StatusCode=503; await context.Response.WriteAsJsonAsync(new {message="This service could not complete the request. Refresh or try again later."});}
        app.Logger.LogWarning("Service operation failed: {ExceptionType}",ex.GetType().Name);
    }
});
app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication();
app.Use(async(context,next)=> {
    if(context.User.Identity?.IsAuthenticated==true) {
        var users=context.RequestServices.GetRequiredService<UserManager<IdentityUser>>(); var user=await users.GetUserAsync(context.User);
        string? stamp=context.User.FindFirstValue(users.Options.ClaimsIdentity.SecurityStampClaimType);
        if(user==null||!user.EmailConfirmed||stamp==null||stamp!=await users.GetSecurityStampAsync(user)) { context.Response.StatusCode=401; return; }
    }
    await next();
});
app.UseAuthorization();
var auth=app.MapGroup("/auth").RequireRateLimiting("account");
auth.AddEndpointFilter(async(ctx,next)=> {
    if(ctx.HttpContext.Request.Query["useCookies"]=="true"||ctx.HttpContext.Request.Query["useSessionCookies"]=="true") return Results.BadRequest(new {message="This service uses bearer authentication for its Android client."});
    var mail=ctx.HttpContext.RequestServices.GetRequiredService<IAccountMail>();
    if(!mail.Ready&&ctx.HttpContext.Request.Path.Value is { } p&&(p.EndsWith("/register")||p.EndsWith("/forgotPassword")||p.EndsWith("/resendConfirmationEmail"))) return Results.Problem("Email delivery is not configured.",statusCode:503);
    return await next(ctx);
});
auth.MapIdentityApi<IdentityUser>();
app.MapGet("/health",()=>Results.Ok(new {status="ok"}));
app.MapGet("/api/config",(IAccountMail mail,IPayments payments,IConfiguration config)=>new ServiceInfo("BhuSurvey",mail.Ready,payments.Ready,config["Operator:TermsUrl"],config["Operator:PrivacyUrl"],config["Operator:SupportEmail"],app.Environment.IsDevelopment()));
app.MapGet("/api/catalogue",async(string? q,string? category,int? skip,StoreDb db,CancellationToken token)=> {
    var query=db.Products.AsNoTracking().Where(p=>p.Published);
    if(!string.IsNullOrEmpty(q)) { q=q.Trim()[..Math.Min(q.Trim().Length,200)]; query=query.Where(p=>p.Title.Contains(q)||p.Location.Contains(q)); }
    if(!string.IsNullOrEmpty(category)) query=query.Where(p=>p.Category==category);
    return (await query.OrderBy(p=>p.Title).Skip(Math.Clamp(skip??0,0,100000)).Take(100).ToArrayAsync(token)).Select(p=>p.Info());
});
app.MapGet("/api/products/{id}",async(string id,StoreDb db,CancellationToken token)=> (await db.Products.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id&&p.Published,token)) is {} product?Results.Ok(product.Info()):Results.NotFound());
app.MapGet("/api/products/{id}/contents",async(string id,StoreDb db,CancellationToken token)=> {
    var plan=await db.Products.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id&&p.Published&&p.PlanDays!=null,token);
    if(plan==null)return Results.NotFound();var ids=plan.IncludedProducts();
    var resources=await db.Products.AsNoTracking().Where(p=>ids.Contains(p.Id)&&p.Published&&p.PlanDays==null).OrderBy(p=>p.Title).ToArrayAsync(token);
    return Results.Ok(resources.Select(p=>p.Info()));
});
var api=app.MapGroup("/api").RequireAuthorization(new Microsoft.AspNetCore.Authorization.AuthorizeAttribute {AuthenticationSchemes=IdentityConstants.BearerScheme});
static string UserId(ClaimsPrincipal user)=>user.FindFirstValue(ClaimTypes.NameIdentifier)??throw new InvalidOperationException("Missing account identity.");
api.MapGet("/me",async(ClaimsPrincipal user,StoreDb db,CancellationToken token)=> {
    string id=UserId(user); long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var orders=await db.Purchases.AsNoTracking().Where(o=>o.UserId==id).OrderByDescending(o=>o.CreatedAt).Take(200).ToArrayAsync(token);
    var access=await (from o in db.Purchases.AsNoTracking() join p in db.Products.AsNoTracking() on o.ProductId equals p.Id where o.UserId==id&&o.Status=="Paid"&&(o.ExpiresAt==null||o.ExpiresAt>now) select new {Product=p,Expires=o.ExpiresAt}).ToArrayAsync(token);
    var expanded=access.Select(a=>new AccessInfo(a.Product.Info(),a.Expires)).ToList();
    foreach(var plan in access.Where(a=>a.Product.PlanDays!=null)) {var included=plan.Product.IncludedProducts(); foreach(var product in await db.Products.AsNoTracking().Where(p=>included.Contains(p.Id)&&p.PlanDays==null).ToArrayAsync(token)) expanded.Add(new(product.Info(),plan.Expires));}
    return new AccountInfo(user.FindFirstValue(ClaimTypes.Email)??"",expanded.GroupBy(a=>a.Product.Id).Select(g=>new AccessInfo(g.First().Product,g.Any(a=>a.ExpiresAt==null)?null:g.Max(a=>a.ExpiresAt))).ToArray(),orders.Select(o=>o.Info()).ToArray());
});
api.MapPost("/logout",async(ClaimsPrincipal principal,UserManager<IdentityUser> users)=> { var user=await users.GetUserAsync(principal); if(user!=null) await users.UpdateSecurityStampAsync(user); return Results.NoContent(); });
api.MapDelete("/account",async(ClaimsPrincipal principal,UserManager<IdentityUser> users,StoreDb db)=> {
    string id=UserId(principal); var user=await users.GetUserAsync(principal); if(user==null) return Results.Unauthorized();
    // Account removal revokes authentication and removes account-linked records. Export receipts first.
    await using var tx=await db.Database.BeginTransactionAsync(); await db.Notices.Where(n=>n.UserId==id).ExecuteDeleteAsync(); await db.Purchases.Where(p=>p.UserId==id).ExecuteDeleteAsync();
    var result=await users.DeleteAsync(user); if(!result.Succeeded) return Results.BadRequest(); await tx.CommitAsync(); return Results.NoContent();
});
api.MapPost("/orders",async(CreateOrder request,ClaimsPrincipal principal,StoreDb db,IPayments payments,PurchaseGate gate,CancellationToken token)=> {
    if(!Guid.TryParse(request.RequestId,out _)) return Results.BadRequest(new {message="Use a unique request identifier."});
    string user=UserId(principal); await gate.Mutex.WaitAsync(token);
    try {
        var old=await db.Purchases.SingleOrDefaultAsync(o=>o.UserId==user&&o.RequestId==request.RequestId,token); if(old!=null) return Results.Ok(old.Info());
        var p=await db.Products.SingleOrDefaultAsync(p=>p.Id==request.ProductId&&p.Published,token); if(p==null) return Results.NotFound();
        long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds(); if(p.OfferEndsAt is {} end&&end<=now) return Results.Conflict(new {message="This offer has expired."});
        if(await db.Purchases.AnyAsync(o=>o.UserId==user&&o.ProductId==p.Id&&o.Status=="Paid"&&(o.ExpiresAt==null||o.ExpiresAt>now),token)) return Results.Conflict(new {message="This resource is already in your library."});
        if(p.PricePaise>0&&!payments.Ready) return Results.Problem("Payments have not been configured by the operator.",statusCode:503);
        var order=new Purchase {UserId=user,RequestId=request.RequestId,ProductId=p.Id,Title=p.Title,AmountPaise=p.PricePaise,Currency=p.Currency,PlanDays=p.PlanDays};
        db.Purchases.Add(order); await db.SaveChangesAsync(token);
        if(p.PricePaise==0) { order.Status="Paid"; order.PaidAt=now; order.ExpiresAt=p.PlanDays is {} days?now+days*86400L:null; db.Notices.Add(new Notice {UserId=user,EventId=order.Id+":Paid",Title="Resource added",Message=p.Title+" is now available in your library."}); }
        else { var payment=await payments.Create(order,token); order.ProviderId=payment.Id; order.CheckoutUrl=payment.Url; }
        await db.SaveChangesAsync(token); return Results.Ok(order.Info());
    } finally {gate.Mutex.Release();}
});
api.MapPost("/orders/{id}/refresh",async(string id,ClaimsPrincipal principal,PurchaseService service,CancellationToken token)=>Results.Ok((await service.Refresh(id,UserId(principal),token)).Info()));
api.MapGet("/resources/{id}/download",async(string id,ClaimsPrincipal principal,StoreDb db,StoragePaths storage,PurchaseService service,CancellationToken token)=> {
    string user=UserId(principal); long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    var order=await db.Purchases.Where(o=>o.ProductId==id&&o.UserId==user&&o.Status=="Paid"&&(o.ExpiresAt==null||o.ExpiresAt>now)).OrderByDescending(o=>o.PaidAt).FirstOrDefaultAsync(token);
    if(order==null) {
        var plans=await (from o in db.Purchases join plan in db.Products on o.ProductId equals plan.Id where o.UserId==user&&o.Status=="Paid"&&plan.PlanDays!=null&&o.ExpiresAt>now select new {Order=o,Plan=plan}).ToArrayAsync(token);
        order=plans.FirstOrDefault(p=>p.Plan.IncludedProducts().Contains(id))?.Order;
    }
    if(order==null) return Results.Forbid(); order=await service.Refresh(order.Id,user,token); if(order.Status!="Paid") return Results.Forbid();
    var p=await db.Products.SingleOrDefaultAsync(p=>p.Id==id,token); if(p==null||p.PlanDays!=null||string.IsNullOrEmpty(p.StorageName)) return Results.NotFound();
    string path=storage.Resource(p.StorageName); if(!File.Exists(path)) return Results.NotFound();
    // Hash and byte length are supplied by the catalogue; Android verifies both before import.
    return Results.File(path,"application/octet-stream",p.FileName,enableRangeProcessing:true);
});
api.MapGet("/notifications",async(ClaimsPrincipal principal,StoreDb db,CancellationToken token)=> { string user=UserId(principal); return (await db.Notices.AsNoTracking().Where(n=>n.UserId==user).OrderByDescending(n=>n.CreatedAt).Take(100).ToArrayAsync(token)).Select(n=>n.Info()); });
api.MapPost("/notifications/{id}/read",async(string id,ClaimsPrincipal principal,StoreDb db,CancellationToken token)=> { string user=UserId(principal); await db.Notices.Where(n=>n.Id==id&&n.UserId==user).ExecuteUpdateAsync(s=>s.SetProperty(n=>n.Read,true),token); return Results.NoContent(); });
app.MapPost("/webhooks/razorpay",async(HttpContext context,IPayments payments,StoreDb db,PurchaseService service,CancellationToken token)=> {
    using var memory=new MemoryStream(); await context.Request.Body.CopyToAsync(memory,token); var bytes=memory.ToArray();
    if(!payments.VerifyWebhook(bytes,context.Request.Headers["X-Razorpay-Signature"].ToString())) return Results.Unauthorized();
    try {
        using var json=JsonDocument.Parse(bytes); var root=json.RootElement;
        if(root.TryGetProperty("payload",out var payload)&&payload.TryGetProperty("payment_link",out var link)&&link.TryGetProperty("entity",out var entity)&&entity.TryGetProperty("id",out var id)) {
            string provider=id.GetString()!; var order=await db.Purchases.AsNoTracking().SingleOrDefaultAsync(o=>o.ProviderId==provider,token); if(order!=null) await service.Refresh(order.Id,null,token);
        }
        return Results.Ok();
    } catch(JsonException) {return Results.BadRequest();}
});
app.Run();
public partial class Program { }
