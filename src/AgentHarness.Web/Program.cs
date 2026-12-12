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
app.UseStaticFiles();
app.UseAntiforgery();
app.MapGet("/health/live", () => Results.Text("Healthy"));
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
