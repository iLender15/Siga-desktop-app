using siga_desktop.Models;
using siga_desktop.Services;

namespace siga_desktop.Components.Pages.Reportes;

public partial class ReporteZonas
{
    private ZonasProblematicasResponse? _r;
    private List<CapaMapa?> _capas = [];

    protected override async Task ConsultarAsync()
    {
        _r = await Api.ReporteZonasAsync(FiltroPagina(100));
        await DibujarAsync();
    }

    private async Task DibujarAsync()
    {
        if (_r?.Potreros is { } pot)
        {
            var max = pot.Items.Count == 0 ? 1 : pot.Items.Max(p => p.EventosPorHectarea ?? 0);
            // Polígonos de los potreros afectados (en paralelo, sólo los de la página).
            var detalles = await Task.WhenAll(pot.Items.Select(async p =>
            {
                try { return await Api.PotreroAsync(p.IdPotrero); } catch (ApiException) { return null; }
            }));
            _capas = pot.Items.Select((p, i) =>
            {
                var peso = max <= 0 ? 0.5 : (p.EventosPorHectarea ?? 0) / max;
                var detalle = $"{p.CantidadEventos} eventos · {Num(p.EventosPorHectarea)} ev/ha · {p.TipoMasFrecuente}";
                return CapaMapa.DePoligono(detalles[i]?.PoligonoLimites, Color(peso), $"{p.Potrero} ({p.Establecimiento})", detalle, $"potreros/{p.IdPotrero}") is { } poligono
                    ? poligono with { Peso = 0.25 + 0.55 * peso }
                    : CapaMapa.DePunto(p.Latitud, p.Longitud, Color(peso), p.Potrero, detalle, $"potreros/{p.IdPotrero}", 6 + 10 * peso);
            }).ToList();
        }
        else if (_r?.Celdas is { } celdas)
        {
            var max = celdas.Items.Count == 0 ? 1 : celdas.Items.Max(c => c.CantidadEventos);
            var radio = (_r.TamanoCeldaMetros ?? 100) / 2.0;
            _capas = celdas.Items.Select(c =>
            {
                var peso = (double)c.CantidadEventos / max;
                return (CapaMapa?)new CapaMapa(CapaMapa.Celda, [[c.Latitud, c.Longitud]], Color(peso), $"{c.CantidadEventos} eventos",
                    $"Biológicos {c.EventosBiologicos} · climáticos {c.EventosClimaticos} · {c.TipoMasFrecuente}", Radio: radio, Peso: peso);
            }).ToList();
        }
    }

    /// <summary>Escala de calor naranja → rojo oscuro.</summary>
    private static string Color(double peso) => peso switch
    {
        < 0.2 => "#ffcc80",
        < 0.4 => "#ffa726",
        < 0.6 => "#ef6c00",
        < 0.8 => "#d84315",
        _ => "#b71c1c"
    };

    private Task CsvAsync() => ExportarAsync(async () =>
    {
        if (_r?.Agrupacion == "celda")
        {
            var filas = await TodoAsync(async f => (await Api.ReporteZonasAsync(f)).Celdas ?? PaginaResultado<ZonaCeldaFila>.Vacia());
            await Exportar.CsvAsync("zonas_celdas", filas,
                new Columna<ZonaCeldaFila>("Latitud", c => c.Latitud), new("Longitud", c => c.Longitud), new("Eventos", c => c.CantidadEventos),
                new("Biológicos", c => c.EventosBiologicos), new("Climáticos", c => c.EventosClimaticos), new("Potreros afectados", c => c.PotrerosAfectados),
                new("Tipo más frecuente", c => c.TipoMasFrecuente), new("Último evento", c => c.UltimoEvento));
        }
        else
        {
            var filas = await TodoAsync(async f => (await Api.ReporteZonasAsync(f)).Potreros ?? PaginaResultado<ZonaPotreroFila>.Vacia());
            await Exportar.CsvAsync("zonas_potreros", filas,
                new Columna<ZonaPotreroFila>("Establecimiento", p => p.Establecimiento), new("Potrero", p => p.Potrero), new("Superficie (ha)", p => p.SuperficieHa),
                new("Eventos", p => p.CantidadEventos), new("Biológicos", p => p.EventosBiologicos), new("Climáticos", p => p.EventosClimaticos),
                new("Campañas afectadas", p => p.CampanasAfectadas), new("Eventos por ha", p => p.EventosPorHectarea),
                new("Tipo más frecuente", p => p.TipoMasFrecuente), new("Último evento", p => p.UltimoEvento), new("Latitud", p => p.Latitud), new("Longitud", p => p.Longitud));
        }
    });
}
