using System.Net.Http.Json;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>Operaciones de la API agrupadas por módulo (rutas de <c>api-db_siga/SigaApi/Controllers</c>).</summary>
public partial class SigaApi
{
    // ================= Autenticación =================

    public async Task<LoginResponse> LoginAsync(LoginRequest solicitud)
    {
        using var resp = await EnviarAsync(() => Construir(HttpMethod.Post, "api/auth/login", solicitud), autenticar: false);
        return (await resp.Content.ReadFromJsonAsync<LoginResponse>(Json))!;
    }

    public async Task LogoutAsync()
    {
        if (sesion.RefreshToken is not { } token) return;
        try { await SinRespuestaAsync(HttpMethod.Post, "api/auth/logout", new RefreshRequest(token)); }
        catch (ApiException) { /* la sesión puede estar ya revocada */ }
    }

    public Task<PerfilResponse> PerfilAsync() => GetAsync<PerfilResponse>("api/auth/yo");

    public Task CambiarPasswordAsync(CambiarPasswordRequest solicitud) =>
        SinRespuestaAsync(HttpMethod.Put, "api/auth/password", solicitud);

    // ================= Empresas (RF-01) =================

    public Task<PaginaResultado<EmpresaResponse>> EmpresasAsync(FiltroEmpresas f) => GetAsync<PaginaResultado<EmpresaResponse>>("api/empresas", f);
    public Task<List<EmpresaResponse>> TodasLasEmpresasAsync() => TodasLasPaginasAsync(EmpresasAsync, new FiltroEmpresas());
    public Task<EmpresaResponse> EmpresaAsync(Guid id) => GetAsync<EmpresaResponse>($"api/empresas/{id}");
    public Task<EmpresaResponse> CrearEmpresaAsync(GuardarEmpresaRequest s) => PostAsync<EmpresaResponse>("api/empresas", s);
    public Task<EmpresaResponse> ActualizarEmpresaAsync(Guid id, GuardarEmpresaRequest s) => PutAsync<EmpresaResponse>($"api/empresas/{id}", s);
    public Task DesactivarEmpresaAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/empresas/{id}");

    // ================= Usuarios (RF-02) =================

    public Task<PaginaResultado<UsuarioResponse>> UsuariosAsync(FiltroUsuarios f) => GetAsync<PaginaResultado<UsuarioResponse>>("api/usuarios", f);
    public Task<List<UsuarioResponse>> TodosLosUsuariosAsync(FiltroUsuarios? f = null) => TodasLasPaginasAsync(UsuariosAsync, f ?? new FiltroUsuarios());
    public Task<UsuarioResponse> UsuarioAsync(Guid id) => GetAsync<UsuarioResponse>($"api/usuarios/{id}");
    public Task<UsuarioResponse> CrearUsuarioAsync(CrearUsuarioRequest s) => PostAsync<UsuarioResponse>("api/usuarios", s);
    public Task<UsuarioResponse> ActualizarUsuarioAsync(Guid id, ActualizarUsuarioRequest s) => PutAsync<UsuarioResponse>($"api/usuarios/{id}", s);
    public Task DesactivarUsuarioAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/usuarios/{id}");

    // ================= Catálogos (RNF-07) =================

    public Task<PaginaResultado<T>> CatalogoAsync<T>(string ruta, FiltroCatalogo f) => GetAsync<PaginaResultado<T>>($"api/catalogos/{ruta}", f);

    public Task<List<T>> CatalogoCompletoAsync<T>(string ruta, bool incluirInactivos = false) =>
        TodasLasPaginasAsync(f => CatalogoAsync<T>(ruta, f), new FiltroCatalogo { IncluirInactivos = incluirInactivos });

    public Task<T> GuardarCatalogoAsync<T>(string ruta, Guid? id, object solicitud) =>
        id is { } g ? PutAsync<T>($"api/catalogos/{ruta}/{g}", solicitud) : PostAsync<T>($"api/catalogos/{ruta}", solicitud);

