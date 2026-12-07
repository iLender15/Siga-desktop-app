using System.Security.Cryptography;
using System.Text;
using siga_desktop.Models;

namespace siga_desktop.Services.Mock;

/// <summary>Datos de demostración realistas para el modo mock.</summary>
internal static class MockSeed
{
    private static DateTimeOffset F(int y, int m, int d, int h = 9) => new(y, m, d, h, 0, 0, TimeSpan.FromHours(-3));
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    public static void Cargar(MockStore db)
    {
        Catalogos(db);

        // ---------- Empresas ----------
        var ceibos = Add(db, db.Empresas, new Empresa { IdEmpresa = Guid.CreateVersion7(), RazonSocial = "Agropecuaria Los Ceibos S.A.", NombreComercial = "Los Ceibos", RutIdentificacion = "217845630018", FechaAlta = F(2025, 3, 1) });
        var litoral = Add(db, db.Empresas, new Empresa { IdEmpresa = Guid.CreateVersion7(), RazonSocial = "Estancias del Litoral SRL", NombreComercial = "Del Litoral", RutIdentificacion = "214533980012", FechaAlta = F(2025, 6, 12) });

        // ---------- Usuarios ----------
        var superAdmin = U(db, null, "Administrador SIGA", "admin@siga.uy", Rol.AdministradorGeneral);
        var gerente = U(db, ceibos.IdEmpresa, "Laura Fernández", "gerencia@losceibos.uy", Rol.AdministradorEmpresa);
        var ing = U(db, ceibos.IdEmpresa, "Ing. Agr. Martina Suárez", "ingeniero@losceibos.uy", Rol.IngenieroAgronomo);
        var op1 = U(db, ceibos.IdEmpresa, "Juan Pereira", "operario@losceibos.uy", Rol.OperarioCampo);
        var op2 = U(db, ceibos.IdEmpresa, "Carlos Méndez", "cmendez@losceibos.uy", Rol.OperarioCampo);
        var contr = U(db, ceibos.IdEmpresa, "Fumigaciones del Norte (R. Silva)", "contratista@fumnorte.uy", Rol.Contratista, externo: true);
        var adminLit = U(db, litoral.IdEmpresa, "Diego Rodríguez", "admin@litoral.uy", Rol.AdministradorEmpresa, Rol.IngenieroAgronomo);
        var opLit = U(db, litoral.IdEmpresa, "Ana Correa", "operario@litoral.uy", Rol.OperarioCampo);

        // ---------- Establecimientos y potreros ----------
        var esperanza = Est(db, ceibos, "La Esperanza", "Ruta 3 km 380, Paysandú", -32.28, -57.91, 1250, gerente);
        var sanPedro = Est(db, ceibos, "San Pedro", "Camino Vecinal 14, Dolores, Soriano", -33.53, -58.21, 820, gerente);
        var ombu = Est(db, litoral, "El Ombú", "Ruta 2 km 290, Fray Bentos", -33.12, -58.29, 600, adminLit);
        Add(db, db.Responsables, new ResponsableEstablecimiento { IdResponsable = Guid.CreateVersion7(), IdEstablecimiento = esperanza.IdEstablecimiento, IdUsuario = ing.IdUsuario, RolAsignado = "Ingeniero responsable", FechaDesde = D(2025, 3, 15) }, gerente);
        Add(db, db.Responsables, new ResponsableEstablecimiento { IdResponsable = Guid.CreateVersion7(), IdEstablecimiento = esperanza.IdEstablecimiento, IdUsuario = op1.IdUsuario, RolAsignado = "Capataz", FechaDesde = D(2025, 3, 15) }, gerente);
        Add(db, db.Responsables, new ResponsableEstablecimiento { IdResponsable = Guid.CreateVersion7(), IdEstablecimiento = sanPedro.IdEstablecimiento, IdUsuario = ing.IdUsuario, RolAsignado = "Ingeniero responsable", FechaDesde = D(2025, 4, 1) }, gerente);

        var p01 = Pot(db, esperanza, "P-01 Bajo", 180, gerente);
        var p02 = Pot(db, esperanza, "P-02 Loma", 210, gerente);
        var p03 = Pot(db, esperanza, "P-03 Monte", 95, gerente);
        var spa = Pot(db, sanPedro, "SP-A", 300, gerente);
        var spb = Pot(db, sanPedro, "SP-B", 260, gerente);
        var o1 = Pot(db, ombu, "O-1 Cañada", 150, adminLit);

        // ---------- Campañas ----------
        var soja2526 = Camp(db, p01, "soja", "Soja 2025/26", D(2025, 10, 10), D(2026, 4, 25), EstadoCampana.Finalizada, ing);
        var soja2627 = Camp(db, p01, "soja", "Soja 2026/27", D(2026, 9, 20), null, EstadoCampana.EnCurso, ing);
        var maiz2627 = Camp(db, p02, "maiz", "Maíz 2026/27", D(2026, 8, 25), null, EstadoCampana.EnCurso, ing);
        var trigo26 = Camp(db, p03, "trigo", "Trigo 2026", D(2026, 5, 10), D(2026, 11, 10), EstadoCampana.Finalizada, ing);
        Camp(db, spa, "soja", "Soja 2026/27", D(2026, 12, 10), null, EstadoCampana.Planificada, ing);
        Camp(db, spb, "maiz", "Maíz 2025/26", D(2025, 9, 1), D(2026, 3, 30), EstadoCampana.Finalizada, ing);
        var sojaO1 = Camp(db, o1, "soja", "Soja 2026/27", D(2026, 10, 1), null, EstadoCampana.EnCurso, adminLit);

        // ---------- Soja 2025/26 (histórica) ----------
        var evRama = Ev(db, soja2526, "maleza", "Rama negra (Conyza bonariensis)", F(2025, 11, 20), Severidad.Media, "Manchones dispersos en cabecera norte, plantas de 10-15 cm.", op1, -32.281, -57.912, EstadoResolucion.Resuelto, 1);
        var evRoya = Ev(db, soja2526, "enfermedad", "Roya asiática (Phakopsora pachyrhizi)", F(2026, 1, 15), Severidad.Alta, "Pústulas en hojas del tercio inferior, incidencia ~20%.", ing, -32.283, -57.909, EstadoResolucion.ParcialmenteResuelto, 2);
        Tar(db, soja2526, "siembra", op1, ing, false, F(2025, 10, 18), 1800,
            [("semilla-soja", 12600, 0.75m)], [("sembradora", 180)]);
        var tRama = Tar(db, soja2526, "fumigacion", contr, ing, true, F(2025, 11, 24), 1440,
            [("glifosato", 360, 4.5m), ("2-4d", 180, 5.2m)], [("pulverizadora", 180)]);
        Link(db, evRama, tRama, SolucionoProblema.Si, F(2025, 12, 9), "Control >90% a los 15 días.", ing);
        var tRoya = Tar(db, soja2526, "fumigacion", contr, ing, true, F(2026, 1, 17), 1440,
            [("fungicida-triazol", 108, 28m)], [("pulverizadora", 180)]);
        Link(db, evRoya, tRoya, SolucionoProblema.Parcialmente, F(2026, 2, 3), "Se frenó el avance pero requirió segunda aplicación.", ing);
        Tar(db, soja2526, "cosecha", contr, ing, true, F(2026, 4, 22), 0, [], [("cosechadora", 180)]);

        // ---------- Soja 2026/27 (en curso) ----------
        var evYuyo = Ev(db, soja2627, "maleza", "Yuyo colorado (Amaranthus hybridus)", F(2026, 10, 28, 10), Severidad.Alta, "Nacimientos masivos post-lluvia, 2-4 hojas. Biotipo con sospecha de resistencia.", op1, -32.282, -57.913, EstadoResolucion.ParcialmenteResuelto, 2);
        var evLluvia = Ev(db, soja2627, "lluvia-intensa", null, F(2026, 11, 5, 18), Severidad.Media, "85 mm en 3 horas. Encharcamiento en bajo sur.", op2, -32.286, -57.915, EstadoResolucion.Abierto, 1);
        var evChinche = Ev(db, soja2627, "plaga", "Chinche verde (Nezara viridula)", F(2026, 11, 18, 11), Severidad.Media, "Umbral cercano: 1,5 chinches/m lineal en bordes.", ing, -32.280, -57.910, EstadoResolucion.EnTratamiento, 1);
        Tar(db, soja2627, "siembra", op1, ing, false, F(2026, 10, 2), 1980,
            [("semilla-soja", 13500, 0.78m)], [("sembradora", 180)]);
        var tYuyo = Tar(db, soja2627, "fumigacion", contr, ing, true, F(2026, 10, 31), 1440,
            [("glifosato", 360, 4.5m), ("cletodim", 90, 14m)], [("pulverizadora", 180)]);
        Link(db, evYuyo, tYuyo, SolucionoProblema.Parcialmente, F(2026, 11, 14), "Escapes en zona baja. Sugerir residual en próxima aplicación.", ing);
        var tChinche = Tar(db, soja2627, "fumigacion", contr, ing, true, null, 0, [], [], programada: D(2026, 12, 4),
            instrucciones: "Lambdacialotrina 0,15 L/ha. Aplicar con viento < 15 km/h.");
        Link(db, evChinche, tChinche);
        _ = evLluvia;

        // ---------- Maíz 2026/27 (en curso) ----------
        var evCogollero = Ev(db, maiz2627, "plaga", "Isoca cogollera (Spodoptera frugiperda)", F(2026, 11, 10), Severidad.Alta, "Daño en cogollo 30% de plantas en V6.", op2, -32.271, -57.902, EstadoResolucion.Resuelto, 2);
        var evGranizo = Ev(db, maiz2627, "granizada", null, F(2026, 11, 22, 16), Severidad.Media, "Granizo de 1 cm durante 10 min. Defoliación parcial.", op1, -32.272, -57.905, EstadoResolucion.EnTratamiento, 1);
        Tar(db, maiz2627, "siembra", op2, ing, false, F(2026, 9, 1), 2100,
            [("semilla-maiz", 168, 210m)], [("sembradora", 210)]);
        Tar(db, maiz2627, "fertilizacion", op2, ing, false, F(2026, 10, 5), 1050,
            [("urea", 31500, 0.65m)], [("fertilizadora", 210)]);
        var tCog = Tar(db, maiz2627, "fumigacion", contr, ing, true, F(2026, 11, 12), 1680,
            [("lambdacialotrina", 31.5, 22m)], [("pulverizadora", 210)]);
        Link(db, evCogollero, tCog, SolucionoProblema.Si, F(2026, 11, 19), "Sin larvas vivas en muestreo de 20 estaciones.", ing);
        var tMuestreo = Tar(db, maiz2627, "muestreo", op1, ing, false, null, 0, [], [], programada: D(2026, 12, 3),
            instrucciones: "Estimar % defoliación por estrato en 10 estaciones.");
        Link(db, evGranizo, tMuestreo);

        // ---------- Trigo 2026 (histórica, potrero en descanso) ----------
        var evFus = Ev(db, trigo26, "enfermedad", "Fusariosis de la espiga (Fusarium graminearum)", F(2026, 9, 25), Severidad.Alta, "Espiguillas blanqueadas, condiciones predisponentes.", ing, -32.291, -57.920, EstadoResolucion.NoResuelto, 1);
        Tar(db, trigo26, "siembra", op1, ing, false, F(2026, 5, 15), 950,
            [("semilla-trigo", 11400, 0.45m)], [("sembradora", 95)]);
        var tFus = Tar(db, trigo26, "fumigacion", contr, ing, true, F(2026, 9, 27), 760,
            [("fungicida-triazol", 57, 28m)], [("pulverizadora", 95)]);
        Link(db, evFus, tFus, SolucionoProblema.No, F(2026, 10, 15), "Aplicación tardía respecto a floración; pérdida estimada 15%.", ing);
        Tar(db, trigo26, "cosecha", contr, ing, true, F(2026, 11, 8), 0, [], [("cosechadora", 95)]);

        // ---------- Del Litoral ----------
        Ev(db, sojaO1, "sequia", null, F(2026, 11, 20), Severidad.Media, "30 días sin lluvias efectivas.", opLit, -33.12, -58.29, EstadoResolucion.Abierto, 1);
        Tar(db, sojaO1, "siembra", opLit, adminLit, false, F(2026, 10, 8), 1500, [("semilla-soja", 10500, 0.78m)], [("sembradora", 150)]);

        _ = superAdmin;
    }

