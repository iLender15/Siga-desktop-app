using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using siga_desktop.Models;
using siga_desktop.Services;

namespace siga_desktop.Components.Shared;

/// <summary>
/// Base de las páginas de SIGA: acceso a la API, sesión y catálogos,
/// y manejo uniforme de carga y errores.
/// </summary>
public abstract class SigaPage : ComponentBase
{
    [Inject] protected SigaApi Api { get; set; } = default!;
    [Inject] protected SessionState Sesion { get; set; } = default!;
    [Inject] protected Lookup L { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;
    [Inject] protected Exportador Exportar { get; set; } = default!;
    [Inject] protected ILogger<SigaPage> Logger { get; set; } = default!;

    protected bool Cargando { get; set; } = true;
    protected bool Guardando { get; set; }
    protected string? Error { get; set; }
    protected string? Exito { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        Cargando = true;
        Error = null;
        await EjecutarAsync(CargarAsync);
        Cargando = false;
    }

    /// <summary>Carga de datos de la página. Se ejecuta al entrar y al cambiar parámetros de ruta.</summary>
    protected virtual Task CargarAsync() => Task.CompletedTask;

    /// <summary>Recarga los datos conservando el mensaje de éxito de la operación previa.</summary>
    protected async Task RecargarAsync()
    {
        var exito = Exito;
        await EjecutarAsync(CargarAsync);
        Exito ??= exito;
        StateHasChanged();
    }

    /// <summary>Ejecuta una operación mostrando el error de la API en lugar de romper el circuito.</summary>
    protected async Task<bool> EjecutarAsync(Func<Task> accion, string? mensajeExito = null)
    {
        Error = null;
        Exito = null;
        try
        {
            await accion();
            Exito = mensajeExito;
            return true;
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
            if (ex.StatusCode == 401) Nav.NavigateTo("login");
        }
        catch (JsonException ex)
        {
            Logger.LogError(ex, "Respuesta inesperada de la API");
            Error = "El servidor devolvió una respuesta inesperada.";
        }
        catch (JSDisconnectedException)
        {
            // El usuario cerró la pestaña durante la operación.
        }
        return false;
    }

    /// <summary>Guardado con indicador de progreso (deshabilita botones mientras dura).</summary>
    protected async Task<bool> GuardarAsync(Func<Task> accion, string mensajeExito)
    {
        Guardando = true;
        try { return await EjecutarAsync(accion, mensajeExito); }
        finally { Guardando = false; }
    }

    protected bool Puede(params Rol[] roles) => Sesion.TieneRol(roles);

    protected Task ImprimirAsync() => JS.InvokeVoidAsync("siga.imprimir").AsTask();

    protected static readonly CultureInfo Uy = new("es-UY");

    protected static string Fecha(DateTimeOffset? d) => d is { } v ? Hora.ALocal(v).ToString("dd/MM/yyyy HH:mm") : "—";
    protected static string Fecha(DateOnly? d) => d?.ToString("dd/MM/yyyy") ?? "—";
    protected static string Dinero(decimal? v) => v is null ? "—" : string.Format(Uy, "US$ {0:N2}", v);
    protected static string Num(double? v, int decimales = 2) => v?.ToString("N" + decimales, Uy) ?? "—";
    protected static string Ha(double? v) => v is null ? "—" : $"{Num(v)} ha";
    protected static string Horas(double? h) => h switch
    {
        null => "—",
        < 48 => $"{Num(h, 1)} h",
        _ => $"{Num(h / 24, 1)} días"
    };

    protected static string Corto(Guid id) => id.ToString()[..8];
}
