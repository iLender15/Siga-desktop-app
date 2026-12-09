using System.ComponentModel.DataAnnotations;

namespace siga_desktop.Models;

// ---------------- Autenticación ----------------

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Ingrese su email"), EmailAddress(ErrorMessage = "Email inválido")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Ingrese su contraseña")]
    public string Password { get; set; } = "";
}

public sealed record LoginResponse(
    string AccessToken, DateTimeOffset ExpiraEnUtc, string RefreshToken, DateTimeOffset RefreshExpiraEnUtc,
    Guid IdUsuario, string Nombre, Rol Rol, Guid? IdEmpresa);

public sealed record RefreshRequest(string RefreshToken);

public sealed class CambiarPasswordRequest
{
    [Required(ErrorMessage = "Ingrese la contraseña actual")] public string PasswordActual { get; set; } = "";

    [Required(ErrorMessage = "Ingrese la nueva contraseña"), StringLength(128, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres")]
    public string PasswordNueva { get; set; } = "";
}

public sealed record PerfilResponse(
    Guid IdUsuario, string NombreCompleto, string Email, Rol Rol, bool EsExterno,
    Guid? IdEmpresa, string? NombreEmpresa, List<Guid>? EstablecimientosPermitidos);

// ---------------- Empresas ----------------

public sealed record EmpresaResponse(
    Guid IdEmpresa, string RazonSocial, string? NombreComercial, string? RutIdentificacion, string Estado,
    DateTimeOffset FechaAlta, int CantidadEstablecimientos, int CantidadUsuarios);

public sealed class GuardarEmpresaRequest
{
    [Required(ErrorMessage = "La razón social es obligatoria"), StringLength(255)] public string RazonSocial { get; set; } = "";
    [StringLength(255)] public string? NombreComercial { get; set; }
    [StringLength(50)] public string? RutIdentificacion { get; set; }
    public string? Estado { get; set; }
}

public sealed class FiltroEmpresas : FiltroPaginado
{
    public string? Texto { get; set; }
    public string? Estado { get; set; }
}

// ---------------- Usuarios ----------------

public sealed record UsuarioResponse(
    Guid IdUsuario, Guid? IdEmpresa, string? NombreEmpresa, string NombreCompleto, string Email, string? Telefono,
    Rol Rol, bool EsExterno, string Estado);

public sealed class GuardarUsuarioModelo
{
    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(255)] public string NombreCompleto { get; set; } = "";
    [Required(ErrorMessage = "El email es obligatorio"), EmailAddress(ErrorMessage = "Email inválido")] public string Email { get; set; } = "";
    [StringLength(50)] public string? Telefono { get; set; }
    public Rol Rol { get; set; } = Rol.Operario;
    public string Estado { get; set; } = EstadosRegistro.Activo;
    public Guid? IdEmpresa { get; set; }

    /// <summary>Obligatoria al crear; opcional al editar (restablece la contraseña y revoca sesiones).</summary>
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres")] public string? Password { get; set; }
}

public sealed record CrearUsuarioRequest(string NombreCompleto, string Email, string? Telefono, string Password, Rol Rol, Guid? IdEmpresa);

public sealed record ActualizarUsuarioRequest(string NombreCompleto, string Email, string? Telefono, Rol Rol, string Estado, string? NuevaPassword);

public sealed class FiltroUsuarios : FiltroPaginado
{
    public Guid? IdEmpresa { get; set; }
    public string? Rol { get; set; }
    public string? Estado { get; set; }
    public string? Texto { get; set; }
}

// ---------------- Establecimientos ----------------

public sealed record EstablecimientoResponse(
    Guid IdEstablecimiento, Guid IdEmpresa, string NombreEmpresa, string Nombre, string? UbicacionDescripcion,
    CoordenadaDto? CoordenadasCentroide, double? SuperficieTotalHa, string Estado,
    int CantidadPotrerosActivos, int CantidadResponsablesVigentes);

public sealed class GuardarEstablecimientoRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio"), StringLength(255)] public string Nombre { get; set; } = "";
    [StringLength(2000)] public string? UbicacionDescripcion { get; set; }
    public CoordenadaDto? CoordenadasCentroide { get; set; }
    [Range(0.0001, 10_000_000, ErrorMessage = "La superficie debe ser mayor a 0")] public double? SuperficieTotalHa { get; set; }
    public string? Estado { get; set; }
}

public sealed class FiltroEstablecimientos : FiltroPaginado
{
    public string? Texto { get; set; }
    public bool IncluirInactivos { get; set; }
    public Guid? IdEmpresa { get; set; }
}

public sealed record ResponsableResponse(
    Guid IdResponsable, Guid IdEstablecimiento, Guid IdUsuario, string NombreUsuario, string Email, Rol RolUsuario,
    string? RolAsignado, DateOnly FechaDesde, DateOnly? FechaHasta, bool Vigente);

public sealed class AsignarResponsableRequest
{
    public Guid IdUsuario { get; set; }
    [StringLength(100)] public string? RolAsignado { get; set; }
    public DateOnly? FechaDesde { get; set; } = Hora.Hoy;
    public DateOnly? FechaHasta { get; set; }
}

public sealed class FiltroResponsables : FiltroPaginado
{
    public bool SoloVigentes { get; set; } = true;
}

// ---------------- Potreros ----------------

public static class SituacionesPotrero
{
    public const string ConCultivoActivo = "Con cultivo activo";
    public const string SinCultivoActivo = "Sin cultivo activo / En descanso";
    public const string Inactivo = "Inactivo";
}

public sealed record CampanaResumen(
    Guid IdCampana, string NombreCampana, string Cultivo, string EstadoCampana, DateOnly FechaInicioPreparacion, DateOnly? FechaFinCierre);

public sealed record PotreroResponse(
    Guid IdPotrero, Guid IdEstablecimiento, string NombreEstablecimiento, string NombreCodigo, PoligonoGeoJsonDto? PoligonoLimites,
    double SuperficieHa, double? SuperficieCalculadaHa, string Estado, string Situacion, CampanaResumen? CampanaEnCurso, int CantidadCampanas);

public sealed class GuardarPotreroRequest
{
    /// <summary>Sólo en el alta.</summary>
    public Guid IdEstablecimiento { get; set; }
    [Required(ErrorMessage = "El código es obligatorio"), StringLength(100)] public string NombreCodigo { get; set; } = "";
    public PoligonoGeoJsonDto? PoligonoLimites { get; set; }
    [Range(0.0001, 1_000_000, ErrorMessage = "La superficie debe ser mayor a 0")] public double? SuperficieHa { get; set; }
    /// <summary>Sólo en modificación.</summary>
    public string? Estado { get; set; }
}

public sealed class FiltroPotreros : FiltroPaginado
{
    public Guid? IdEstablecimiento { get; set; }
    public string? Texto { get; set; }
    public bool? ConCampanaEnCurso { get; set; }
    public bool IncluirInactivos { get; set; }
}
