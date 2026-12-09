using System.Globalization;
using siga_desktop.Components;
using siga_desktop.Services;

var builder = WebApplication.CreateBuilder(args);

var cultura = new CultureInfo("es-UY");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- SIGA ----
var apiOptions = builder.Configuration.GetSection("SigaApi").Get<SigaApiOptions>() ?? new SigaApiOptions();
builder.Services.AddSingleton(apiOptions);
builder.Services.AddSingleton<ArchivosTemporales>();
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<Lookup>();
builder.Services.AddScoped<Evidencias>();
builder.Services.AddScoped<Exportador>();
builder.Services.AddHttpClient<SigaApi>(c =>
{
    c.BaseAddress = new Uri(apiOptions.BaseUrl.TrimEnd('/') + "/");
    c.Timeout = TimeSpan.FromSeconds(apiOptions.TimeoutSegundos);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();

// Fotografías y exportaciones publicadas por el circuito con una URL aleatoria de corta vida.
app.MapGet("/archivo/{token}", (string token, ArchivosTemporales archivos) =>
    archivos.Obtener(token) is { } a
        ? Results.File(a.Contenido, a.TipoContenido, a.NombreDescarga)
        : Results.NotFound());

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Logger.LogInformation("SIGA conectado a la API en {Url}", apiOptions.BaseUrl);

app.Run();
