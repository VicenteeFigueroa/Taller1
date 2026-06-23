using Shortly.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Shortly.Endpoints;

public static class UrlRedirectEndpoint
{
    public static void MapUrlRedirect(this WebApplication app)
    {
        app.MapGet("/{shortUrl}", async (string shortUrl, HttpContext context, ILinkService linkService) =>
        {
            try
            {
                var link = await linkService.GetLink(shortUrl);

                // ETag enables conditional GET: the client sends If-None-Match and we return 304 if unchanged, saving bandwidth.
                var etag = $"\"{link.Url.GetHashCode()}\"";
                // Since links are immutable, we use a fixed past date.
                var lastModified = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero).ToString("R");

                context.Response.Headers.CacheControl = "public, max-age=300";
                context.Response.Headers.ETag = etag;
                context.Response.Headers.LastModified = lastModified;

                // Handle conditional GET
                if (context.Request.Headers.IfNoneMatch.ToString() == etag || 
                    context.Request.Headers.IfModifiedSince.ToString() == lastModified)
                {
                    return Results.StatusCode(StatusCodes.Status304NotModified);
                }

                await linkService.IncrementClicks(link.Id);

                // Semantic differences among 301/302/307/308:
                // 301 (Moved Permanently) indicates a permanent URL change; aggressively cached by browsers.
                // 302 (Found) is the legacy temporary redirect (can silently change POST to GET).
                // 307 (Temporary Redirect) is modern temporary; strictly preserves the HTTP method.
                // 308 (Permanent Redirect) is modern permanent; strictly preserves the HTTP method.
                if (link.Clicks > 100)
                {
                    return Results.Redirect(link.Url, permanent: true); // Returns 301
                }
                else
                {
                    return Results.Redirect(link.Url, permanent: false, preserveMethod: true); // Returns 307
                }
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });
    }
}
