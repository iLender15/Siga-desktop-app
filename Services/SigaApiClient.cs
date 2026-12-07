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
    public string BaseUrl { get; set; } = "https://localhost:5001/api/v1/";
    /// <summary>Usa datos en memoria en lugar de la API real (desarrollo/demos).</summary>
    public bool UsarMock { get; set; }
}

/// <summary>
/// Cliente HTTP de la API REST central. Adjunta el JWT, renueva el token ante un 401
/// con el refresh token y traduce los errores (ProblemDetails) a <see cref="ApiException"/>.
/// </summary>
public class SigaApiClient(HttpClient http, SessionState sesion) : ISigaApi
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly SemaphoreSlim RefreshLock = new(1, 1);

    // ---------------- Autenticación ----------------

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("auth/login", request, Json, ct);
        if (resp.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            throw new ApiException("Email o contraseña incorrectos.", (int)resp.StatusCode);
        await AsegurarExitoAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<AuthResponse>(Json, ct))!;
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var resp = await http.PostAsJsonAsync("auth/refresh", new RefreshRequest(refreshToken), Json, ct);
        await AsegurarExitoAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<AuthResponse>(Json, ct))!;
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        if (sesion.RefreshToken is { } rt)
        {
            try { await EnviarAsync(HttpMethod.Post, "auth/logout", new RefreshRequest(rt)); }
            catch (ApiException) { /* el token ya puede estar revocado */ }
        }
    }

    // ---------------- CRUD genérico ----------------

    public Task<List<T>> ListarAsync<T>(params (string Campo, object? Valor)[] filtros) where T : class, IEntidad
        => LeerAsync<List<T>>(HttpMethod.Get, Ruta<T>() + Query(filtros));

    public Task<T> ObtenerAsync<T>(Guid id) where T : class, IEntidad
        => LeerAsync<T>(HttpMethod.Get, $"{Ruta<T>()}/{id}");

    public Task<T> CrearAsync<T>(T entidad) where T : class, IEntidad
    {
        // UUID generado en el cliente (RF-19): el POST es idempotente en el servidor.
        if (entidad.Id == Guid.Empty) entidad.Id = Guid.CreateVersion7();
        return LeerAsync<T>(HttpMethod.Post, Ruta<T>(), entidad);
    }

    public Task<T> ActualizarAsync<T>(T entidad) where T : class, IEntidad
        => LeerAsync<T>(HttpMethod.Put, $"{Ruta<T>()}/{entidad.Id}", entidad);

    public async Task DesactivarAsync<T>(Guid id) where T : class, IEntidad
        => await EnviarAsync(HttpMethod.Post, $"{Ruta<T>()}/{id}/desactivar");

    // ---------------- Catálogos / comandos ----------------

    public Task<List<ItemCatalogo>> CatalogoAsync(string catalogo)
        => LeerAsync<List<ItemCatalogo>>(HttpMethod.Get, $"catalogos/{catalogo}");

    public Task<Campana> CambiarEstadoCampanaAsync(Guid idCampana, CambioEstadoCampanaRequest request)
        => LeerAsync<Campana>(HttpMethod.Post, $"campanas/{idCampana}/estado", request);

    public Task<Tarea> CrearTareaAsync(CrearTareaRequest request)
    {
        if (request.Tarea.IdTarea == Guid.Empty) request.Tarea.IdTarea = Guid.CreateVersion7();
        return LeerAsync<Tarea>(HttpMethod.Post, "tareas", request);
    }

    public Task<EventoTarea> RegistrarEvaluacionAsync(Guid idEventoTarea, EvaluacionRequest request)
        => LeerAsync<EventoTarea>(HttpMethod.Post, $"eventos-tareas/{idEventoTarea}/evaluacion", request);

    public Task<PaginaResultado<AuditoriaLog>> AuditoriaAsync(FiltroAuditoria f, int pagina, int tamano)
        => LeerAsync<PaginaResultado<AuditoriaLog>>(HttpMethod.Get, "auditoria" + Query(
            ("entidad", f.Entidad), ("idUsuario", f.IdUsuario), ("idRegistro", f.IdRegistro),
            ("desde", f.Desde), ("hasta", f.Hasta), ("pagina", pagina), ("tamano", tamano)));

    // ---------------- Reportes ----------------

    public Task<List<ItemCronologia>> ReporteCronologicoAsync(Guid idCampana)
        => LeerAsync<List<ItemCronologia>>(HttpMethod.Get, $"reportes/campanas/{idCampana}/cronologia");

    public Task<CostoCampanaReporte> ReporteCostosAsync(Guid idCampana)
        => LeerAsync<CostoCampanaReporte>(HttpMethod.Get, $"reportes/campanas/{idCampana}/costos");

    public Task<List<FilaFitosanitaria>> ReporteFitosanitarioAsync(FiltroReporte f)
        => LeerAsync<List<FilaFitosanitaria>>(HttpMethod.Get, "reportes/fitosanitario" + Query(FiltrosReporte(f)));

    public Task<List<FilaTrazabilidad>> ReporteTrazabilidadAsync(FiltroReporte f)
        => LeerAsync<List<FilaTrazabilidad>>(HttpMethod.Get, "reportes/trazabilidad" + Query(FiltrosReporte(f)));

    // ---------------- Infraestructura ----------------

    public static string Ruta<T>() =>
        typeof(T).GetCustomAttribute<RecursoAttribute>()?.Ruta
        ?? throw new InvalidOperationException($"{typeof(T).Name} no tiene [Recurso]");

    private static (string, object?)[] FiltrosReporte(FiltroReporte f) =>
    [
        ("idEstablecimiento", f.IdEstablecimiento), ("idPotrero", f.IdPotrero), ("idCampana", f.IdCampana),
        ("desde", f.Desde), ("hasta", f.Hasta)
    ];

    private static string Query(params (string Campo, object? Valor)[] filtros)
    {
        var partes = filtros
            .Where(f => f.Valor is not null)
            .Select(f =>
            {
                var clave = char.ToLowerInvariant(f.Campo[0]) + f.Campo[1..];
                var valor = f.Valor switch
                {
                    DateOnly d => d.ToString("yyyy-MM-dd"),
                    DateTimeOffset d => d.ToString("O"),
                    _ => f.Valor!.ToString()
                };
                return $"{Uri.EscapeDataString(clave)}={Uri.EscapeDataString(valor!)}";
            })
            .ToList();
        return partes.Count == 0 ? "" : "?" + string.Join('&', partes);
    }

    private async Task<TResult> LeerAsync<TResult>(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        using var resp = await EnviarAsync(metodo, ruta, cuerpo);
        return (await resp.Content.ReadFromJsonAsync<TResult>(Json))!;
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string ruta, object? cuerpo = null)
    {
        var resp = await http.SendAsync(Construir(metodo, ruta, cuerpo));

        if (resp.StatusCode == HttpStatusCode.Unauthorized && await IntentarRefreshAsync())
        {
            resp.Dispose();
            resp = await http.SendAsync(Construir(metodo, ruta, cuerpo));
        }

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            await sesion.CerrarAsync();
            throw new ApiException("La sesión expiró. Ingrese nuevamente.", 401);
        }

        await AsegurarExitoAsync(resp);
        return resp;
    }

    private HttpRequestMessage Construir(HttpMethod metodo, string ruta, object? cuerpo)
    {
        var req = new HttpRequestMessage(metodo, ruta);
        if (sesion.AccessToken is { } token)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (sesion.IdEmpresaActiva is { } emp)
            req.Headers.Add("X-Empresa-Id", emp.ToString());
        if (cuerpo is not null)
            req.Content = JsonContent.Create(cuerpo, cuerpo.GetType(), options: Json);
        return req;
    }

    private async Task<bool> IntentarRefreshAsync()
    {
        if (sesion.RefreshToken is null) return false;
        await RefreshLock.WaitAsync();
        try
        {
            var auth = await RefreshAsync(sesion.RefreshToken);
            await sesion.IniciarAsync(auth);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    private static async Task AsegurarExitoAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;

        string mensaje = resp.StatusCode switch
        {
            HttpStatusCode.Forbidden => "No tiene permisos para realizar esta operación.",
            HttpStatusCode.NotFound => "El registro solicitado no existe.",
            HttpStatusCode.Conflict => "El registro fue modificado por otro usuario o ya existe.",
            _ => $"Error del servidor ({(int)resp.StatusCode})."
        };
        try
        {
            var problem = await resp.Content.ReadFromJsonAsync<ProblemDetailsDto>(Json);
            if (!string.IsNullOrWhiteSpace(problem?.Detail)) mensaje = problem.Detail;
            else if (!string.IsNullOrWhiteSpace(problem?.Title)) mensaje = problem.Title;
        }
        catch { /* cuerpo no es ProblemDetails */ }

        throw new ApiException(mensaje, (int)resp.StatusCode);
    }

    private record ProblemDetailsDto(string? Title, string? Detail, int? Status);
}
