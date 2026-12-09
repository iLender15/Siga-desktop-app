using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Estado de sesión por circuito Blazor: usuario autenticado (un único rol), tokens JWT y perfil.
/// Se persiste cifrado en sessionStorage para sobrevivir a recargas de página.
/// </summary>
public class SessionState(ProtectedSessionStorage storage, ILogger<SessionState> logger)
{
    private const string Clave = "siga.sesion.v2";
    private bool _restaurada;

    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }
    public PerfilResponse? Perfil { get; private set; }

    /// <summary>Serializa las renovaciones del refresh token dentro del circuito (el token rota en cada uso).</summary>
    public SemaphoreSlim CandadoRenovacion { get; } = new(1, 1);

    public bool Autenticado => Perfil is not null && AccessToken is not null;
    public Guid IdUsuario => Perfil?.IdUsuario ?? Guid.Empty;
    public string Nombre => Perfil?.NombreCompleto ?? "";
    public Rol? Rol => Perfil?.Rol;
    public Guid? IdEmpresa => Perfil?.IdEmpresa;
    public bool EsSuperAdmin => Rol == Models.Rol.SuperAdmin;
    public bool EsContratista => Rol == Models.Rol.Contratista;

    public event Action? Cambio;

    public bool TieneRol(params Rol[] roles) => Rol is { } r && roles.Contains(r);

    public async Task RestaurarAsync()
    {
        if (_restaurada) return;
        _restaurada = true;
        try
        {
            var r = await storage.GetAsync<DatosSesion>(Clave);
            if (r.Success && r.Value is { } d && d.RefreshExpiraEn > DateTimeOffset.UtcNow)
            {
                AccessToken = d.AccessToken;
                RefreshToken = d.RefreshToken;
                ExpiraEn = d.ExpiraEn;
                Perfil = d.Perfil;
                _refreshExpiraEn = d.RefreshExpiraEn;
            }
        }
        catch (Exception ex)
        {
            // Clave de cifrado rotada o storage corrupto: se pide login nuevamente.
            logger.LogWarning(ex, "No se pudo restaurar la sesión");
        }
    }

    private DateTimeOffset _refreshExpiraEn;

    /// <summary>Guarda los tokens del login; el perfil se completa luego con <see cref="EstablecerPerfilAsync"/>.</summary>
    public Task ActualizarTokensAsync(LoginResponse login)
    {
        AccessToken = login.AccessToken;
        RefreshToken = login.RefreshToken;
        ExpiraEn = login.ExpiraEnUtc;
        _refreshExpiraEn = login.RefreshExpiraEnUtc;
        // Tras una renovación el rol pudo cambiar; se refleja en el perfil en memoria.
        if (Perfil is not null && Perfil.Rol != login.Rol) Perfil = Perfil with { Rol = login.Rol };
        return PersistirAsync();
    }

    public async Task EstablecerPerfilAsync(PerfilResponse perfil)
    {
        Perfil = perfil;
        await PersistirAsync();
        Cambio?.Invoke();
    }

    public async Task CerrarAsync()
    {
        var habia = Perfil is not null || AccessToken is not null;
        Perfil = null;
        AccessToken = RefreshToken = null;
        try { await storage.DeleteAsync(Clave); } catch { /* circuito desconectado */ }
        if (habia) Cambio?.Invoke();
    }

    private async Task PersistirAsync()
    {
        try
        {
            await storage.SetAsync(Clave, new DatosSesion(AccessToken, RefreshToken, ExpiraEn, _refreshExpiraEn, Perfil));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo persistir la sesión");
        }
    }

    private sealed record DatosSesion(string? AccessToken, string? RefreshToken, DateTimeOffset ExpiraEn, DateTimeOffset RefreshExpiraEn, PerfilResponse? Perfil);
}
