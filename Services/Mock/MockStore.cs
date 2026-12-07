using System.Text.Json;
using siga_desktop.Models;

namespace siga_desktop.Services.Mock;

/// <summary>
/// Base de datos en memoria compartida por todos los circuitos cuando <c>SigaApi:UsarMock = true</c>.
/// Replica las reglas del servidor que la UI necesita observar (auditoría, costos, baja lógica).
/// </summary>
public class MockStore
{
    public readonly object Lock = new();
    public const string PasswordDemo = "siga123";

    public List<Empresa> Empresas { get; } = [];
    public List<Usuario> Usuarios { get; } = [];
    public List<Establecimiento> Establecimientos { get; } = [];
    public List<ResponsableEstablecimiento> Responsables { get; } = [];
    public List<Potrero> Potreros { get; } = [];
    public List<Campana> Campanas { get; } = [];
    public List<Evento> Eventos { get; } = [];
    public List<Fotografia> Fotografias { get; } = [];
    public List<Tarea> Tareas { get; } = [];
    public List<EventoTarea> EventosTareas { get; } = [];
    public List<TareaInsumo> TareasInsumos { get; } = [];
    public List<TareaMaquinaria> TareasMaquinaria { get; } = [];
    public List<AuditoriaLog> Auditoria { get; } = [];
    public Dictionary<string, List<ItemCatalogo>> CatalogosData { get; } = [];

    private long _secAuditoria;

    public MockStore() => MockSeed.Cargar(this);

    public List<T> Tabla<T>() where T : class, IEntidad => ((object)(typeof(T).Name switch
    {
        nameof(Empresa) => (object)Empresas,
        nameof(Usuario) => Usuarios,
        nameof(Establecimiento) => Establecimientos,
        nameof(ResponsableEstablecimiento) => Responsables,
        nameof(Potrero) => Potreros,
        nameof(Campana) => Campanas,
        nameof(Evento) => Eventos,
        nameof(Fotografia) => Fotografias,
        nameof(Tarea) => Tareas,
        nameof(EventoTarea) => EventosTareas,
        nameof(TareaInsumo) => TareasInsumos,
        nameof(TareaMaquinaria) => TareasMaquinaria,
        _ => throw new NotSupportedException(typeof(T).Name)
    }) as List<T>)!;

    public void Auditar(Guid idUsuario, string entidad, Guid idRegistro, string accion, object? antes, object? despues,
        DateTimeOffset? fecha = null)
    {
        Auditoria.Add(new AuditoriaLog
        {
            IdAuditoria = ++_secAuditoria,
            IdUsuario = idUsuario,
            FechaHoraServidor = fecha ?? DateTimeOffset.Now,
            EntidadAfectada = entidad,
            IdRegistroAfectado = idRegistro,
            Accion = accion,
            DatosAnterioresJson = antes is null ? null : JsonSerializer.Serialize(antes, antes.GetType(), SigaApiClient.Json),
            DatosNuevosJson = despues is null ? null : JsonSerializer.Serialize(despues, despues.GetType(), SigaApiClient.Json),
            IpDispositivoOrigen = "127.0.0.1"
        });
    }

    /// <summary>Costo total = insumos + maquinaria + mano de obra (RF-16).</summary>
    public void RecalcularCosto(Guid idTarea)
    {
        var t = Tareas.FirstOrDefault(x => x.IdTarea == idTarea);
        if (t is null) return;
        t.CostoTotalCalculado =
            TareasInsumos.Where(i => i.IdTarea == idTarea && i.Estado == EstadoRegistro.Activo).Sum(i => i.CostoSubtotalInsumo)
            + TareasMaquinaria.Where(m => m.IdTarea == idTarea && m.Estado == EstadoRegistro.Activo).Sum(m => m.CostoAsociadoMaquinaria)
            + t.CostoManoObraServicio;
    }

    // ---- Resolución de tenant (RNF-05) ----

    public Guid? EmpresaDe(object e) => e switch
    {
        Empresa x => x.IdEmpresa,
        Usuario x => x.IdEmpresa,
        Establecimiento x => x.IdEmpresa,
        ResponsableEstablecimiento x => EmpresaDeEstablecimiento(x.IdEstablecimiento),
        Potrero x => EmpresaDeEstablecimiento(x.IdEstablecimiento),
        Campana x => EmpresaDePotrero(x.IdPotrero),
        Evento x => EmpresaDePotrero(x.IdPotrero),
        Tarea x => EmpresaDePotrero(x.IdPotrero),
        Fotografia x => x.IdEvento is { } ev
            ? Eventos.FirstOrDefault(e2 => e2.IdEvento == ev) is { } evt ? EmpresaDePotrero(evt.IdPotrero) : null
            : Tareas.FirstOrDefault(t => t.IdTarea == x.IdTarea) is { } tar ? EmpresaDePotrero(tar.IdPotrero) : null,
        EventoTarea x => Tareas.FirstOrDefault(t => t.IdTarea == x.IdTarea) is { } t1 ? EmpresaDePotrero(t1.IdPotrero) : null,
        TareaInsumo x => Tareas.FirstOrDefault(t => t.IdTarea == x.IdTarea) is { } t2 ? EmpresaDePotrero(t2.IdPotrero) : null,
        TareaMaquinaria x => Tareas.FirstOrDefault(t => t.IdTarea == x.IdTarea) is { } t3 ? EmpresaDePotrero(t3.IdPotrero) : null,
        _ => null
    };

    public Guid? EmpresaDeEstablecimiento(Guid id) => Establecimientos.FirstOrDefault(e => e.IdEstablecimiento == id)?.IdEmpresa;

    public Guid? EmpresaDePotrero(Guid id) =>
        Potreros.FirstOrDefault(p => p.IdPotrero == id) is { } p ? EmpresaDeEstablecimiento(p.IdEstablecimiento) : null;

    public static T Clonar<T>(T obj) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, SigaApiClient.Json), SigaApiClient.Json)!;
}
