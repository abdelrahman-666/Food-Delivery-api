namespace Talabat.Api.Helpers;

public static class CacheHeaderHelper
{
    /// <summary>
    /// Applies public 60-second caching for unauthenticated guest requests on public catalog endpoints.
    /// Authenticated requests keep the default no-store header set by the middleware.
    /// </summary>
    public static void ApplyPublicCatalogCache(HttpRequest request, HttpResponse response)
    {
        if (!request.Headers.ContainsKey("Authorization"))
        {
            response.Headers.CacheControl = "public, max-age=60";
            response.Headers.Vary = "Authorization";
        }
    }
}

