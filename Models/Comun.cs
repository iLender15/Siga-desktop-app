using System.Text.Json.Serialization;

namespace siga_desktop.Models;

/// <summary>Página de resultados de la API: <c>{ items, pagina, tamano, totalItems, totalPaginas }</c>.</summary>
public sealed record PaginaResultado<T>(List<T> Items, int Pagina, int Tamano, int TotalItems, int TotalPaginas)
{
    public static PaginaResultado<T> Vacia() => new([], 1, 20, 0, 0);
}

/// <summary>Coordenada WGS 84.</summary>
public sealed class CoordenadaDto
{
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    public static CoordenadaDto? De(double? lat, double? lng) =>
        lat is null || lng is null ? null : new CoordenadaDto { Latitud = lat, Longitud = lng };

    public override string ToString() => Latitud is null ? "—" : $"{Latitud:F5}, {Longitud:F5}";
}

/// <summary>GeoJSON Polygon: coordenadas [[[longitud, latitud], ...]] con anillos cerrados.</summary>
public sealed class PoligonoGeoJsonDto
{
    public string Type { get; set; } = "Polygon";
    public double[][][] Coordinates { get; set; } = [];
}

/// <summary>Roles del sistema (columna usuario.rol de la API).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Rol>))]
public enum Rol
{
    SuperAdmin,
    AdminEmpresa,
    Ingeniero,
    Operario,
    Contratista
}

public static class Roles
{
    public static readonly Rol[] Administradores = [Rol.SuperAdmin, Rol.AdminEmpresa];
    public static readonly Rol[] Gestion = [Rol.AdminEmpresa, Rol.Ingeniero];
    public static readonly Rol[] PersonalEmpresa = [Rol.AdminEmpresa, Rol.Ingeniero, Rol.Operario];
    public static readonly Rol[] Lectura = [Rol.SuperAdmin, Rol.AdminEmpresa, Rol.Ingeniero, Rol.Operario];
    public static readonly Rol[] Campo = [Rol.AdminEmpresa, Rol.Ingeniero, Rol.Operario, Rol.Contratista];
    public static readonly Rol[] Reportes = [Rol.SuperAdmin, Rol.AdminEmpresa, Rol.Ingeniero];

    /// <summary>Roles que pueden ser ejecutores de tareas.</summary>
    public static readonly Rol[] Ejecutores = [Rol.Operario, Rol.Contratista, Rol.Ingeniero];

    public static string Texto(this Rol r) => r switch
    {
        Rol.SuperAdmin => "Administrador General",
        Rol.AdminEmpresa => "Administrador de Empresa",
        Rol.Ingeniero => "Ingeniero Agrónomo",
        Rol.Operario => "Operario de Campo",
        Rol.Contratista => "Contratista Externo",
        _ => r.ToString()
    };

    public static string TextoRol(string? rol) => Enum.TryParse<Rol>(rol, out var r) ? r.Texto() : rol ?? "—";
}

// Valores de texto exactos de la API (columnas de estado).

public static class EstadosRegistro
{
    public const string Activo = "Activo";
    public const string Inactivo = "Inactivo";
    public const string Sustituido = "Sustituido";
}

public static class EstadosCampana
{
    public const string Planificada = "Planificada";
    public const string EnCurso = "En Curso";
    public const string Finalizada = "Finalizada";
    public const string Cancelada = "Cancelada";
    public static readonly string[] Todos = [Planificada, EnCurso, Finalizada, Cancelada];
}

public static class EstadosTarea
{
    public const string Pendiente = "Pendiente";
    public const string Realizada = "Realizada";
    public const string Cancelada = "Cancelada";
    public static readonly string[] Todos = [Pendiente, Realizada, Cancelada];
}

public static class EstadosResolucion
{
    public const string Pendiente = "Pendiente";
    public const string EnTratamiento = "En Tratamiento";
    public const string Resuelto = "Resuelto";
    public const string ParcialmenteResuelto = "Parcialmente Resuelto";
    public const string NoResuelto = "No Resuelto";
    public static readonly string[] Todos = [Pendiente, EnTratamiento, Resuelto, ParcialmenteResuelto, NoResuelto];
}

public static class Severidades
{
    public const string Baja = "Baja";
    public const string Media = "Media";
    public const string Alta = "Alta";
    public const string Critica = "Critica";
    public static readonly string[] Todas = [Baja, Media, Alta, Critica];
    public static string Texto(string s) => s == Critica ? "Crítica" : s;
}

public static class ResultadosEvaluacion
{
    public const string Totalmente = "Totalmente";
    public const string Parcialmente = "Parcialmente";
    public const string No = "No";
    public static readonly string[] Todos = [Totalmente, Parcialmente, No];
}

public static class CategoriasEvento
{
    public const string Biologico = "Biologico";
    public const string Climatico = "Climatico";
    public static readonly string[] Todas = [Biologico, Climatico];
    public static string Texto(string? c) => c switch { Biologico => "Biológico", Climatico => "Climático", _ => c ?? "—" };
}

public static class UnidadesCobro
{
    public const string Hora = "Hora";
    public const string Hectarea = "Hectarea";
    public static string Texto(string? u) => u == Hectarea ? "ha" : u == Hora ? "h" : u ?? "";
}

public static class TiposInsumo
{
    public static readonly string[] Validos = ["Herbicida", "Insecticida", "Fungicida", "Fertilizante", "Semilla", "Coadyuvante", "Otro"];
}

public static class TiposMaquinaria
{
    public static readonly string[] Validos = ["Tractor", "Pulverizadora", "Sembradora", "Cosechadora", "Fertilizadora", "Equipo de riego", "Implemento", "Otro"];
}

public static class AccionesAuditoria
{
    public static readonly string[] Todas = ["INSERT", "UPDATE", "CAMBIO_ESTADO", "DELETE_LOGICO", "SUSTITUCION"];

    public static string Texto(string a) => a switch
    {
        "INSERT" => "Alta",
        "UPDATE" => "Modificación",
        "CAMBIO_ESTADO" => "Cambio de estado",
        "DELETE_LOGICO" => "Baja lógica",
        "SUSTITUCION" => "Sustitución",
        _ => a
    };
}

/// <summary>Filtro de paginación base (query string <c>pagina</c>, <c>tamano</c>).</summary>
public class FiltroPaginado
{
    public const int TamanoMaximo = 100;
    public int Pagina { get; set; } = 1;
    public int Tamano { get; set; } = 20;
}

public class FiltroPaginadoConFechas : FiltroPaginado
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
}
