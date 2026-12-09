using System.Globalization;
using System.Text;
using Microsoft.JSInterop;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>Columna de una exportación CSV.</summary>
public sealed record Columna<T>(string Titulo, Func<T, object?> Valor);

/// <summary>
/// Exportación de listados y reportes a CSV compatible con Excel en configuración regional uruguaya
/// (separador «;», coma decimal, UTF-8 con BOM). El archivo se descarga desde <c>/archivo/{token}</c>.
/// </summary>
public sealed class Exportador(ArchivosTemporales archivos, IJSRuntime js)
{
    private static readonly CultureInfo Uy = new("es-UY");

    public Task CsvAsync<T>(string nombreBase, IEnumerable<T> filas, params Columna<T>[] columnas)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', columnas.Select(c => Celda(c.Titulo))));
        foreach (var fila in filas)
            sb.AppendLine(string.Join(';', columnas.Select(c => Celda(Formatear(c.Valor(fila))))));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var nombre = $"{nombreBase}_{Hora.Ahora:yyyyMMdd_HHmm}.csv";
        var url = archivos.Publicar(bytes, "text/csv; charset=utf-8", nombre);
        return js.InvokeVoidAsync("siga.descargar", url, nombre).AsTask();
    }

    private static string Formatear(object? v) => v switch
    {
        null => "",
        DateTimeOffset d => Hora.ALocal(d).ToString("yyyy-MM-dd HH:mm"),
        DateOnly d => d.ToString("yyyy-MM-dd"),
        bool b => b ? "Sí" : "No",
        decimal m => m.ToString("0.##", Uy),
        double x => x.ToString("0.####", Uy),
        IFormattable f => f.ToString(null, Uy),
        _ => v.ToString() ?? ""
    };

    private static string Celda(string s) =>
        s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
}