    private static void Catalogos(MockStore db)
    {
        db.CatalogosData[Models.Catalogos.Cultivos] =
        [
            new() { Id = "soja", Nombre = "Soja" }, new() { Id = "maiz", Nombre = "Maíz" }, new() { Id = "trigo", Nombre = "Trigo" },
            new() { Id = "cebada", Nombre = "Cebada" }, new() { Id = "girasol", Nombre = "Girasol" }, new() { Id = "sorgo", Nombre = "Sorgo" }
        ];
        db.CatalogosData[Models.Catalogos.TiposEvento] =
        [
            new() { Id = "maleza", Nombre = "Maleza", Categoria = "Biológico" },
            new() { Id = "plaga", Nombre = "Plaga", Categoria = "Biológico" },
            new() { Id = "enfermedad", Nombre = "Enfermedad", Categoria = "Biológico" },
            new() { Id = "inundacion", Nombre = "Inundación", Categoria = "Climático" },
            new() { Id = "sequia", Nombre = "Sequía", Categoria = "Climático" },
            new() { Id = "lluvia-intensa", Nombre = "Lluvia intensa", Categoria = "Climático" },
            new() { Id = "granizada", Nombre = "Granizada", Categoria = "Climático" },
            new() { Id = "otro", Nombre = "Otro", Categoria = "Otro" }
        ];
        db.CatalogosData[Models.Catalogos.TiposTarea] =
        [
            new() { Id = "siembra", Nombre = "Siembra" }, new() { Id = "fumigacion", Nombre = "Fumigación" },
            new() { Id = "fertilizacion", Nombre = "Fertilización" }, new() { Id = "riego", Nombre = "Riego" },
            new() { Id = "cosecha", Nombre = "Cosecha" }, new() { Id = "muestreo", Nombre = "Toma de muestras" },
            new() { Id = "analisis-suelo", Nombre = "Análisis de suelo" }
        ];
        db.CatalogosData[Models.Catalogos.Insumos] =
        [
            new() { Id = "glifosato", Nombre = "Glifosato 66%", Categoria = "Herbicida", UnidadMedida = "L", CostoReferencia = 4.5m },
            new() { Id = "2-4d", Nombre = "2,4-D Amina", Categoria = "Herbicida", UnidadMedida = "L", CostoReferencia = 5.2m },
            new() { Id = "cletodim", Nombre = "Cletodim 24%", Categoria = "Herbicida", UnidadMedida = "L", CostoReferencia = 14m },
            new() { Id = "lambdacialotrina", Nombre = "Lambdacialotrina 5%", Categoria = "Insecticida", UnidadMedida = "L", CostoReferencia = 22m },
            new() { Id = "fungicida-triazol", Nombre = "Fungicida triazol + estrobilurina", Categoria = "Fungicida", UnidadMedida = "L", CostoReferencia = 28m },
            new() { Id = "urea", Nombre = "Urea granulada 46-0-0", Categoria = "Fertilizante", UnidadMedida = "kg", CostoReferencia = 0.65m },
            new() { Id = "fosfato", Nombre = "Fosfato diamónico 18-46-0", Categoria = "Fertilizante", UnidadMedida = "kg", CostoReferencia = 0.85m },
            new() { Id = "semilla-soja", Nombre = "Semilla soja GM 6.2", Categoria = "Semilla", UnidadMedida = "kg", CostoReferencia = 0.78m },
            new() { Id = "semilla-maiz", Nombre = "Semilla maíz híbrido", Categoria = "Semilla", UnidadMedida = "bolsa", CostoReferencia = 210m },
            new() { Id = "semilla-trigo", Nombre = "Semilla trigo", Categoria = "Semilla", UnidadMedida = "kg", CostoReferencia = 0.45m }
        ];
        db.CatalogosData[Models.Catalogos.Maquinaria] =
        [
            new() { Id = "pulverizadora", Nombre = "Pulverizadora autopropulsada 28 m", UnidadMedida = "ha", CostoReferencia = 9m },
            new() { Id = "sembradora", Nombre = "Sembradora neumática 16 surcos", UnidadMedida = "ha", CostoReferencia = 28m },
            new() { Id = "fertilizadora", Nombre = "Fertilizadora al voleo", UnidadMedida = "ha", CostoReferencia = 7m },
            new() { Id = "cosechadora", Nombre = "Cosechadora axial 9 m", UnidadMedida = "ha", CostoReferencia = 65m },
            new() { Id = "tractor", Nombre = "Tractor 180 HP", UnidadMedida = "h", CostoReferencia = 45m }
        ];
    }

