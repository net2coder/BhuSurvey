namespace BhuSurvey.Android.Services;

/// <summary>Public client configuration only. Privileged keys stay in Supabase.</summary>
public static class SupabaseConnection
{
    public const string ProjectUrl="https://pkstbcehcvblposryejg.supabase.co";
    public const string PublishableKey="sb_publishable_GntIPDoYYLI69DID_GrNSg_yZm1Cw0k";
    public const string FunctionPath="/functions/v1/bhusurvey-api";
    public static bool Matches(string endpoint)=>string.Equals(endpoint.TrimEnd('/'),ProjectUrl,StringComparison.OrdinalIgnoreCase);
    public static string ServiceRoute(string endpoint,string route)=>Matches(endpoint)?FunctionPath+route:route;
    public static bool IsDownloadRedirect(string endpoint,Uri? uri)=>Matches(endpoint)&&uri is {IsAbsoluteUri:true}&&
        uri.GetLeftPart(UriPartial.Authority).Equals(ProjectUrl,StringComparison.OrdinalIgnoreCase)&&uri.UserInfo.Length==0&&
        uri.AbsolutePath.StartsWith("/storage/v1/object/sign/bhusurvey-resources/",StringComparison.Ordinal);
}
