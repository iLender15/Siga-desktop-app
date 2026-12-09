using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Caché por circuito de catálogos y establecimientos visibles, para combos y filtros.
/// Se invalida tras altas o modificaciones que los afectan.
/// </summary>
public class Lookup(SigaApi api, SessionState sesion)
{
    private Task? _catalogos;
    private Task? _establecimientos;

    public List<CatalogoResponse> Cultivos { get; private set; } = [];
    public List<TipoEventoResponse> TiposEvento { get; private set; } = [];
    public List<CatalogoResponse> TiposTarea { get; private set; } = [];
    public List<InsumoResponse> Insumos { get; private set; } = [];
    public List<MaquinariaResponse> Maquinarias { get; private set; } = [];
    public List<EstablecimientoResponse> Establecimientos { get; private set; } = [];

    public Task CatalogosAsync() => _catalogos ??= Reintentable(CargarCatalogosAsync, () => _catalogos = null);

    public Task EstablecimientosAsync() => sesion.EsContratista
        ? Task.CompletedTask
        : _establecimientos ??= Reintentable(async () => Establecimientos = await api.TodosLosEstablecimientosAsync(), () => _establecimientos = null);

    public Task TodoAsync() => Task.WhenAll(CatalogosAsync(), EstablecimientosAsync());

    /// <summary>
    /// Posibles ejecutores de una tarea del establecimiento: contratistas de la empresa e ingenieros u operarios
    /// que son responsables vigentes (la API exige esa relación). Vacío si el rol no puede listar usuarios.
    /// </summary>
    public async Task<List<UsuarioResponse>> EjecutoresAsync(Guid idEstablecimiento)
    {
        if (!sesion.TieneRol(Rol.SuperAdmin, Rol.AdminEmpresa, Rol.Ingeniero)) return [];
        var usuarios = api.TodosLosUsuariosAsync(new FiltroUsuarios { Estado = EstadosRegistro.Activo });
        var responsables = api.ResponsablesAsync(idEstablecimiento, soloVigentes: true);
        await Task.WhenAll(usuarios, responsables);
        var ids = responsables.Result.Select(r => r.IdUsuario).ToHashSet();
        return usuarios.Result
            .Where(u => u.Rol == Rol.Contratista || (u.Rol is Rol.Ingeniero or Rol.Operario && ids.Contains(u.IdUsuario)))
            .OrderBy(u => u.Rol == Rol.Contratista).ThenBy(u => u.NombreCompleto)
            .ToList();
    }

    public void InvalidarCatalogos() => _catalogos = null;
    public void InvalidarEstablecimientos() => _establecimientos = null;

    private async Task CargarCatalogosAsync()
    {
        var c = api.CatalogoCompletoAsync<CatalogoResponse>(RutasCatalogo.Cultivos);
        var te = api.CatalogoCompletoAsync<TipoEventoResponse>(RutasCatalogo.TiposEvento);
        var tt = api.CatalogoCompletoAsync<CatalogoResponse>(RutasCatalogo.TiposTarea);
        var i = api.CatalogoCompletoAsync<InsumoResponse>(RutasCatalogo.Insumos);
        var m = api.CatalogoCompletoAsync<MaquinariaResponse>(RutasCatalogo.Maquinarias);
        await Task.WhenAll(c, te, tt, i, m);
        Cultivos = c.Result;
        TiposEvento = te.Result;
        TiposTarea = tt.Result;
        Insumos = i.Result;
        Maquinarias = m.Result;
    }

    /// <summary>Si la carga falla no queda cacheada la tarea fallida.</summary>
    private static async Task Reintentable(Func<Task> carga, Action limpiar)
    {
        try { await carga(); }
        catch { limpiar(); throw; }
    }
}