    // ---------- Helpers ----------

    private static T Add<T>(MockStore db, List<T> tabla, T e, Usuario? autor = null, DateTimeOffset? fecha = null) where T : class, IEntidad
    {
        tabla.Add(e);
        db.Auditar(autor?.IdUsuario ?? Guid.Empty, typeof(T).Name, e.Id, "Crear", null, e, fecha ?? F(2025, 3, 1));
        return e;
    }

    private static Usuario U(MockStore db, Guid? empresa, string nombre, string email, params Rol[] roles) =>
        U(db, empresa, nombre, email, roles, false);

    private static Usuario U(MockStore db, Guid? empresa, string nombre, string email, Rol rol, bool externo) =>
        U(db, empresa, nombre, email, [rol], externo);

    private static Usuario U(MockStore db, Guid? empresa, string nombre, string email, Rol[] roles, bool externo) =>
        Add(db, db.Usuarios, new Usuario
        {
            IdUsuario = Guid.CreateVersion7(), IdEmpresa = empresa, NombreCompleto = nombre, Email = email,
            Roles = [.. roles], EsExterno = externo, Telefono = "09" + Random.Shared.Next(1000000, 9999999)
        });

    private static Establecimiento Est(MockStore db, Empresa emp, string nombre, string ubic, double lat, double lng, double ha, Usuario autor) =>
        Add(db, db.Establecimientos, new Establecimiento
        {
            IdEstablecimiento = Guid.CreateVersion7(), IdEmpresa = emp.IdEmpresa, Nombre = nombre,
            UbicacionDescripcion = ubic, Latitud = lat, Longitud = lng, SuperficieTotalHa = ha
        }, autor);

