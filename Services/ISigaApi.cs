using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Contrato del cliente con la API central de SIGA.
/// Las operaciones CRUD son genéricas sobre las entidades marcadas con <see cref="RecursoAttribute"/>;
/// los filtros se envían como query string (ej. <c>("IdEstablecimiento", id)</c> → <c>?idEstablecimiento=...</c>).
/// </summary>
public interface ISigaApi
{
    // Autenticación
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);

    // CRUD genérico (sin DELETE: RF-04 / RN-07)
    Task<List<T>> ListarAsync<T>(params (string Campo, object? Valor)[] filtros) where T : class, IEntidad;
    Task<T> ObtenerAsync<T>(Guid id) where T : class, IEntidad;
    Task<T> CrearAsync<T>(T entidad) where T : class, IEntidad;
    Task<T> ActualizarAsync<T>(T entidad) where T : class, IEntidad;
    Task DesactivarAsync<T>(Guid id) where T : class, IEntidad;

    // Catálogos
    Task<List<ItemCatalogo>> CatalogoAsync(string catalogo);

    // Comandos de dominio
    Task<Campana> CambiarEstadoCampanaAsync(Guid idCampana, CambioEstadoCampanaRequest request);
    Task<Tarea> CrearTareaAsync(CrearTareaRequest request);
    Task<EventoTarea> RegistrarEvaluacionAsync(Guid idEventoTarea, EvaluacionRequest request);

    // Auditoría
    Task<PaginaResultado<AuditoriaLog>> AuditoriaAsync(FiltroAuditoria filtro, int pagina, int tamano);

    // Reportes
    Task<List<ItemCronologia>> ReporteCronologicoAsync(Guid idCampana);
    Task<CostoCampanaReporte> ReporteCostosAsync(Guid idCampana);
    Task<List<FilaFitosanitaria>> ReporteFitosanitarioAsync(FiltroReporte filtro);
    Task<List<FilaTrazabilidad>> ReporteTrazabilidadAsync(FiltroReporte filtro);
}

public class ApiException(string message, int? statusCode = null) : Exception(message)
{
    public int? StatusCode { get; } = statusCode;
}
