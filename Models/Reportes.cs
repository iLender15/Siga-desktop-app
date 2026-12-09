namespace siga_desktop.Models;

// Contratos de /api/reportes (RF-20 a RF-25, HU-09).

public class FiltroReporte : FiltroPaginadoConFechas
{
    public Guid? IdEmpresa { get; set; }
    public Guid? IdEstablecimiento { get; set; }
    public Guid? IdPotrero { get; set; }
    public Guid? IdCampana { get; set; }
    public string? Categoria { get; set; }
    public Guid? IdTipoEvento { get; set; }
    public Guid? IdUsuarioRegistro { get; set; }
    /// <summary>Trazabilidad: sólo eventos con tareas.</summary>
    public bool? SoloConTareas { get; set; }
    /// <summary>Zonas: "potrero" o "celda".</summary>
    public string? Agrupacion { get; set; }
    public int? TamanoCeldaMetros { get; set; }

    /// <summary>Copia independiente (los reportes trabajan sobre una instantánea de los filtros).</summary>
    public FiltroReporte Clonar() => (FiltroReporte)MemberwiseClone();
}

// 1. Línea de tiempo
public sealed record ItemLineaTiempo(
    string Tipo, Guid Id, DateTimeOffset Fecha, string Titulo, string? Detalle, string? Estado, Guid? IdUsuario,
    string? NombreUsuario, Guid? IdRelacionado, double? Latitud, double? Longitud, decimal? Costo);

public sealed record LineaTiempoResponse(CampanaResponse Campana, PaginaResultado<ItemLineaTiempo> Items);

// 2. Eventos por ubicación
public sealed record ReporteEventosFila(
    Guid IdEstablecimiento, string Establecimiento, Guid IdPotrero, string Potrero, Guid IdCampana, string Campana,
    Guid IdTipoEvento, string TipoEvento, string Categoria, int Cantidad, int CantidadSeveridadAltaOCritica,
    DateTimeOffset PrimeraOcurrencia, DateTimeOffset UltimaOcurrencia);

public sealed record TotalPorTipoEvento(string TipoEvento, string Categoria, int Cantidad);

public sealed record ReporteEventosResponse(PaginaResultado<ReporteEventosFila> Detalle, List<TotalPorTipoEvento> TotalesPorTipo);

// 3. Quién registró
public sealed record RegistroEventoFila(
    Guid IdEvento, DateTimeOffset FechaHoraOcurrencia, DateTimeOffset FechaHoraSincronizacion, string TipoEvento, string Categoria,
    string? SubtipoAgente, string Severidad, string EstadoResolucion, string Establecimiento, string Potrero, string Campana,
    Guid IdUsuarioRegistro, string UsuarioRegistro, string EmailUsuario, string RolUsuario);

public sealed record TotalPorUsuario(Guid IdUsuario, string Usuario, string Rol, int Cantidad, int Biologicos, int Climaticos);

public sealed record ReporteRegistrosResponse(PaginaResultado<RegistroEventoFila> Detalle, List<TotalPorUsuario> TotalesPorUsuario);

// 4. Trazabilidad
public sealed record InsumoUsadoFila(string Insumo, double Cantidad, string UnidadMedida, double DosisPorHa, decimal Subtotal);

public sealed record MaquinariaUsadaFila(string Maquinaria, double HorasHectareas, decimal Costo);

public sealed record TareaRespuestaFila(
    Guid IdTarea, string TipoTarea, string EstadoTarea, DateOnly FechaProgramada, DateTimeOffset? FechaHoraRealizacion,
    string? Ejecutor, bool EsContratista, decimal CostoTotal, string? SolucionoProblema, double? TiempoTranscurridoHoras,
    List<InsumoUsadoFila> Insumos, List<MaquinariaUsadaFila> Maquinarias);

public sealed record TrazabilidadEventoFila(
    Guid IdEvento, DateTimeOffset FechaHoraOcurrencia, string TipoEvento, string Categoria, string? SubtipoAgente,
    string Severidad, string EstadoResolucion, string Establecimiento, string Potrero, string Campana, List<TareaRespuestaFila> Tareas);

// 5. Insumos y maquinaria
public sealed record UsoInsumoFila(Guid IdInsumo, string Insumo, string Tipo, string UnidadMedida, double CantidadTotal, decimal CostoTotal, int CantidadTareas);

public sealed record UsoMaquinariaFila(Guid IdMaquinaria, string Maquinaria, string Tipo, string UnidadCobro, double HorasHectareasTotales, decimal CostoTotal, int CantidadTareas);

public sealed record ReporteRecursosResponse(List<UsoInsumoFila> Insumos, List<UsoMaquinariaFila> Maquinarias);

// 6. Costos
public sealed record CostoTareaFila(
    Guid IdTarea, string TipoTarea, DateTimeOffset? FechaHoraRealizacion, string? Ejecutor, bool EsContratista,
    decimal CostoManoObra, decimal CostoInsumos, decimal CostoMaquinaria, decimal CostoTotal);

public sealed record CostoConceptoFila(string Concepto, int CantidadTareas, decimal Costo);

public sealed record CostosCampanaResponse(
    CampanaResponse Campana, decimal CostoTotal, decimal CostoInsumos, decimal CostoMaquinaria, decimal CostoManoObraInterna,
    decimal CostoContratistas, int TareasRealizadas, double SuperficieHa, decimal? CostoPorHectarea,
    List<CostoConceptoFila> PorTipoTarea, List<CostoConceptoFila> PorInsumo, List<CostoConceptoFila> PorMaquinaria,
    List<CostoTareaFila> Tareas);

public sealed record CostoCampanaFila(
    Guid IdCampana, string Campana, string Cultivo, string EstadoCampana, Guid IdPotrero, string Potrero, string Establecimiento,
    DateOnly FechaInicioPreparacion, DateOnly? FechaFinCierre, double SuperficieHa, int TareasRealizadas, decimal CostoInsumos,
    decimal CostoMaquinaria, decimal CostoManoObraInterna, decimal CostoContratistas, decimal CostoTotal);

// 7. Eficacia
public sealed record EficaciaTratamientoFila(
    string TipoEvento, string Categoria, string Agente, string TipoTarea, string Insumos, int Evaluaciones, int Totalmente,
    int Parcialmente, int NoSoluciono, double PorcentajeExito, double IndiceEficacia, double? PromedioHorasResolucion,
    double? MinimoHorasResolucion, double? PromedioHorasDesdeDeteccion, decimal? CostoPromedio);

// 8. Zonas
public sealed record ZonaPotreroFila(
    Guid IdPotrero, string Potrero, Guid IdEstablecimiento, string Establecimiento, double SuperficieHa, int CantidadEventos,
    int EventosBiologicos, int EventosClimaticos, int CampanasAfectadas, double? EventosPorHectarea, string? TipoMasFrecuente,
    DateTimeOffset UltimoEvento, double? Latitud, double? Longitud);

public sealed record ZonaCeldaFila(
    double Latitud, double Longitud, int CantidadEventos, int EventosBiologicos, int EventosClimaticos, int PotrerosAfectados,
    string? TipoMasFrecuente, DateTimeOffset UltimoEvento);

public sealed record ZonasProblematicasResponse(
    string Agrupacion, int? TamanoCeldaMetros, PaginaResultado<ZonaPotreroFila>? Potreros, PaginaResultado<ZonaCeldaFila>? Celdas);
