using System.Globalization;
using siga_desktop.Components;
using siga_desktop.Services;
using siga_desktop.Services.Mock;

var builder = WebApplication.CreateBuilder(args);

var cultura = new CultureInfo("es-UY");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- SIGA ----
var apiOptions = builder.Configuration.GetSection("SigaApi").Get<SigaApiOptions>() ?? new SigaApiOptions();
builder.Services.AddSingleton(apiOptions);
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<Lookup>();

if (apiOptions.UsarMock)
{
    builder.Services.AddSingleton<MockStore>();
    builder.Services.AddScoped<ISigaApi, MockSigaApi>();
}
else
{
    builder.Services.AddHttpClient<ISigaApi, SigaApiClient>(c =>
    {
        c.BaseAddress = new Uri(apiOptions.BaseUrl.TrimEnd('/') + "/");
        c.Timeout = TimeSpan.FromSeconds(30);
    });
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Logger.LogInformation("SIGA usando {Modo}", apiOptions.UsarMock ? "API simulada (mock en memoria)" : $"API real en {apiOptions.BaseUrl}");

app.Run();
