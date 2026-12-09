using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace siga_desktop.Models;

// ---------------- Campañas ----------------

public sealed record CampanaResponse(
    Guid IdCampana, Guid IdPotrero, string NombrePotrero, Guid IdEstablecimiento, string NombreEstablecimiento,
    Guid IdCultivo, string NombreCultivo, string NombreCampana, DateOnly FechaInicioPreparacion, DateOnly? FechaFinCierre,
    string EstadoCampana, string EstadoRegistro, Guid? IdRegistroSustituto, int CantidadEventos, int CantidadTareas,
    int TareasRealizadas, decimal CostoAcumulado);

public sealed class GuardarCampanaModelo
{
    public Guid IdPotrero { get; set; }
    public Guid IdCultivo { get; set; }
    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(255)] public string NombreCampana { get; set; } = "";
    [Required(ErrorMessage = "Indique el inicio")] public DateOnly? FechaInicioPreparacion { get; set; } = Hora.Hoy;
    /// <summary>Alta: fin estimado. Modificación: fin estimado o real.</summary>
    public DateOnly? FechaFin { get; set; }
    public string? EstadoInicial { get; set; }
}

public sealed record CrearCampanaRequest(Guid IdPotrero, Guid IdCultivo, string NombreCampana, DateOnly? FechaInicioPreparacion, DateOnly? FechaFinEstimada, string? EstadoInicial);

public sealed record ActualizarCampanaRequest(Guid IdCultivo, string NombreCampana, DateOnly? FechaInicioPreparacion, DateOnly? FechaFinCierre);

public sealed record FinalizarCampanaRequest(DateOnly? FechaFinCierre);

public sealed class FiltroCampanas : FiltroPaginadoConFechas
{
    public Guid? IdEstablecimiento { get; set; }
    public Guid? IdPotrero { get; set; }
    public Guid? IdCultivo { get; set; }
    public string? EstadoCampana { get; set; }
    public bool IncluirNoVigentes { get; set; }
}

// ---------------- Fotografías ----------------

public sealed record FotografiaResponse(
    Guid IdFotografia, Guid? IdEvento, Guid? IdTarea, string UrlArchivo, string HashSha256, Guid IdUsuarioAutor,
    string NombreAutor, DateTimeOffset FechaHoraCaptura, CoordenadaDto? Ubicacion, string EstadoRegistro);

public sealed class FiltroFotografias : FiltroPaginado
{
    public Guid? IdEvento { get; set; }
    public Guid? IdTarea { get; set; }
    public Guid? IdUsuarioAutor { get; set; }
}

// ---------------- Eventos ----------------

/// <summary>Datos de un evento para el alta o la sustitución (RF-11, HU-08).</summary>
public sealed class DatosEventoModelo
{
    public Guid IdCampana { get; set; }
    public Guid IdPotrero { get; set; }
    public Guid IdTipoEvento { get; set; }
    [StringLength(255)] public string? SubtipoAgente { get; set; }
    public string Severidad { get; set; } = Severidades.Media;
    public DateTimeOffset? FechaHoraOcurrencia { get; set; } = Hora.AhoraMinutos;
    public CoordenadaDto? Ubicacion { get; set; }
    [StringLength(4000)] public string? Descripcion { get; set; }
}

public sealed record EventoResponse(
    Guid IdEvento, Guid IdCampana, string NombreCampana, Guid IdPotrero, string NombrePotrero, Guid IdEstablecimiento,
    string NombreEstablecimiento, Guid IdTipoEvento, string TipoEvento, string CategoriaEvento, string? SubtipoAgente,
    string Severidad, DateTimeOffset FechaHoraOcurrencia, DateTimeOffset FechaHoraSincronizacion, CoordenadaDto? Ubicacion,
    string? Descripcion, Guid IdUsuarioRegistro, string NombreUsuarioRegistro, string EstadoResolucion, string EstadoRegistro,
    Guid? IdRegistroSustituto, int CantidadFotografias, int CantidadTareas);

public sealed record TareaVinculadaResponse(
    Guid IdTarea, string TipoTarea, string EstadoTarea, string EstadoRegistro, DateOnly FechaProgramada,
    DateTimeOffset? FechaHoraRealizacion, string? NombreEjecutor, string? SolucionoProblema,
    DateTimeOffset? FechaHoraComprobacion, double? TiempoTranscurridoHoras);

public sealed record EventoDetalleResponse(
    EventoResponse Evento, List<FotografiaResponse> Fotografias, List<TareaVinculadaResponse> Tareas, List<Guid> VersionesAnteriores);

public sealed class FiltroEventos : FiltroPaginadoConFechas
{
    public Guid? IdEstablecimiento { get; set; }
    public Guid? IdPotrero { get; set; }
    public Guid? IdCampana { get; set; }
    public Guid? IdTipoEvento { get; set; }
    public string? Categoria { get; set; }
    public string? Severidad { get; set; }
    public string? EstadoResolucion { get; set; }
    public Guid? IdUsuarioRegistro { get; set; }
    public bool IncluirNoVigentes { get; set; }
}

// ---------------- Tareas ----------------

public sealed class DatosTareaModelo
{
    public Guid IdCampana { get; set; }
    public Guid IdTipoTarea { get; set; }
    [StringLength(4000)] public string? Descripcion { get; set; }
    public Guid? IdUsuarioEjecutor { get; set; }
    [Required(ErrorMessage = "Indique la fecha programada")] public DateOnly? FechaProgramada { get; set; } = Hora.Hoy;
    public List<Guid> IdEventosOrigen { get; set; } = [];
}

public sealed record AsignarTareaRequest(Guid IdUsuarioEjecutor, DateOnly? FechaProgramada);

