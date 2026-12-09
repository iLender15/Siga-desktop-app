using System.Text.Json;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>Presentación de los cambios registrados en la bitácora de auditoría (RF-05).</summary>
public static class AuditoriaFormato
{
    public sealed record Cambio(string Campo, string? Antes, string? Despues);

    private static readonly HashSet<string> Ocultos = new(StringComparer.OrdinalIgnoreCase)
    {
        "password_hash", "passwordHash", "PasswordHash", "token_hash", "TokenHash"
    };

    /// <summary>Campos que cambiaron entre el estado anterior y el nuevo (todos los campos en un alta).</summary>
    public static List<Cambio> Cambios(AuditoriaResponse a)
    {
        var antes = Plano(a.DatosAnteriores);
        var despues = Plano(a.DatosNuevos);
        return antes.Keys.Union(despues.Keys)
            .Where(k => !Ocultos.Contains(k))
            .Select(k => new Cambio(k, antes.GetValueOrDefault(k), despues.GetValueOrDefault(k)))
            .Where(c => c.Antes != c.Despues)
            .ToList();
    }

    private static Dictionary<string, string?> Plano(JsonElement? e)
    {
        var d = new Dictionary<string, string?>();
        if (e is not { ValueKind: JsonValueKind.Object } obj) return d;
        foreach (var p in obj.EnumerateObject())
            d[p.Name] = p.Value.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.String => p.Value.GetString(),
                _ => p.Value.GetRawText()
            };
        return d;
    }

    public static string Campo(string c) => c.Replace('_', ' ');

    public static string Valor(string? v) => v switch
    {
        null => "∅",
        { Length: > 80 } => v[..77] + "…",
        _ => v
    };

    public static string TextoEntidad(string e) => e switch
    {
        "empresa" => "Empresa",
        "usuario" => "Usuario",
        "establecimiento" => "Establecimiento",
        "responsable_establecimiento" => "Responsable",
        "potrero" => "Potrero",
        "campana" => "Campaña",
        "evento" => "Evento",
        "tarea" => "Tarea",
        "evento_tarea" => "Evaluación evento-tarea",
        "tarea_insumo" => "Insumo de tarea",
        "tarea_maquinaria" => "Maquinaria de tarea",
        "fotografia" => "Fotografía",
        "cultivo" => "Cultivo",
        "tipo_evento" => "Tipo de evento",
        "tipo_tarea" => "Tipo de tarea",
        "insumo" => "Insumo",
        "maquinaria" => "Maquinaria",
        _ => e
    };

    public static readonly string[] Entidades =
    [
        "empresa", "usuario", "establecimiento", "responsable_establecimiento", "potrero", "campana", "evento", "tarea",
        "evento_tarea", "tarea_insumo", "tarea_maquinaria", "fotografia", "cultivo", "tipo_evento", "tipo_tarea", "insumo", "maquinaria"
    ];

    /// <summary>Ruta de la pantalla del registro auditado, si existe.</summary>
    public static string? Ruta(string entidad, Guid id) => entidad switch
    {
        "establecimiento" => $"establecimientos/{id}",
        "potrero" => $"potreros/{id}",
        "campana" => $"campanas/{id}",
        "evento" => $"eventos/{id}",
        "tarea" => $"tareas/{id}",
        _ => null
    };
}
