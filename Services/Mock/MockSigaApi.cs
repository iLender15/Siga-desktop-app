using System.Reflection;
using siga_desktop.Models;

namespace siga_desktop.Services.Mock;

/// <summary>
/// Implementación en memoria de <see cref="ISigaApi"/>. Simula latencia, aislamiento multi-tenant,
/// restricciones del rol Contratista y la auditoría automática del servidor.
/// </summary>
public class MockSigaApi(MockStore db, SessionState sesion) : ISigaApi
{
    private static Task Latencia() => Task.Delay(Random.Shared.Next(60, 180));

    private Guid IdUsuarioActual => sesion.Usuario?.IdUsuario ?? Guid.Empty;

    // ---------------- Autenticación ----------------

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await Latencia();
        lock (db.Lock)
        {
            var u = db.Usuarios.FirstOrDefault(x =>
                x.Email.Equals(request.Email.Trim(), StringComparison.OrdinalIgnoreCase) && x.Estado == EstadoRegistro.Activo);
            if (u is null || request.Password != MockStore.PasswordDemo)
                throw new ApiException("Email o contraseña incorrectos.", 401);
            return Token(u);
        }
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        await Latencia();
        return Token(sesion.Usuario ?? throw new ApiException("Sesión inválida", 401));
    }

    public Task LogoutAsync(CancellationToken ct = default) => Task.CompletedTask;

    private static AuthResponse Token(Usuario u) => new()
    {
        AccessToken = "mock." + Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
        RefreshToken = "mock-refresh." + Guid.NewGuid(),
        ExpiraEn = DateTimeOffset.Now.AddMinutes(15),
        Usuario = MockStore.Clonar(u)
    };

    // ---------------- CRUD genérico ----------------

    public async Task<List<T>> ListarAsync<T>(params (string Campo, object? Valor)[] filtros) where T : class, IEntidad
    {
        await Latencia();
        lock (db.Lock)
        {
            IEnumerable<T> q = db.Tabla<T>().Where(Visible);
            foreach (var (campo, valor) in filtros.Where(f => f.Valor is not null))
            {
                var prop = typeof(T).GetProperty(campo, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
                           ?? throw new ApiException($"Filtro desconocido: {campo}", 400);
                q = q.Where(e => Equals(prop.GetValue(e), valor));
            }
            return q.Select(MockStore.Clonar).ToList();
        }
    }

    public async Task<T> ObtenerAsync<T>(Guid id) where T : class, IEntidad
    {
        await Latencia();
        lock (db.Lock)
        {
            var e = db.Tabla<T>().FirstOrDefault(x => x.Id == id);
            if (e is null || !Visible(e)) throw new ApiException("El registro solicitado no existe.", 404);
            return MockStore.Clonar(e);
        }
    }

    public async Task<T> CrearAsync<T>(T entidad) where T : class, IEntidad
    {
        await Latencia();
        lock (db.Lock)
        {
            if (entidad.Id == Guid.Empty) entidad.Id = Guid.CreateVersion7();
            var tabla = db.Tabla<T>();

            // Idempotencia (RN-10): un UUID ya recibido no se duplica.
            if (tabla.FirstOrDefault(x => x.Id == entidad.Id) is { } existente) return MockStore.Clonar(existente);

            Validar(entidad);
            var copia = MockStore.Clonar(entidad);
            copia.Id = entidad.Id;
            tabla.Add(copia);
            DespuesDeEscribir(copia);
            db.Auditar(IdUsuarioActual, typeof(T).Name, copia.Id, "Crear", null, copia);
            return MockStore.Clonar(copia);
        }
    }

    public async Task<T> ActualizarAsync<T>(T entidad) where T : class, IEntidad
    {
        await Latencia();
        lock (db.Lock)
        {
            var tabla = db.Tabla<T>();
            var idx = tabla.FindIndex(x => x.Id == entidad.Id);
            if (idx < 0 || !Visible(tabla[idx])) throw new ApiException("El registro solicitado no existe.", 404);
            Validar(entidad);
            var anterior = tabla[idx];
            var nuevo = MockStore.Clonar(entidad);
            nuevo.Id = entidad.Id;
            tabla[idx] = nuevo;
            DespuesDeEscribir(nuevo);
            db.Auditar(IdUsuarioActual, typeof(T).Name, nuevo.Id, "Modificar", anterior, nuevo);
            return MockStore.Clonar(nuevo);
        }
    }

    public async Task DesactivarAsync<T>(Guid id) where T : class, IEntidad
    {
        await Latencia();
        lock (db.Lock)
        {
            var e = db.Tabla<T>().FirstOrDefault(x => x.Id == id);
            if (e is null || !Visible(e)) throw new ApiException("El registro solicitado no existe.", 404);
            if (e is Fotografia) throw new ApiException("Las fotografías son evidencia inmutable y no pueden darse de baja (RN-06).", 409);
            var antes = MockStore.Clonar(e);
            e.Estado = EstadoRegistro.Inactivo;
            DespuesDeEscribir(e);
            db.Auditar(IdUsuarioActual, typeof(T).Name, id, "Desactivar", antes, e);
        }
    }

    // ---------------- Catálogos / comandos ----------------

    public async Task<List<ItemCatalogo>> CatalogoAsync(string catalogo)
    {
        await Latencia();
        return db.CatalogosData.TryGetValue(catalogo, out var l) ? l.Select(MockStore.Clonar).ToList() : [];
    }

    public async Task<Campana> CambiarEstadoCampanaAsync(Guid idCampana, CambioEstadoCampanaRequest r)
    {
        await Latencia();
        lock (db.Lock)
        {
            var c = db.Campanas.FirstOrDefault(x => x.IdCampana == idCampana && Visible(x))
                    ?? throw new ApiException("La campaña no existe.", 404);
            var antes = MockStore.Clonar(c);
            if (r.NuevoEstado == EstadoCampana.EnCurso) ValidarUnicaActiva(c.IdPotrero, c.IdCampana);
            c.EstadoCampana = r.NuevoEstado;
            if (r.NuevoEstado == EstadoCampana.EnCurso && r.Fecha is { } fi) c.FechaInicio = fi;
            if (r.NuevoEstado is EstadoCampana.Finalizada or EstadoCampana.Cancelada)
                c.FechaFin = r.Fecha ?? DateOnly.FromDateTime(DateTime.Today);
            db.Auditar(IdUsuarioActual, nameof(Campana), c.IdCampana, $"CambioEstado:{r.NuevoEstado}", antes, c);
            return MockStore.Clonar(c);
        }
    }

    public async Task<Tarea> CrearTareaAsync(CrearTareaRequest r)
    {
        var t = await CrearAsync(r.Tarea);
        lock (db.Lock)
        {
            foreach (var idEv in r.IdEventosOrigen.Distinct())
            {
                if (db.EventosTareas.Any(x => x.IdEvento == idEv && x.IdTarea == t.IdTarea)) continue;
                var vinculo = new EventoTarea { IdEventoTarea = Guid.CreateVersion7(), IdEvento = idEv, IdTarea = t.IdTarea };
                db.EventosTareas.Add(vinculo);
                db.Auditar(IdUsuarioActual, nameof(EventoTarea), vinculo.IdEventoTarea, "Crear", null, vinculo);
                if (db.Eventos.FirstOrDefault(e => e.IdEvento == idEv) is { EstadoResolucion: EstadoResolucion.Abierto } ev)
                    ev.EstadoResolucion = EstadoResolucion.EnTratamiento;
            }
        }
        return t;
    }

    public async Task<EventoTarea> RegistrarEvaluacionAsync(Guid idEventoTarea, EvaluacionRequest r)
    {
        await Latencia();
        lock (db.Lock)
        {
            var et = db.EventosTareas.FirstOrDefault(x => x.IdEventoTarea == idEventoTarea && Visible(x))
                     ?? throw new ApiException("El vínculo evento-tarea no existe.", 404);
            var tarea = db.Tareas.First(t => t.IdTarea == et.IdTarea);
            if (tarea.EstadoTarea != EstadoTarea.Realizada)
                throw new ApiException("Sólo se pueden evaluar tareas en estado Realizada.", 409);
            var evento = db.Eventos.First(e => e.IdEvento == et.IdEvento);
            var referencia = tarea.FechaHoraRealizacion ?? evento.FechaHoraOcurrencia;
            if (r.FechaHoraComprobacion < referencia)
                throw new ApiException("La fecha de comprobación no puede ser anterior a la realización de la tarea.", 400);

            var antes = MockStore.Clonar(et);
            et.SolucionoProblema = r.SolucionoProblema;
            et.FechaHoraComprobacion = r.FechaHoraComprobacion;
            et.ObservacionesResultado = r.ObservacionesResultado;
            et.IdUsuarioEvaluador = IdUsuarioActual;
            et.TiempoTranscurridoHoras = Math.Round((r.FechaHoraComprobacion - referencia).TotalHours, 1); // RN-08
            evento.EstadoResolucion = r.SolucionoProblema switch
            {
                SolucionoProblema.Si => EstadoResolucion.Resuelto,
                SolucionoProblema.Parcialmente => EstadoResolucion.ParcialmenteResuelto,
                _ => EstadoResolucion.NoResuelto
            };
            db.Auditar(IdUsuarioActual, nameof(EventoTarea), et.IdEventoTarea, "Evaluar", antes, et);
            return MockStore.Clonar(et);
        }
    }

    public async Task<PaginaResultado<AuditoriaLog>> AuditoriaAsync(FiltroAuditoria f, int pagina, int tamano)
    {
        await Latencia();
        lock (db.Lock)
        {
            var empresa = sesion.IdEmpresaActiva;
            IEnumerable<AuditoriaLog> q = db.Auditoria;
            if (empresa is not null)
            {
                var usuariosEmpresa = db.Usuarios.Where(u => u.IdEmpresa == empresa).Select(u => u.IdUsuario).ToHashSet();
                q = q.Where(a => usuariosEmpresa.Contains(a.IdUsuario));
            }
            if (!string.IsNullOrWhiteSpace(f.Entidad)) q = q.Where(a => a.EntidadAfectada == f.Entidad);
            if (f.IdUsuario is { } u) q = q.Where(a => a.IdUsuario == u);
            if (f.IdRegistro is { } r) q = q.Where(a => a.IdRegistroAfectado == r);
            if (f.Desde is { } d) q = q.Where(a => DateOnly.FromDateTime(a.FechaHoraServidor.LocalDateTime) >= d);
            if (f.Hasta is { } h) q = q.Where(a => DateOnly.FromDateTime(a.FechaHoraServidor.LocalDateTime) <= h);
            var lista = q.OrderByDescending(a => a.IdAuditoria).ToList();
            return new PaginaResultado<AuditoriaLog>
            {
                Total = lista.Count,
                Items = lista.Skip((pagina - 1) * tamano).Take(tamano).Select(MockStore.Clonar).ToList()
            };
        }
    }

    // ---------------- Reportes ----------------

    public async Task<List<ItemCronologia>> ReporteCronologicoAsync(Guid idCampana)
    {
        var c = await ObtenerAsync<Campana>(idCampana);
        lock (db.Lock)
        {
            var items = new List<ItemCronologia>
            {
                new() { Fecha = Fecha(c.FechaInicio), Tipo = TipoItemCronologia.Campana, Titulo = "Inicio de campaña", Detalle = c.NombreCampana }
            };
            if (c.FechaFin is { } fin && c.EstadoCampana is EstadoCampana.Finalizada or EstadoCampana.Cancelada)
                items.Add(new() { Fecha = Fecha(fin), Tipo = TipoItemCronologia.Campana, Titulo = $"Campaña {c.EstadoCampana.Texto().ToLower()}" });

            var eventos = db.Eventos.Where(e => e.IdCampana == idCampana && e.Estado == EstadoRegistro.Activo).ToList();
            var tareas = db.Tareas.Where(t => t.IdCampana == idCampana && t.Estado == EstadoRegistro.Activo).ToList();
            var tipoEv = db.CatalogosData[Catalogos.TiposEvento].ToDictionary(x => x.Id, x => x.Nombre);
            var tipoTa = db.CatalogosData[Catalogos.TiposTarea].ToDictionary(x => x.Id, x => x.Nombre);

            items.AddRange(eventos.Select(e => new ItemCronologia
            {
                Fecha = e.FechaHoraOcurrencia, Tipo = TipoItemCronologia.Evento, IdReferencia = e.IdEvento, IdUsuario = e.IdUsuarioRegistro,
                Titulo = $"{tipoEv.GetValueOrDefault(e.IdTipoEvento, e.IdTipoEvento)}{(e.SubtipoAgente is null ? "" : ": " + e.SubtipoAgente)}",
                Detalle = $"Severidad {e.Severidad.Texto()}. {e.Descripcion}"
            }));
            items.AddRange(tareas.Where(t => t.FechaHoraRealizacion is not null || t.FechaProgramada is not null).Select(t => new ItemCronologia
            {
                Fecha = t.FechaHoraRealizacion ?? Fecha(t.FechaProgramada!.Value), Tipo = TipoItemCronologia.Tarea,
                IdReferencia = t.IdTarea, IdUsuario = t.IdUsuarioEjecutor,
                Titulo = $"{tipoTa.GetValueOrDefault(t.IdTipoTarea, t.IdTipoTarea)} ({t.EstadoTarea.Texto()})",
                Detalle = t.EstadoTarea == EstadoTarea.Realizada ? $"Costo: US$ {t.CostoTotalCalculado:N2}" : "Programada"
            }));
            var idsEv = eventos.Select(e => e.IdEvento).ToHashSet();
            var idsTa = tareas.Select(t => t.IdTarea).ToHashSet();
            items.AddRange(db.Fotografias
                .Where(f => (f.IdEvento is { } ev && idsEv.Contains(ev)) || (f.IdTarea is { } ta && idsTa.Contains(ta)))
                .Select(f => new ItemCronologia
                {
                    Fecha = f.FechaHoraCaptura, Tipo = TipoItemCronologia.Fotografia, IdReferencia = f.IdEvento ?? f.IdTarea,
                    IdUsuario = f.IdUsuarioAutor, Titulo = "Fotografía capturada"
                }));
            items.AddRange(db.EventosTareas
                .Where(et => idsTa.Contains(et.IdTarea) && et.FechaHoraComprobacion is not null)
                .Select(et => new ItemCronologia
                {
                    Fecha = et.FechaHoraComprobacion!.Value, Tipo = TipoItemCronologia.Evaluacion, IdReferencia = et.IdTarea,
                    IdUsuario = et.IdUsuarioEvaluador, Titulo = $"Evaluación: solucionó = {et.SolucionoProblema?.Texto()}",
                    Detalle = et.ObservacionesResultado
                }));
            return items.OrderBy(i => i.Fecha).ToList();
        }
    }

    public async Task<CostoCampanaReporte> ReporteCostosAsync(Guid idCampana)
    {
        var c = await ObtenerAsync<Campana>(idCampana);
        lock (db.Lock)
        {
            // RN-09: sólo tareas válidas (activas) y ejecutadas.
            var tareas = db.Tareas.Where(t => t.IdCampana == idCampana && t.Estado == EstadoRegistro.Activo && t.EstadoTarea == EstadoTarea.Realizada);
            var rep = new CostoCampanaReporte
            {
                IdCampana = idCampana,
                SuperficieHa = db.Potreros.FirstOrDefault(p => p.IdPotrero == c.IdPotrero)?.SuperficieHa ?? 0
            };
            foreach (var t in tareas)
            {
                var linea = new CostoTareaLinea
                {
                    IdTarea = t.IdTarea, IdTipoTarea = t.IdTipoTarea, FechaRealizacion = t.FechaHoraRealizacion, EsContratista = t.EsContratista,
                    Insumos = db.TareasInsumos.Where(i => i.IdTarea == t.IdTarea && i.Estado == EstadoRegistro.Activo).Sum(i => i.CostoSubtotalInsumo),
                    Maquinaria = db.TareasMaquinaria.Where(m => m.IdTarea == t.IdTarea && m.Estado == EstadoRegistro.Activo).Sum(m => m.CostoAsociadoMaquinaria),
                    ManoObra = t.CostoManoObraServicio
                };
                rep.Tareas.Add(linea);
                rep.TotalInsumos += linea.Insumos;
                rep.TotalMaquinaria += linea.Maquinaria;
                if (t.EsContratista) rep.TotalContratistas += linea.ManoObra;
                else rep.TotalManoObraInterna += linea.ManoObra;
            }
            rep.Tareas = rep.Tareas.OrderBy(l => l.FechaRealizacion).ToList();
            return rep;
        }
    }

    public async Task<List<FilaFitosanitaria>> ReporteFitosanitarioAsync(FiltroReporte f)
    {
        var eventos = await EventosFiltrados(f);
        lock (db.Lock)
        {
            return eventos.Select(e => new FilaFitosanitaria
            {
                IdEvento = e.IdEvento, IdPotrero = e.IdPotrero, IdCampana = e.IdCampana,
                IdEstablecimiento = db.Potreros.First(p => p.IdPotrero == e.IdPotrero).IdEstablecimiento,
                IdTipoEvento = e.IdTipoEvento, SubtipoAgente = e.SubtipoAgente, Severidad = e.Severidad,
                FechaHoraOcurrencia = e.FechaHoraOcurrencia, IdUsuarioRegistro = e.IdUsuarioRegistro
            }).OrderByDescending(x => x.FechaHoraOcurrencia).ToList();
        }
    }

    public async Task<List<FilaTrazabilidad>> ReporteTrazabilidadAsync(FiltroReporte f)
    {
        var eventos = await EventosFiltrados(f);
        lock (db.Lock)
        {
            return eventos.OrderByDescending(e => e.FechaHoraOcurrencia).Select(e => new FilaTrazabilidad
            {
                Evento = e,
                Tareas = db.EventosTareas.Where(et => et.IdEvento == e.IdEvento && et.Estado == EstadoRegistro.Activo)
                    .Select(et => new TareaRespuesta
                    {
                        Vinculo = MockStore.Clonar(et),
                        Tarea = MockStore.Clonar(db.Tareas.First(t => t.IdTarea == et.IdTarea)),
                        Insumos = db.TareasInsumos.Where(i => i.IdTarea == et.IdTarea && i.Estado == EstadoRegistro.Activo).Select(MockStore.Clonar).ToList(),
                        Maquinaria = db.TareasMaquinaria.Where(m => m.IdTarea == et.IdTarea && m.Estado == EstadoRegistro.Activo).Select(MockStore.Clonar).ToList()
                    }).ToList()
            }).ToList();
        }
    }

    private async Task<List<Evento>> EventosFiltrados(FiltroReporte f)
    {
        var eventos = await ListarAsync<Evento>(("IdPotrero", f.IdPotrero), ("IdCampana", f.IdCampana), ("Estado", EstadoRegistro.Activo));
        lock (db.Lock)
        {
            return eventos.Where(e =>
                (f.IdEstablecimiento is null || db.Potreros.Any(p => p.IdPotrero == e.IdPotrero && p.IdEstablecimiento == f.IdEstablecimiento)) &&
                (f.Desde is null || DateOnly.FromDateTime(e.FechaHoraOcurrencia.LocalDateTime) >= f.Desde) &&
                (f.Hasta is null || DateOnly.FromDateTime(e.FechaHoraOcurrencia.LocalDateTime) <= f.Hasta)).ToList();
        }
    }

    // ---------------- Reglas del "servidor" ----------------

    private bool Visible<T>(T e) where T : class
    {
        if (sesion.Usuario is not { } u) return false;

        // Contratista: sólo sus tareas asignadas y lo que cuelga de ellas (HU-06 b).
        if (u.Roles.Count == 1 && u.Roles[0] == Rol.Contratista)
        {
            return e switch
            {
                Tarea t => t.IdUsuarioEjecutor == u.IdUsuario,
                TareaInsumo or TareaMaquinaria or Fotografia or EventoTarea => TareaDeContratista(e, u.IdUsuario),
                Usuario x => x.IdUsuario == u.IdUsuario,
                Potrero p => db.Tareas.Any(t => t.IdUsuarioEjecutor == u.IdUsuario && t.IdPotrero == p.IdPotrero),
                Campana c => db.Tareas.Any(t => t.IdUsuarioEjecutor == u.IdUsuario && t.IdCampana == c.IdCampana),
                Establecimiento est => db.Tareas.Any(t => t.IdUsuarioEjecutor == u.IdUsuario
                                                          && db.Potreros.Any(p => p.IdPotrero == t.IdPotrero && p.IdEstablecimiento == est.IdEstablecimiento)),
                _ => false
            };
        }

        var empresa = sesion.IdEmpresaActiva;
        if (empresa is null) return u.Roles.Contains(Rol.AdministradorGeneral);
        if (e is Usuario usr) return usr.IdEmpresa == empresa || (usr.IdEmpresa is null && u.Roles.Contains(Rol.AdministradorGeneral));
        if (e is Empresa emp) return u.Roles.Contains(Rol.AdministradorGeneral) || emp.IdEmpresa == empresa;
        return db.EmpresaDe(e) == empresa;
    }

    private bool TareaDeContratista(object e, Guid idUsuario)
    {
        Guid? idTarea = e switch
        {
            TareaInsumo i => i.IdTarea,
            TareaMaquinaria m => m.IdTarea,
            Fotografia f => f.IdTarea,
            EventoTarea et => et.IdTarea,
            _ => null
        };
        return idTarea is { } id && db.Tareas.Any(t => t.IdTarea == id && t.IdUsuarioEjecutor == idUsuario);
    }

    private void Validar(object e)
    {
        switch (e)
        {
            case Campana { EstadoCampana: EstadoCampana.EnCurso } c:
                ValidarUnicaActiva(c.IdPotrero, c.IdCampana);
                break;
            case Usuario u when db.Usuarios.Any(x => x.IdUsuario != u.IdUsuario && x.Email.Equals(u.Email, StringComparison.OrdinalIgnoreCase)):
                throw new ApiException("Ya existe un usuario con ese email.", 409);
            case Potrero p when db.Potreros.Any(x => x.IdPotrero != p.IdPotrero && x.IdEstablecimiento == p.IdEstablecimiento
                                                     && x.Estado == EstadoRegistro.Activo && x.NombreCodigo.Equals(p.NombreCodigo, StringComparison.OrdinalIgnoreCase)):
                throw new ApiException($"Ya existe un potrero activo con el código {p.NombreCodigo} en este establecimiento.", 409);
        }
    }

    // RN-03: una única campaña en curso por potrero (pendiente de confirmar intercultivos, Sección 8 B.3).
    private void ValidarUnicaActiva(Guid idPotrero, Guid idCampana)
    {
        if (db.Campanas.Any(x => x.IdPotrero == idPotrero && x.IdCampana != idCampana
                                 && x.Estado == EstadoRegistro.Activo && x.EstadoCampana == EstadoCampana.EnCurso))
            throw new ApiException("El potrero ya tiene una campaña en curso. Finalícela antes de iniciar otra.", 409);
    }

    private void DespuesDeEscribir(object e)
    {
        switch (e)
        {
            case TareaInsumo i:
                i.CostoSubtotalInsumo = Math.Round((decimal)i.CantidadUtilizada * i.CostoUnitarioMomento, 2);
                db.RecalcularCosto(i.IdTarea);
                break;
            case TareaMaquinaria m:
                db.RecalcularCosto(m.IdTarea);
                break;
            case Tarea t:
                db.RecalcularCosto(t.IdTarea);
                break;
        }
    }

    private static DateTimeOffset Fecha(DateOnly d) => new(d.ToDateTime(new TimeOnly(8, 0)));
}
