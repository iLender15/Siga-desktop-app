using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Caché por circuito de catálogos y entidades de referencia para mostrar nombres en lugar de IDs.
/// Se invalida al cambiar de empresa o tras altas/modificaciones de estructura.
/// </summary>
public class Lookup(ISigaApi api, SessionState sesion)
{
    private Task? _carga;
    private Guid? _empresaCargada;

    public Dictionary<string, List<ItemCatalogo>> CatalogosPorTipo { get; } = [];
    public Dictionary<Guid, Usuario> Usuarios { get; private set; } = [];
    public Dictionary<Guid, Establecimiento> Establecimientos { get; private set; } = [];
    public Dictionary<Guid, Potrero> Potreros { get; private set; } = [];
    public Dictionary<Guid, Campana> Campanas { get; private set; } = [];

    public Task CargarAsync()
    {
        if (_empresaCargada != sesion.IdEmpresaActiva) _carga = null;
        return _carga ??= CargarInternoAsync();
    }

    public void Invalidar() => _carga = null;

    private async Task CargarInternoAsync()
    {
        _empresaCargada = sesion.IdEmpresaActiva;
        string[] tipos = [Catalogos.Cultivos, Catalogos.TiposEvento, Catalogos.TiposTarea, Catalogos.Insumos, Catalogos.Maquinaria];
        var cats = await Task.WhenAll(tipos.Select(api.CatalogoAsync));
        for (var i = 0; i < tipos.Length; i++) CatalogosPorTipo[tipos[i]] = cats[i];

        var usuarios = api.ListarAsync<Usuario>();
        var est = api.ListarAsync<Establecimiento>();
        var pot = api.ListarAsync<Potrero>();
        var camp = api.ListarAsync<Campana>();
        await Task.WhenAll(usuarios, est, pot, camp);
        Usuarios = usuarios.Result.ToDictionary(x => x.IdUsuario);
        Establecimientos = est.Result.ToDictionary(x => x.IdEstablecimiento);
        Potreros = pot.Result.ToDictionary(x => x.IdPotrero);
        Campanas = camp.Result.ToDictionary(x => x.IdCampana);
    }

    public List<ItemCatalogo> Catalogo(string tipo) => CatalogosPorTipo.GetValueOrDefault(tipo) ?? [];

    public string NombreCatalogo(string tipo, string? id) =>
        id is null ? "—" : Catalogo(tipo).FirstOrDefault(x => x.Id == id)?.Nombre ?? id;

    public string Usuario(Guid? id) => id is { } g && Usuarios.TryGetValue(g, out var u) ? u.NombreCompleto : "—";
    public string Potrero(Guid? id) => id is { } g && Potreros.TryGetValue(g, out var p) ? p.NombreCodigo : "—";
    public string Campana(Guid? id) => id is { } g && Campanas.TryGetValue(g, out var c) ? c.NombreCampana : "—";
    public string Establecimiento(Guid? id) => id is { } g && Establecimientos.TryGetValue(g, out var e) ? e.Nombre : "—";

    public string EstablecimientoDePotrero(Guid idPotrero) =>
        Potreros.TryGetValue(idPotrero, out var p) ? Establecimiento(p.IdEstablecimiento) : "—";

    public string TipoEvento(string? id) => NombreCatalogo(Catalogos.TiposEvento, id);
    public string TipoTarea(string? id) => NombreCatalogo(Catalogos.TiposTarea, id);
    public string Cultivo(string? id) => NombreCatalogo(Catalogos.Cultivos, id);
    public string Insumo(string? id) => NombreCatalogo(Catalogos.Insumos, id);
    public string Maquinaria(string? id) => NombreCatalogo(Catalogos.Maquinaria, id);
}