    private static Potrero Pot(MockStore db, Establecimiento est, string codigo, double ha, Usuario autor) =>
        Add(db, db.Potreros, new Potrero
        {
            IdPotrero = Guid.CreateVersion7(), IdEstablecimiento = est.IdEstablecimiento, NombreCodigo = codigo, SuperficieHa = ha,
            PoligonoLimites = $$"""{"type":"Polygon","coordinates":[[[{{est.Longitud:F4}},{{est.Latitud:F4}}],[{{est.Longitud + 0.01:F4}},{{est.Latitud:F4}}],[{{est.Longitud + 0.01:F4}},{{est.Latitud - 0.01:F4}}],[{{est.Longitud:F4}},{{est.Latitud:F4}}]]]}"""
        }, autor);

    private static Campana Camp(MockStore db, Potrero p, string cultivo, string nombre, DateOnly ini, DateOnly? fin, EstadoCampana estado, Usuario autor) =>
        Add(db, db.Campanas, new Campana
        {
            IdCampana = Guid.CreateVersion7(), IdPotrero = p.IdPotrero, IdCultivo = cultivo, NombreCampana = nombre,
            FechaInicio = ini, FechaFin = fin, EstadoCampana = estado
        }, autor, new DateTimeOffset(ini.AddDays(-5).ToDateTime(TimeOnly.MinValue)));

