using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace siga_desktop.Models;

/// <summary>Ruta REST del recurso en la API central (relativa a la BaseUrl).</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RecursoAttribute(string ruta) : Attribute
{
    public string Ruta { get; } = ruta;
}

/// <summary>
/// Contrato base de toda entidad de negocio (Sección 10.4 - EntidadAuditable).
/// El servidor nunca borra físicamente: sólo cambia <see cref="Estado"/>.
/// </summary>
public interface IEntidad
{
    [JsonIgnore] Guid Id { get; set; }
    EstadoRegistro Estado { get; set; }
}

[Recurso("empresas")]
public class Empresa : IEntidad
{
    public Guid IdEmpresa { get; set; }
    [Required(ErrorMessage = "La razón social es obligatoria")] public string RazonSocial { get; set; } = "";
    public string? NombreComercial { get; set; }
    [Required(ErrorMessage = "El RUT es obligatorio")] public string RutIdentificacion { get; set; } = "";
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public DateTimeOffset FechaAlta { get; set; } = DateTimeOffset.Now;

    [JsonIgnore] public Guid Id { get => IdEmpresa; set => IdEmpresa = value; }
}

[Recurso("usuarios")]
public class Usuario : IEntidad
{
    public Guid IdUsuario { get; set; }
    public Guid? IdEmpresa { get; set; }
    [Required(ErrorMessage = "El nombre es obligatorio")] public string NombreCompleto { get; set; } = "";
    [Required, EmailAddress(ErrorMessage = "Email inválido")] public string Email { get; set; } = "";
    public string? Telefono { get; set; }
    public List<Rol> Roles { get; set; } = [];
    public bool EsExterno { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdUsuario; set => IdUsuario = value; }
}

[Recurso("establecimientos")]
public class Establecimiento : IEntidad
{
    public Guid IdEstablecimiento { get; set; }
    public Guid IdEmpresa { get; set; }
    [Required(ErrorMessage = "El nombre es obligatorio")] public string Nombre { get; set; } = "";
    public string? UbicacionDescripcion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    [Range(0.01, 1_000_000, ErrorMessage = "La superficie debe ser mayor a 0")] public double SuperficieTotalHa { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public Guid? IdRegistroSustituto { get; set; }

    [JsonIgnore] public Guid Id { get => IdEstablecimiento; set => IdEstablecimiento = value; }
}

[Recurso("responsables-establecimiento")]
public class ResponsableEstablecimiento : IEntidad
{
    public Guid IdResponsable { get; set; }
    public Guid IdEstablecimiento { get; set; }
    public Guid IdUsuario { get; set; }
    [Required] public string RolAsignado { get; set; } = "";
    public DateOnly FechaDesde { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? FechaHasta { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdResponsable; set => IdResponsable = value; }
}

[Recurso("potreros")]
public class Potrero : IEntidad
{
    public Guid IdPotrero { get; set; }
    public Guid IdEstablecimiento { get; set; }
    [Required(ErrorMessage = "El código es obligatorio")] public string NombreCodigo { get; set; } = "";
    /// <summary>Polígono de límites en GeoJSON (RF-07).</summary>
    public string? PoligonoLimites { get; set; }
    [Range(0.01, 1_000_000, ErrorMessage = "La superficie debe ser mayor a 0")] public double SuperficieHa { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public Guid? IdRegistroSustituto { get; set; }

    [JsonIgnore] public Guid Id { get => IdPotrero; set => IdPotrero = value; }
}

[Recurso("campanas")]
public class Campana : IEntidad
{
    public Guid IdCampana { get; set; }
    public Guid IdPotrero { get; set; }
    [Required(ErrorMessage = "Seleccione un cultivo")] public string IdCultivo { get; set; } = "";
    [Required(ErrorMessage = "El nombre es obligatorio")] public string NombreCampana { get; set; } = "";
    public DateOnly FechaInicio { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly? FechaFin { get; set; }
    public EstadoCampana EstadoCampana { get; set; } = EstadoCampana.Planificada;
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public Guid? IdRegistroSustituto { get; set; }

    [JsonIgnore] public Guid Id { get => IdCampana; set => IdCampana = value; }
}

[Recurso("eventos")]
public class Evento : IEntidad
{
    public Guid IdEvento { get; set; }
    public Guid IdCampana { get; set; }
    public Guid IdPotrero { get; set; }
    public string IdTipoEvento { get; set; } = "";
    public string? SubtipoAgente { get; set; }
    public DateTimeOffset FechaHoraOcurrencia { get; set; }
    public DateTimeOffset? FechaHoraSincronizacion { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public Severidad Severidad { get; set; }
    public string? Descripcion { get; set; }
    public Guid IdUsuarioRegistro { get; set; }
    public EstadoResolucion EstadoResolucion { get; set; } = EstadoResolucion.Abierto;
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public Guid? IdRegistroSustituto { get; set; }

    [JsonIgnore] public Guid Id { get => IdEvento; set => IdEvento = value; }
}

[Recurso("fotografias")]
public class Fotografia : IEntidad
{
    public Guid IdFotografia { get; set; }
    public Guid? IdEvento { get; set; }
    public Guid? IdTarea { get; set; }
    public string UrlAlmacenamiento { get; set; } = "";
    public string HashIntegridadSha256 { get; set; } = "";
    public Guid IdUsuarioAutor { get; set; }
    public DateTimeOffset FechaHoraCaptura { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdFotografia; set => IdFotografia = value; }
}

[Recurso("tareas")]
public class Tarea : IEntidad
{
    public Guid IdTarea { get; set; }
    public Guid IdCampana { get; set; }
    public Guid IdPotrero { get; set; }
    [Required(ErrorMessage = "Seleccione el tipo de tarea")] public string IdTipoTarea { get; set; } = "";
    public string? Instrucciones { get; set; }
    public Guid IdUsuarioCreador { get; set; }
    public Guid? IdUsuarioEjecutor { get; set; }
    public bool EsContratista { get; set; }
    public DateOnly? FechaProgramada { get; set; }
    public DateTimeOffset? FechaHoraInicio { get; set; }
    public DateTimeOffset? FechaHoraRealizacion { get; set; }
    public decimal CostoManoObraServicio { get; set; }
    /// <summary>Calculado por el servidor: insumos + maquinaria + mano de obra (RF-16).</summary>
    public decimal CostoTotalCalculado { get; set; }
    public EstadoTarea EstadoTarea { get; set; } = EstadoTarea.Pendiente;
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;
    public Guid? IdRegistroSustituto { get; set; }

