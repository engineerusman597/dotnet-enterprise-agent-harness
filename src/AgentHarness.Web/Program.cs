using AgentHarness.Web;
using AgentHarness.Web.Components;

var builder = WebApplication.CreateBuilder(args);
var baseUrl = builder.Configuration["Api:BaseUrl"];
if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var apiUri)
    || (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps)
    || !string.IsNullOrEmpty(apiUri.UserInfo))
{
    throw new InvalidOperationException("Configure Api:BaseUrl with an absolute HTTP or HTTPS address.");
}

builder.Services.AddHttpClient<ApiStatusClient>(client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromSeconds(6);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<WorkspaceClient>(client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromSeconds(70);
    client.DefaultRequestHeaders.Authorization = new("Bearer", builder.Configuration["Api:Token"]);
});
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    // This local operator workspace acts with a server-held tenant credential.
    // Browser connections that supply an Origin must belong to the workspace.
    var origin = context.Request.Headers.Origin;
    if (origin.Count > 0 && (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var uri)
        || !string.Equals(uri.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase)
        || !HostString.FromUriComponent(uri).Equals(context.Request.Host)))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'self'";
    await next();
});
app.UseStaticFiles();
app.UseAntiforgery();
app.MapGet("/health/live", () => Results.Text("Healthy"));
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
