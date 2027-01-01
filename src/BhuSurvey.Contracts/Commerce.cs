namespace BhuSurvey.Contracts;

public sealed record ServiceInfo(string Name,bool AccountsReady,bool PaymentsReady,string? TermsUrl,string? PrivacyUrl,string? SupportEmail,bool Development);
public sealed record ProductInfo(string Id,string Title,string Description,string Category,string Location,long PricePaise,string Currency,string FileName,long Size,string Sha256,string Verification,int? PlanDays,long? OfferEndsAt,string[]? IncludedProductIds=null,long? ListPricePaise=null);
public sealed record OrderInfo(string Id,string ProductId,string Title,long AmountPaise,string Currency,string Status,string? CheckoutUrl,long CreatedAt,long? ExpiresAt);
public sealed record AccessInfo(ProductInfo Product,long? ExpiresAt);
public sealed record AccountInfo(string Email,AccessInfo[] Resources,OrderInfo[] Orders);
public sealed record NoticeInfo(string Id,string Title,string Message,long CreatedAt,bool Read);
public sealed record CreateOrder(string ProductId,string RequestId);
public sealed record AuthTokens(string TokenType,string AccessToken,int ExpiresIn,string RefreshToken);
public sealed record EmailRequest(string Email);
public sealed record PasswordRequest(string Email,string Password);
public sealed record ResetRequest(string Email,string ResetCode,string NewPassword);
public sealed record ChangePasswordRequest(string CurrentPassword,string NewPassword);