    [JsonIgnore] public Guid Id { get => IdTarea; set => IdTarea = value; }
}

[Recurso("eventos-tareas")]
public class EventoTarea : IEntidad
{
    public Guid IdEventoTarea { get; set; }
    public Guid IdEvento { get; set; }
    public Guid IdTarea { get; set; }
    public SolucionoProblema? SolucionoProblema { get; set; }
    public DateTimeOffset? FechaHoraComprobacion { get; set; }
    /// <summary>Calculado por el servidor (RN-08).</summary>
    public double? TiempoTranscurridoHoras { get; set; }
    public Guid? IdUsuarioEvaluador { get; set; }
    public string? ObservacionesResultado { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdEventoTarea; set => IdEventoTarea = value; }
}

[Recurso("tareas-insumos")]
public class TareaInsumo : IEntidad
{
    public Guid IdTareaInsumo { get; set; }
    public Guid IdTarea { get; set; }
    public string IdInsumo { get; set; } = "";
    public double CantidadUtilizada { get; set; }
    public string UnidadMedida { get; set; } = "";
    public double? DosisPorHa { get; set; }
    public decimal CostoUnitarioMomento { get; set; }
    public decimal CostoSubtotalInsumo { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdTareaInsumo; set => IdTareaInsumo = value; }
}

[Recurso("tareas-maquinaria")]
public class TareaMaquinaria : IEntidad
{
    public Guid IdTareaMaquinaria { get; set; }
    public Guid IdTarea { get; set; }
    public string IdMaquinaria { get; set; } = "";
    public double HorasHectareasTrabajadas { get; set; }
    public decimal CostoAsociadoMaquinaria { get; set; }
    public EstadoRegistro Estado { get; set; } = EstadoRegistro.Activo;

    [JsonIgnore] public Guid Id { get => IdTareaMaquinaria; set => IdTareaMaquinaria = value; }
}

public class AuditoriaLog
{
    public long IdAuditoria { get; set; }
    public Guid IdUsuario { get; set; }
    public DateTimeOffset FechaHoraServidor { get; set; }
    public string EntidadAfectada { get; set; } = "";
    public Guid IdRegistroAfectado { get; set; }
    public string Accion { get; set; } = "";
    public string? DatosAnterioresJson { get; set; }
    public string? DatosNuevosJson { get; set; }
    public string? IpDispositivoOrigen { get; set; }
}

/// <summary>Ítem genérico de catálogo (cultivos, tipos de evento/tarea, insumos, maquinaria).</summary>
public class ItemCatalogo
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Categoria { get; set; }
    public string? UnidadMedida { get; set; }
    public decimal? CostoReferencia { get; set; }
}

public static class Catalogos
{
    public const string Cultivos = "cultivos";
    public const string TiposEvento = "tipos-evento";
    public const string TiposTarea = "tipos-tarea";
    public const string Insumos = "insumos";
    public const string Maquinaria = "maquinaria";
}