    private static Evento Ev(MockStore db, Campana c, string tipo, string? agente, DateTimeOffset fecha, Severidad sev, string desc,
        Usuario autor, double lat, double lng, EstadoResolucion res, int fotos)
    {
        var e = Add(db, db.Eventos, new Evento
        {
            IdEvento = Guid.CreateVersion7(), IdCampana = c.IdCampana, IdPotrero = c.IdPotrero, IdTipoEvento = tipo,
            SubtipoAgente = agente, FechaHoraOcurrencia = fecha, FechaHoraSincronizacion = fecha.AddHours(Random.Shared.Next(1, 30)),
            Latitud = lat, Longitud = lng, Severidad = sev, Descripcion = desc, IdUsuarioRegistro = autor.IdUsuario, EstadoResolucion = res
        }, autor, fecha.AddHours(2));
        for (var i = 0; i < fotos; i++)
        {
            var id = Guid.CreateVersion7();
            Add(db, db.Fotografias, new Fotografia
            {
                IdFotografia = id, IdEvento = e.IdEvento, UrlAlmacenamiento = $"img/foto-placeholder.svg?f={id:N}",
                HashIntegridadSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id.ToString()))),
                IdUsuarioAutor = autor.IdUsuario, FechaHoraCaptura = fecha.AddMinutes(2 + i),
                Latitud = lat + i * 0.0002, Longitud = lng - i * 0.0002
            }, autor, fecha.AddHours(2));
        }
        return e;
    }

    private static Tarea Tar(MockStore db, Campana c, string tipo, Usuario ejecutor, Usuario creador, bool contratista,
        DateTimeOffset? realizada, decimal manoObra, (string insumo, double cant, decimal unit)[] insumos, (string maq, double ha)[] maquinas,
        DateOnly? programada = null, string? instrucciones = null)
    {
        var t = Add(db, db.Tareas, new Tarea
        {
            IdTarea = Guid.CreateVersion7(), IdCampana = c.IdCampana, IdPotrero = c.IdPotrero, IdTipoTarea = tipo,
            IdUsuarioCreador = creador.IdUsuario, IdUsuarioEjecutor = ejecutor.IdUsuario, EsContratista = contratista,
            FechaProgramada = programada ?? (realizada is { } r ? DateOnly.FromDateTime(r.Date) : null),
            FechaHoraInicio = realizada?.AddHours(-4), FechaHoraRealizacion = realizada, CostoManoObraServicio = manoObra,
            EstadoTarea = realizada is null ? EstadoTarea.Pendiente : EstadoTarea.Realizada, Instrucciones = instrucciones
        }, creador, (realizada ?? F(2026, 11, 25)).AddDays(-3));

        var costosMaq = db.CatalogosData[Models.Catalogos.Maquinaria].ToDictionary(m => m.Id, m => m.CostoReferencia ?? 0);
        var unidades = db.CatalogosData[Models.Catalogos.Insumos].ToDictionary(m => m.Id, m => m.UnidadMedida ?? "");
        var ha = db.Potreros.First(p => p.IdPotrero == c.IdPotrero).SuperficieHa;
        foreach (var (insumo, cant, unit) in insumos)
            db.TareasInsumos.Add(new TareaInsumo
            {
                IdTareaInsumo = Guid.CreateVersion7(), IdTarea = t.IdTarea, IdInsumo = insumo, CantidadUtilizada = cant,
                UnidadMedida = unidades[insumo], DosisPorHa = Math.Round(cant / ha, 2), CostoUnitarioMomento = unit,
                CostoSubtotalInsumo = Math.Round((decimal)cant * unit, 2)
            });
        foreach (var (maq, horasHa) in maquinas)
            db.TareasMaquinaria.Add(new TareaMaquinaria
            {
                IdTareaMaquinaria = Guid.CreateVersion7(), IdTarea = t.IdTarea, IdMaquinaria = maq,
                HorasHectareasTrabajadas = horasHa, CostoAsociadoMaquinaria = (decimal)horasHa * costosMaq[maq]
            });
        db.RecalcularCosto(t.IdTarea);
        return t;
    }

    private static void Link(MockStore db, Evento e, Tarea t, SolucionoProblema? res = null, DateTimeOffset? comprobacion = null,
        string? obs = null, Usuario? evaluador = null)
    {
        db.EventosTareas.Add(new EventoTarea
        {
            IdEventoTarea = Guid.CreateVersion7(), IdEvento = e.IdEvento, IdTarea = t.IdTarea, SolucionoProblema = res,
            FechaHoraComprobacion = comprobacion, ObservacionesResultado = obs, IdUsuarioEvaluador = evaluador?.IdUsuario,
            TiempoTranscurridoHoras = comprobacion is { } c && t.FechaHoraRealizacion is { } r ? Math.Round((c - r).TotalHours, 1) : null
        });
    }
}