public sealed class InsumoEjecucionRequest
{
    public Guid? IdTareaInsumo { get; set; }
    public Guid IdInsumo { get; set; }
    public double? CantidadUtilizada { get; set; }
    public string? UnidadMedida { get; set; }
    public double? DosisPorHa { get; set; }
    public decimal? CostoUnitario { get; set; }
}

public sealed class MaquinariaEjecucionRequest
{
    public Guid? IdTareaMaquinaria { get; set; }
    public Guid IdMaquinaria { get; set; }
    public double? HorasHectareasTrabajadas { get; set; }
    public decimal? CostoAsociado { get; set; }
}

public sealed class RegistrarEjecucionRequest
{
    public DateTimeOffset? FechaHoraInicio { get; set; }
    public DateTimeOffset? FechaHoraRealizacion { get; set; }
    public decimal CostoManoObraServicio { get; set; }
    public List<InsumoEjecucionRequest> Insumos { get; set; } = [];
    public List<MaquinariaEjecucionRequest> Maquinarias { get; set; } = [];
    public Guid? IdUsuarioEjecutor { get; set; }
}

public sealed record VincularEventosRequest(List<Guid> IdEventos);

public sealed class RegistrarEvaluacionRequest
{
    public Guid IdEvento { get; set; }
    public string SolucionoProblema { get; set; } = ResultadosEvaluacion.Totalmente;
    public DateTimeOffset? FechaHoraComprobacion { get; set; } = Hora.AhoraMinutos;
    [StringLength(4000)] public string? Observaciones { get; set; }
}

public sealed class SustituirTareaRequest
{
    public Guid? IdTareaNueva { get; set; }
    public Guid IdTipoTarea { get; set; }
    public string? Descripcion { get; set; }
    public Guid? IdUsuarioEjecutor { get; set; }
    public DateOnly? FechaProgramada { get; set; }
    public RegistrarEjecucionRequest? Ejecucion { get; set; }
}

public sealed record TareaResponse(
    Guid IdTarea, Guid IdCampana, string NombreCampana, Guid IdPotrero, string NombrePotrero, Guid IdEstablecimiento,
    string NombreEstablecimiento, Guid IdTipoTarea, string TipoTarea, string? Descripcion, Guid IdUsuarioCreador,
    string NombreUsuarioCreador, Guid? IdUsuarioEjecutor, string? NombreUsuarioEjecutor, bool EsContratista,
    DateOnly FechaProgramada, DateTimeOffset? FechaHoraInicio, DateTimeOffset? FechaHoraRealizacion,
    decimal CostoManoObraServicio, decimal CostoInsumos, decimal CostoMaquinaria, decimal CostoTotalCalculado,
    string EstadoTarea, string EstadoRegistro, Guid? IdRegistroSustituto, int CantidadEventosOrigen);

public sealed record InsumoAplicadoResponse(
    Guid IdTareaInsumo, Guid IdInsumo, string Insumo, string TipoInsumo, double CantidadUtilizada, string UnidadMedida,
    double DosisPorHa, decimal CostoUnitarioMomento, decimal CostoSubtotalInsumo);

public sealed record MaquinariaUtilizadaResponse(
    Guid IdTareaMaquinaria, Guid IdMaquinaria, string Maquinaria, string TipoMaquinaria, string UnidadCobro,
    double HorasHectareasTrabajadas, decimal CostoAsociadoMaquinaria);

public sealed record EventoOrigenResponse(
    Guid IdEventoTarea, Guid IdEvento, string TipoEvento, string? SubtipoAgente, string Severidad,
    DateTimeOffset FechaHoraOcurrencia, string EstadoResolucion, string? SolucionoProblema,
    DateTimeOffset? FechaHoraComprobacion, double? TiempoTranscurridoHoras, string? NombreEvaluador, string? ObservacionesResultado);

public sealed record TareaDetalleResponse(
    TareaResponse Tarea, List<InsumoAplicadoResponse> Insumos, List<MaquinariaUtilizadaResponse> Maquinarias,
    List<EventoOrigenResponse> EventosOrigen, List<FotografiaResponse> Fotografias, List<Guid> VersionesAnteriores);

public sealed record EvaluacionResponse(
    Guid IdEventoTarea, Guid IdEvento, Guid IdTarea, string SolucionoProblema, DateTimeOffset FechaHoraComprobacion,
    double TiempoTranscurridoHoras, double HorasDesdeDeteccion, Guid IdUsuarioEvaluador, string? Observaciones,
    string EstadoResolucionEvento);

public sealed class FiltroTareas : FiltroPaginadoConFechas
{
    public Guid? IdEstablecimiento { get; set; }
    public Guid? IdPotrero { get; set; }
    public Guid? IdCampana { get; set; }
    public Guid? IdTipoTarea { get; set; }
    public string? EstadoTarea { get; set; }
    public Guid? IdUsuarioEjecutor { get; set; }
    public bool AsignadasAMi { get; set; }
    public bool? EsContratista { get; set; }
    public bool IncluirNoVigentes { get; set; }
}

// ---------------- Auditoría ----------------

public sealed record AuditoriaResponse(
    Guid IdAuditoria, DateTimeOffset FechaHoraServidor, Guid IdUsuario, string NombreUsuario, string EntidadAfectada,
    Guid IdRegistroAfectado, string Accion, JsonElement? DatosAnteriores, JsonElement? DatosNuevos, string? IpDispositivoOrigen);

public sealed class FiltroAuditoria : FiltroPaginadoConFechas
{
    public string? Entidad { get; set; }
    public Guid? IdRegistro { get; set; }
    public Guid? IdUsuario { get; set; }
    public string? Accion { get; set; }
}
