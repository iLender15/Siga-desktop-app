using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Estado de sesión por circuito Blazor: usuario autenticado, tokens y empresa (tenant) activa.
/// Se persiste cifrado en sessionStorage para sobrevivir a recargas de página.
/// </summary>
public class SessionState(ProtectedSessionStorage storage, ILogger<SessionState> logger)
{
    private const string Clave = "siga.sesion";
    private bool _restaurada;

    public Usuario? Usuario { get; private set; }
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }

    /// <summary>Empresa sobre la que se opera. Fija para usuarios de empresa; seleccionable por el SuperAdmin.</summary>
    public Guid? IdEmpresaActiva { get; private set; }

    public bool Autenticado => Usuario is not null && AccessToken is not null;

    public event Action? Cambio;

    public bool TieneRol(params Rol[] roles) => Usuario is not null && Usuario.Roles.Any(roles.Contains);

    public bool EsSuperAdmin => TieneRol(Rol.AdministradorGeneral);

    public async Task RestaurarAsync()
    {
        if (_restaurada) return;
        _restaurada = true;
        try
        {
            var r = await storage.GetAsync<DatosSesion>(Clave);
            if (r.Success && r.Value is { } d)
            {
                Usuario = d.Usuario;
                AccessToken = d.AccessToken;
                RefreshToken = d.RefreshToken;
                ExpiraEn = d.ExpiraEn;
                IdEmpresaActiva = d.IdEmpresaActiva;
            }
        }
        catch (Exception ex)
        {
            // Clave de cifrado rotada o storage corrupto: se pide login nuevamente.
            logger.LogWarning(ex, "No se pudo restaurar la sesión");
        }
    }

    public async Task IniciarAsync(AuthResponse auth)
    {
        Usuario = auth.Usuario;
        AccessToken = auth.AccessToken;
        RefreshToken = auth.RefreshToken;
        ExpiraEn = auth.ExpiraEn;
        IdEmpresaActiva ??= auth.Usuario.IdEmpresa;
        await PersistirAsync();
        Cambio?.Invoke();
    }

    public async Task SeleccionarEmpresaAsync(Guid? idEmpresa)
    {
        if (!EsSuperAdmin) return;
        IdEmpresaActiva = idEmpresa;
        await PersistirAsync();
        Cambio?.Invoke();
    }

    public async Task CerrarAsync()
    {
        Usuario = null;
        AccessToken = RefreshToken = null;
        IdEmpresaActiva = null;
        try { await storage.DeleteAsync(Clave); } catch { /* circuito desconectado */ }
        Cambio?.Invoke();
    }

    private async Task PersistirAsync()
    {
        try
        {
            await storage.SetAsync(Clave, new DatosSesion(Usuario, AccessToken, RefreshToken, ExpiraEn, IdEmpresaActiva));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo persistir la sesión");
        }
    }

    private record DatosSesion(Usuario? Usuario, string? AccessToken, string? RefreshToken, DateTimeOffset ExpiraEn, Guid? IdEmpresaActiva);
}