    public Task DesactivarCatalogoAsync(string ruta, Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/catalogos/{ruta}/{id}");

    // ================= Establecimientos y responsables (RF-06) =================

    public Task<PaginaResultado<EstablecimientoResponse>> EstablecimientosAsync(FiltroEstablecimientos f) =>
        GetAsync<PaginaResultado<EstablecimientoResponse>>("api/establecimientos", f);
    public Task<List<EstablecimientoResponse>> TodosLosEstablecimientosAsync(bool incluirInactivos = false) =>
        TodasLasPaginasAsync(EstablecimientosAsync, new FiltroEstablecimientos { IncluirInactivos = incluirInactivos });
    public Task<EstablecimientoResponse> EstablecimientoAsync(Guid id) => GetAsync<EstablecimientoResponse>($"api/establecimientos/{id}");
    public Task<EstablecimientoResponse> CrearEstablecimientoAsync(GuardarEstablecimientoRequest s) => PostAsync<EstablecimientoResponse>("api/establecimientos", s);
    public Task<EstablecimientoResponse> ActualizarEstablecimientoAsync(Guid id, GuardarEstablecimientoRequest s) => PutAsync<EstablecimientoResponse>($"api/establecimientos/{id}", s);
    public Task DesactivarEstablecimientoAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/establecimientos/{id}");

    public Task<List<ResponsableResponse>> ResponsablesAsync(Guid idEstablecimiento, bool soloVigentes) =>
        TodasLasPaginasAsync(f => GetAsync<PaginaResultado<ResponsableResponse>>($"api/establecimientos/{idEstablecimiento}/responsables", f),
            new FiltroResponsables { SoloVigentes = soloVigentes });
    public Task<ResponsableResponse> AsignarResponsableAsync(Guid idEstablecimiento, AsignarResponsableRequest s) =>
        PostAsync<ResponsableResponse>($"api/establecimientos/{idEstablecimiento}/responsables", s);
    public Task FinalizarResponsableAsync(Guid idEstablecimiento, Guid idUsuario) =>
        SinRespuestaAsync(HttpMethod.Delete, $"api/establecimientos/{idEstablecimiento}/responsables/{idUsuario}");

    // ================= Potreros (RF-07, RF-08, RF-10) =================

    public Task<PaginaResultado<PotreroResponse>> PotrerosAsync(FiltroPotreros f) => GetAsync<PaginaResultado<PotreroResponse>>("api/potreros", f);
    public Task<List<PotreroResponse>> TodosLosPotrerosAsync(FiltroPotreros? f = null) => TodasLasPaginasAsync(PotrerosAsync, f ?? new FiltroPotreros());
    public Task<PotreroResponse> PotreroAsync(Guid id) => GetAsync<PotreroResponse>($"api/potreros/{id}");

    public Task<PotreroResponse> CrearPotreroAsync(GuardarPotreroRequest s) => PostAsync<PotreroResponse>("api/potreros", new
    {
        s.IdEstablecimiento, s.NombreCodigo, s.PoligonoLimites, s.SuperficieHa
    });

    public Task<PotreroResponse> ActualizarPotreroAsync(Guid id, GuardarPotreroRequest s) => PutAsync<PotreroResponse>($"api/potreros/{id}", new
    {
        s.NombreCodigo, s.PoligonoLimites, s.SuperficieHa, s.Estado
    });

    public Task DesactivarPotreroAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/potreros/{id}");

    public Task<List<CampanaResponse>> HistorialPotreroAsync(Guid id) =>
        TodasLasPaginasAsync(f => GetAsync<PaginaResultado<CampanaResponse>>($"api/potreros/{id}/campanas", f), new FiltroPaginado());

    // ================= Campañas (RF-09) =================

    public Task<PaginaResultado<CampanaResponse>> CampanasAsync(FiltroCampanas f) => GetAsync<PaginaResultado<CampanaResponse>>("api/campanas", f);
    public Task<List<CampanaResponse>> TodasLasCampanasAsync(FiltroCampanas? f = null) => TodasLasPaginasAsync(CampanasAsync, f ?? new FiltroCampanas());
    public Task<CampanaResponse> CampanaAsync(Guid id) => GetAsync<CampanaResponse>($"api/campanas/{id}");

    public Task<CampanaResponse> CrearCampanaAsync(GuardarCampanaModelo m) => PostAsync<CampanaResponse>("api/campanas",
        new CrearCampanaRequest(m.IdPotrero, m.IdCultivo, m.NombreCampana.Trim(), m.FechaInicioPreparacion, m.FechaFin, m.EstadoInicial));

    public Task<CampanaResponse> ActualizarCampanaAsync(Guid id, GuardarCampanaModelo m) => PutAsync<CampanaResponse>($"api/campanas/{id}",
        new ActualizarCampanaRequest(m.IdCultivo, m.NombreCampana.Trim(), m.FechaInicioPreparacion, m.FechaFin));

    public Task<CampanaResponse> IniciarCampanaAsync(Guid id) => PostAsync<CampanaResponse>($"api/campanas/{id}/iniciar");
    public Task<CampanaResponse> FinalizarCampanaAsync(Guid id, DateOnly? fin) => PostAsync<CampanaResponse>($"api/campanas/{id}/finalizar", new FinalizarCampanaRequest(fin));
    public Task<CampanaResponse> CancelarCampanaAsync(Guid id) => PostAsync<CampanaResponse>($"api/campanas/{id}/cancelar");
    public Task DesactivarCampanaAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/campanas/{id}");

    // ================= Eventos (RF-11, HU-08) =================

    public Task<PaginaResultado<EventoResponse>> EventosAsync(FiltroEventos f) => GetAsync<PaginaResultado<EventoResponse>>("api/eventos", f);
    public Task<List<EventoResponse>> TodosLosEventosAsync(FiltroEventos f) => TodasLasPaginasAsync(EventosAsync, f);
    public Task<EventoDetalleResponse> EventoAsync(Guid id) => GetAsync<EventoDetalleResponse>($"api/eventos/{id}");

    /// <summary>Alta idempotente con UUID generado en el cliente (RN-10).</summary>
    public Task<EventoResponse> CrearEventoAsync(Guid idEvento, DatosEventoModelo d) => PostAsync<EventoResponse>("api/eventos", new
    {
        IdEvento = idEvento, d.IdCampana, d.IdPotrero, d.IdTipoEvento, d.SubtipoAgente, d.Severidad, d.FechaHoraOcurrencia, d.Ubicacion, d.Descripcion
    });

    public Task<EventoResponse> SustituirEventoAsync(Guid id, Guid idEventoNuevo, DatosEventoModelo d) => PostAsync<EventoResponse>($"api/eventos/{id}/sustitucion", new
    {
        IdEventoNuevo = idEventoNuevo, d.IdCampana, d.IdPotrero, d.IdTipoEvento, d.SubtipoAgente, d.Severidad, d.FechaHoraOcurrencia, d.Ubicacion, d.Descripcion
    });

    public Task AnularEventoAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/eventos/{id}");

    // ================= Tareas (RF-14 a RF-17) =================

    public Task<PaginaResultado<TareaResponse>> TareasAsync(FiltroTareas f) => GetAsync<PaginaResultado<TareaResponse>>("api/tareas", f);
    public Task<List<TareaResponse>> TodasLasTareasAsync(FiltroTareas f) => TodasLasPaginasAsync(TareasAsync, f);
    public Task<TareaDetalleResponse> TareaAsync(Guid id) => GetAsync<TareaDetalleResponse>($"api/tareas/{id}");

    public Task<TareaResponse> CrearTareaAsync(Guid idTarea, DatosTareaModelo d) => PostAsync<TareaResponse>("api/tareas", new
    {
        IdTarea = idTarea, d.IdCampana, d.IdTipoTarea, d.Descripcion, d.IdUsuarioEjecutor, d.FechaProgramada,
        IdEventosOrigen = d.IdEventosOrigen.Count == 0 ? null : d.IdEventosOrigen
    });

    public Task<TareaResponse> AsignarTareaAsync(Guid id, AsignarTareaRequest s) => PutAsync<TareaResponse>($"api/tareas/{id}/asignacion", s);
    public Task<TareaDetalleResponse> RegistrarEjecucionAsync(Guid id, RegistrarEjecucionRequest s) => PostAsync<TareaDetalleResponse>($"api/tareas/{id}/ejecucion", s);
    public Task<TareaDetalleResponse> VincularEventosAsync(Guid id, List<Guid> eventos) => PostAsync<TareaDetalleResponse>($"api/tareas/{id}/eventos", new VincularEventosRequest(eventos));
    public Task<EvaluacionResponse> EvaluarTareaAsync(Guid id, RegistrarEvaluacionRequest s) => PostAsync<EvaluacionResponse>($"api/tareas/{id}/evaluaciones", s);
    public Task<TareaResponse> CancelarTareaAsync(Guid id) => PostAsync<TareaResponse>($"api/tareas/{id}/cancelar");
    public Task<TareaDetalleResponse> SustituirTareaAsync(Guid id, SustituirTareaRequest s) => PostAsync<TareaDetalleResponse>($"api/tareas/{id}/sustitucion", s);
    public Task AnularTareaAsync(Guid id) => SinRespuestaAsync(HttpMethod.Delete, $"api/tareas/{id}");

    // ================= Fotografías (RF-12, RF-13) =================

    public Task<PaginaResultado<FotografiaResponse>> FotografiasAsync(FiltroFotografias f) => GetAsync<PaginaResultado<FotografiaResponse>>("api/fotografias", f);

    /// <summary>Descarga el binario de una fotografía (requiere el JWT, por eso no se enlaza directo desde el navegador).</summary>
    public async Task<(byte[] Contenido, string TipoContenido)> ArchivoFotografiaAsync(Guid id)
    {
        using var resp = await EnviarAsync(() => new HttpRequestMessage(HttpMethod.Get, $"api/fotografias/{id}/archivo"));
        return (await resp.Content.ReadAsByteArrayAsync(), resp.Content.Headers.ContentType?.MediaType ?? "image/jpeg");
    }

    /// <summary>Alta en un paso (multipart). Idempotente por <paramref name="idFotografia"/>; el hash se valida en el servidor.</summary>
    public async Task<FotografiaResponse> SubirFotografiaAsync(Guid idFotografia, Guid? idEvento, Guid? idTarea, byte[] contenido,
        string tipoContenido, string nombreArchivo, string hashSha256, DateTimeOffset fechaHoraCaptura, double latitud, double longitud)
    {
        HttpRequestMessage Construir()
        {
            var form = new MultipartFormDataContent
            {
                { new StringContent(idFotografia.ToString()), "IdFotografia" },
                { new StringContent(hashSha256), "HashSha256" },
                { new StringContent(fechaHoraCaptura.ToString("yyyy-MM-ddTHH:mm:sszzz")), "FechaHoraCaptura" },
                { new StringContent(latitud.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Latitud" },
                { new StringContent(longitud.ToString(System.Globalization.CultureInfo.InvariantCulture)), "Longitud" }
            };
            if (idEvento is { } e) form.Add(new StringContent(e.ToString()), "IdEvento");
            if (idTarea is { } t) form.Add(new StringContent(t.ToString()), "IdTarea");
            var archivo = new ByteArrayContent(contenido);
            archivo.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(tipoContenido);
            form.Add(archivo, "Archivo", nombreArchivo);
            return new HttpRequestMessage(HttpMethod.Post, "api/fotografias") { Content = form };
        }

        using var resp = await EnviarAsync(Construir);
        return (await resp.Content.ReadFromJsonAsync<FotografiaResponse>(Json))!;
    }

    // ================= Auditoría (RF-05) =================

    public Task<PaginaResultado<AuditoriaResponse>> AuditoriaAsync(FiltroAuditoria f) => GetAsync<PaginaResultado<AuditoriaResponse>>("api/auditoria", f);

    public Task<PaginaResultado<AuditoriaResponse>> HistorialRegistroAsync(string entidad, Guid id, int pagina = 1) =>
        GetAsync<PaginaResultado<AuditoriaResponse>>($"api/auditoria/{entidad}/{id}", new FiltroPaginado { Pagina = pagina, Tamano = 50 });

    // ================= Reportes (RF-20 a RF-25) =================

    public Task<LineaTiempoResponse> ReporteLineaTiempoAsync(Guid idCampana, int pagina, int tamano = 100) =>
        GetAsync<LineaTiempoResponse>($"api/reportes/campanas/{idCampana}/linea-tiempo", new FiltroPaginado { Pagina = pagina, Tamano = tamano });

    public Task<ReporteEventosResponse> ReporteEventosAsync(FiltroReporte f) => GetAsync<ReporteEventosResponse>("api/reportes/eventos", f);
    public Task<ReporteRegistrosResponse> ReporteRegistrosAsync(FiltroReporte f) => GetAsync<ReporteRegistrosResponse>("api/reportes/eventos/registros", f);
    public Task<PaginaResultado<TrazabilidadEventoFila>> ReporteTrazabilidadAsync(FiltroReporte f) => GetAsync<PaginaResultado<TrazabilidadEventoFila>>("api/reportes/trazabilidad-eventos", f);
    public Task<ReporteRecursosResponse> ReporteRecursosAsync(FiltroReporte f) => GetAsync<ReporteRecursosResponse>("api/reportes/insumos-maquinaria", f);
    public Task<PaginaResultado<CostoCampanaFila>> ReporteCostosAsync(FiltroReporte f) => GetAsync<PaginaResultado<CostoCampanaFila>>("api/reportes/costos", f);
    public Task<CostosCampanaResponse> ReporteCostosCampanaAsync(Guid idCampana) => GetAsync<CostosCampanaResponse>($"api/reportes/campanas/{idCampana}/costos");
    public Task<PaginaResultado<EficaciaTratamientoFila>> ReporteEficaciaAsync(FiltroReporte f) => GetAsync<PaginaResultado<EficaciaTratamientoFila>>("api/reportes/eficacia-tratamientos", f);
    public Task<ZonasProblematicasResponse> ReporteZonasAsync(FiltroReporte f) => GetAsync<ZonasProblematicasResponse>("api/reportes/zonas-problematicas", f);
}
