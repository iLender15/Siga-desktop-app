namespace siga_desktop.Models;

/// <summary>
/// Hora oficial de Uruguay (America/Montevideo). La API devuelve instantes en UTC y espera
/// fechas-hora con desplazamiento; la interfaz siempre muestra y captura hora local de Uruguay,
/// independientemente de la zona horaria del servidor donde corre el cliente.
/// </summary>
public static class Hora
{
    public static readonly TimeZoneInfo Zona = BuscarZona();

    private static TimeZoneInfo BuscarZona()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Montevideo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.CreateCustomTimeZone("UY", TimeSpan.FromHours(-3), "Uruguay", "UYT"); }
    }

    public static DateTimeOffset Ahora => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zona);

    public static DateOnly Hoy => DateOnly.FromDateTime(Ahora.DateTime);

    public static DateTimeOffset ALocal(DateTimeOffset instante) => TimeZoneInfo.ConvertTime(instante, Zona);

    /// <summary>Interpreta una fecha-hora "de pared" como hora de Uruguay.</summary>
    public static DateTimeOffset DesdeLocal(DateTime local)
    {
        var sinZona = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(sinZona, Zona.GetUtcOffset(sinZona));
    }

    /// <summary>Hora actual sin segundos (para valores iniciales de formularios).</summary>
    public static DateTimeOffset AhoraMinutos
    {
        get { var a = Ahora; return a.AddTicks(-(a.Ticks % TimeSpan.TicksPerMinute)); }
    }
}
