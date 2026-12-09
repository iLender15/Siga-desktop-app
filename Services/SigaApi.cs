using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using siga_desktop.Models;

namespace siga_desktop.Services;

public class SigaApiOptions
{
    /// <summary>URL base de la API, sin el prefijo <c>/api</c> (p. ej. http://localhost:5041).</summary>
    public string BaseUrl { get; set; } = "http://localhost:5041";

    public int TimeoutSegundos { get; set; } = 60;
}

public class ApiException(string message, int? statusCode = null, IReadOnlyDictionary<string, string[]>? errores = null) : Exception(message)
{
    public int? StatusCode { get; } = statusCode;
    public IReadOnlyDictionary<string, string[]> Errores { get; } = errores ?? new Dictionary<string, string[]>();
}

/// <summary>
/// Infraestructura del cliente de la API central de SIGA: JWT en cada petición, renovación del token
/// (proactiva antes de expirar y reactiva ante un 401) y traducción de ProblemDetails a <see cref="ApiException"/>.
/// Las operaciones por módulo están en <c>SigaApi.Modulos.cs</c>.
/// </summary>
public partial class SigaApi(HttpClient http, SessionState sesion, ILogger<SigaApi> logger)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // ---------------- Envío ----------------

    private Task<T> GetAsync<T>(string ruta, object? filtro = null) => LeerAsync<T>(HttpMethod.Get, ruta + Query(filtro));
    private Task<T> PostAsync<T>(string ruta, object? cuerpo = null) => LeerAsync<T>(HttpMethod.Post, ruta, cuerpo);
    private Task<T> PutAsync<T>(string ruta, object cuerpo) => LeerAsync<T>(HttpMethod.Put, ruta, cuerpo);

    private async Task SinRespuestaAsync(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        using var resp = await EnviarAsync(() => Construir(metodo, ruta, cuerpo));
    }

    private async Task<T> LeerAsync<T>(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        using var resp = await EnviarAsync(() => Construir(metodo, ruta, cuerpo));
        return (await resp.Content.ReadFromJsonAsync<T>(Json))!;
    }

    private async Task<HttpResponseMessage> EnviarAsync(Func<HttpRequestMessage> construir, bool autenticar = true)
    {
        if (autenticar) await RenovarSiExpiraAsync();

        HttpResponseMessage resp;
        try
        {
            resp = await http.SendAsync(Aplicar(construir(), autenticar));
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Sin conexión con la API");
            throw new ApiException("No se pudo conectar con el servidor de SIGA. Verifique su conexión.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("El servidor de SIGA tardó demasiado en responder.");
        }

        if (autenticar && resp.StatusCode == HttpStatusCode.Unauthorized && await RenovarAsync())
        {
            resp.Dispose();
            resp = await http.SendAsync(Aplicar(construir(), true));
        }

        if (autenticar && resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            resp.Dispose();
            await sesion.CerrarAsync();
            throw new ApiException("La sesión expiró. Ingrese nuevamente.", 401);
        }

        await AsegurarExitoAsync(resp);
        return resp;
    }

    private HttpRequestMessage Aplicar(HttpRequestMessage req, bool autenticar)
    {
        if (autenticar && sesion.AccessToken is { } token)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    private static HttpRequestMessage Construir(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var req = new HttpRequestMessage(metodo, ruta);
        if (cuerpo is not null) req.Content = JsonContent.Create(cuerpo, cuerpo.GetType(), options: Json);
        return req;
    }

    // ---------------- Tokens ----------------

    private async Task RenovarSiExpiraAsync()
    {
        if (sesion.RefreshToken is not null && sesion.ExpiraEn - DateTimeOffset.UtcNow < TimeSpan.FromMinutes(2))
            await RenovarAsync();
    }

    /// <summary>Rota el refresh token. Las peticiones concurrentes del mismo circuito esperan a una única renovación.</summary>
    private async Task<bool> RenovarAsync()
    {
        var tokenUsado = sesion.RefreshToken;
        if (tokenUsado is null) return false;

        await sesion.CandadoRenovacion.WaitAsync();
        try
        {
            // Otra petición ya lo renovó mientras esperábamos.
            if (sesion.RefreshToken != tokenUsado) return sesion.RefreshToken is not null;

            using var resp = await http.SendAsync(Construir(HttpMethod.Post, "api/auth/refresh", new RefreshRequest(tokenUsado)));
            if (!resp.IsSuccessStatusCode) return false;
            var login = (await resp.Content.ReadFromJsonAsync<LoginResponse>(Json))!;
            await sesion.ActualizarTokensAsync(login);
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
        finally
        {
            sesion.CandadoRenovacion.Release();
        }
    }

    // ---------------- Errores ----------------

    private static async Task AsegurarExitoAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;

        var codigo = (int)resp.StatusCode;
        string mensaje = resp.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Credenciales inválidas o sesión expirada.",
            HttpStatusCode.Forbidden => "No tiene permisos para realizar esta operación.",
            HttpStatusCode.NotFound => "El registro no existe o no tiene acceso a él.",
            HttpStatusCode.Conflict => "La operación entra en conflicto con el estado actual del registro.",
            HttpStatusCode.TooManyRequests => "Demasiados intentos. Espere un momento e intente nuevamente.",
            _ => $"Error del servidor ({codigo})."
        };
        Dictionary<string, string[]>? errores = null;
        try
        {
            var problema = await resp.Content.ReadFromJsonAsync<ProblemDetailsDto>(Json);
            if (!string.IsNullOrWhiteSpace(problema?.Detail)) mensaje = problema.Detail;
            else if (!string.IsNullOrWhiteSpace(problema?.Title) && codigo != 500) mensaje = problema.Title;
            errores = problema?.Errors;
            if (errores is { Count: > 0 })
            {
                var detalle = string.Join(" ", errores.SelectMany(e => e.Value).Distinct());
                mensaje = mensaje.Contains(detalle) ? mensaje : $"{mensaje} {detalle}".Trim();
            }
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // Cuerpo vacío o no JSON: se usa el mensaje genérico.
        }

        throw new ApiException(mensaje, codigo, errores);
    }

    private sealed record ProblemDetailsDto(string? Title, string? Detail, int? Status, Dictionary<string, string[]>? Errors);

    // ---------------- Query string ----------------

    /// <summary>Convierte un objeto filtro en query string (camelCase, omite nulos).</summary>
    public static string Query(object? filtro)
    {
        if (filtro is null) return "";
        var partes = new List<string>();
        foreach (var p in filtro.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var valor = p.GetValue(filtro);
            if (valor is null) continue;
            var texto = valor switch
            {
                DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DateTimeOffset d => d.ToString("O", CultureInfo.InvariantCulture),
                bool b => b ? "true" : "false",
                string s when string.IsNullOrWhiteSpace(s) => null,
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => valor.ToString()
            };
            if (texto is null) continue;
            partes.Add($"{char.ToLowerInvariant(p.Name[0])}{p.Name[1..]}={Uri.EscapeDataString(texto)}");
        }
        return partes.Count == 0 ? "" : "?" + string.Join('&', partes);
    }

    /// <summary>Recorre todas las páginas de un listado (tamaño máximo 100) hasta un tope de seguridad.</summary>
    private async Task<List<T>> TodasLasPaginasAsync<T, TFiltro>(Func<TFiltro, Task<PaginaResultado<T>>> listar, TFiltro filtro, int maximo = 5000)
        where TFiltro : FiltroPaginado
    {
        filtro.Tamano = FiltroPaginado.TamanoMaximo;
        filtro.Pagina = 1;
        var todos = new List<T>();
        while (true)
        {
            var pagina = await listar(filtro);
            todos.AddRange(pagina.Items);
            if (pagina.Pagina >= pagina.TotalPaginas || pagina.Items.Count == 0 || todos.Count >= maximo) return todos;
            filtro.Pagina++;
        }
    }
}
