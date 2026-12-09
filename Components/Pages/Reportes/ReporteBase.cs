using Microsoft.AspNetCore.Components;
using siga_desktop.Components.Shared;
using siga_desktop.Models;

namespace siga_desktop.Components.Pages.Reportes;

/// <summary>Base de cada reporte: recarga sólo cuando cambia la versión de la consulta (botón «Generar»).</summary>
public abstract class ReporteBase : SigaPage
{
    [Parameter, EditorRequired] public FiltroReporte Filtro { get; set; } = new();
    [Parameter] public int Version { get; set; }

    private int _version = -1;
    protected int Pagina { get; private set; } = 1;

    protected override async Task CargarAsync()
    {
        if (_version == Version) return;
        _version = Version;
        Pagina = 1;
        await ConsultarAsync();
    }

    protected abstract Task ConsultarAsync();

    protected FiltroReporte FiltroPagina(int tamano = 50)
    {
        var f = Filtro.Clonar();
        f.Pagina = Pagina;
        f.Tamano = tamano;
        return f;
    }

    protected async Task IrAAsync(int p)
    {
        Pagina = p;
        await EjecutarAsync(ConsultarAsync);
        StateHasChanged();
    }

    /// <summary>Todas las páginas de un reporte paginado (para exportar).</summary>
    protected async Task<List<T>> TodoAsync<T>(Func<FiltroReporte, Task<PaginaResultado<T>>> consulta, int maximo = 20_000)
    {
        var f = Filtro.Clonar();
        f.Tamano = FiltroPaginado.TamanoMaximo;
        var todo = new List<T>();
        for (f.Pagina = 1; todo.Count < maximo; f.Pagina++)
        {
            var p = await consulta(f);
            todo.AddRange(p.Items);
            if (f.Pagina >= p.TotalPaginas) break;
        }
        return todo;
    }

    protected Task ExportarAsync(Func<Task> exportacion) => GuardarAsync(exportacion, "Exportación generada.");
}
