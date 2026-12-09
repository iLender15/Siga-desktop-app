using System.ComponentModel.DataAnnotations;

namespace siga_desktop.Models;

public static class RutasCatalogo
{
    public const string Cultivos = "cultivos";
    public const string TiposEvento = "tipos-evento";
    public const string TiposTarea = "tipos-tarea";
    public const string Insumos = "insumos";
    public const string Maquinarias = "maquinarias";
}

public sealed record CatalogoResponse(Guid Id, string Nombre, string? Descripcion, string Estado);

public sealed record TipoEventoResponse(Guid Id, string Nombre, string Categoria, string? Descripcion, string Estado);

public sealed record InsumoResponse(
    Guid Id, Guid? IdEmpresa, bool EsGlobal, string Nombre, string? Descripcion, string Tipo, string? PrincipioActivo,
    string UnidadMedida, decimal? PrecioReferencia, string Estado);

public sealed record MaquinariaResponse(
    Guid Id, Guid? IdEmpresa, bool EsGlobal, string Nombre, string? Descripcion, string Tipo, string? MarcaModelo,
    string UnidadCobro, decimal? CostoReferencia, string Estado);

/// <summary>
/// Modelo de edición común a todos los catálogos. Sólo se envían los campos que corresponden a cada uno
/// (la API ignora los demás al deserializar).
/// </summary>
public sealed class GuardarCatalogoModelo
{
    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(150)] public string Nombre { get; set; } = "";
    [StringLength(2000)] public string? Descripcion { get; set; }
    public string? Estado { get; set; }

    // Tipos de evento
    public string? Categoria { get; set; }

    // Insumos / maquinaria
    public string? Tipo { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? UnidadMedida { get; set; }
    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "Importe inválido")] public decimal? PrecioReferencia { get; set; }
    public string? MarcaModelo { get; set; }
    public string? UnidadCobro { get; set; }
    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "Importe inválido")] public decimal? CostoReferencia { get; set; }
}

public sealed class FiltroCatalogo : FiltroPaginado
{
    public string? Texto { get; set; }
    public bool IncluirInactivos { get; set; }
    public string? Categoria { get; set; }
    public string? Tipo { get; set; }
    public bool? Propios { get; set; }
}
