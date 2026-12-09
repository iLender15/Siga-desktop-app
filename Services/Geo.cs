using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using siga_desktop.Models;

namespace siga_desktop.Services;

/// <summary>
/// Utilidades geográficas del cliente: conversión entre vértices del mapa ([lat, lng]) y GeoJSON ([lng, lat]),
/// área geodésica aproximada e importación de límites desde KML o GeoJSON (RF-07).
/// </summary>
public static class Geo
{
    private const double RadioTierra = 6378137;

    /// <summary>Crea un Polygon GeoJSON con el anillo cerrado a partir de vértices [lat, lng].</summary>
    public static PoligonoGeoJsonDto? DesdeVertices(IReadOnlyList<double[]> latLng)
    {
        if (latLng.Count < 3) return null;
        var anillo = latLng.Select(v => new[] { Math.Round(v[1], 7), Math.Round(v[0], 7) }).ToList();
        anillo.Add(anillo[0]);
        return new PoligonoGeoJsonDto { Coordinates = [anillo.ToArray()] };
    }

    /// <summary>Vértices [lat, lng] del anillo exterior, sin repetir el cierre.</summary>
    public static List<double[]> Vertices(PoligonoGeoJsonDto? poligono)
    {
        if (poligono?.Coordinates is not { Length: > 0 } c || c[0].Length == 0) return [];
        var anillo = c[0].Select(p => new[] { p[1], p[0] }).ToList();
        if (anillo.Count > 1 && anillo[0][0] == anillo[^1][0] && anillo[0][1] == anillo[^1][1]) anillo.RemoveAt(anillo.Count - 1);
        return anillo;
    }

    /// <summary>Área en hectáreas del anillo exterior menos los huecos (fórmula esférica, error &lt; 0,5 % en potreros).</summary>
    public static double AreaHa(PoligonoGeoJsonDto? poligono)
    {
        if (poligono?.Coordinates is not { Length: > 0 } anillos) return 0;
        var total = AreaAnilloM2(anillos[0]) - anillos.Skip(1).Sum(AreaAnilloM2);
        return Math.Round(Math.Max(total, 0) / 10_000, 4);
    }

    private static double AreaAnilloM2(double[][] anillo)
    {
        if (anillo.Length < 3) return 0;
        double suma = 0;
        for (var i = 0; i < anillo.Length; i++)
        {
            var p1 = anillo[i];
            var p2 = anillo[(i + 1) % anillo.Length];
            suma += Rad(p2[0] - p1[0]) * (2 + Math.Sin(Rad(p1[1])) + Math.Sin(Rad(p2[1])));
        }
        return Math.Abs(suma * RadioTierra * RadioTierra / 2);
    }

    /// <summary>Centro (promedio de vértices) del anillo exterior.</summary>
    public static CoordenadaDto? Centro(PoligonoGeoJsonDto? poligono)
    {
        var v = Vertices(poligono);
        return v.Count == 0 ? null : CoordenadaDto.De(v.Average(p => p[0]), v.Average(p => p[1]));
    }

    private static double Rad(double grados) => grados * Math.PI / 180;

    // ---------------- Importación ----------------

    /// <summary>Lee el primer polígono de un archivo KML o GeoJSON. Lanza <see cref="FormatException"/> con un mensaje para el usuario.</summary>
    public static PoligonoGeoJsonDto Importar(string contenido, string nombreArchivo)
    {
        var texto = contenido.TrimStart('﻿', ' ', '\r', '\n', '\t');
        var poligono = texto.StartsWith('<') || nombreArchivo.EndsWith(".kml", StringComparison.OrdinalIgnoreCase)
            ? DesdeKml(texto)
            : DesdeGeoJson(texto);
        Validar(poligono);
        return poligono;
    }

    private static PoligonoGeoJsonDto DesdeKml(string kml)
    {
        XDocument doc;
        try { doc = XDocument.Parse(kml); }
        catch (System.Xml.XmlException ex) { throw new FormatException($"El archivo KML no es XML válido: {ex.Message}"); }

        var poly = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Polygon")
                   ?? throw new FormatException("El archivo KML no contiene ningún elemento <Polygon>.");

        static double[][] Anillo(XElement contenedor)
        {
            var coords = contenedor.Descendants().FirstOrDefault(e => e.Name.LocalName == "coordinates")?.Value
                         ?? throw new FormatException("Un anillo del KML no tiene <coordinates>.");
            return coords.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Split(','))
                .Select(p => new[] { Num(p[0]), Num(p.Length > 1 ? p[1] : throw new FormatException("Coordenada KML incompleta.")) })
                .ToArray();
        }

        var exterior = poly.Elements().FirstOrDefault(e => e.Name.LocalName == "outerBoundaryIs")
                       ?? throw new FormatException("El polígono KML no tiene <outerBoundaryIs>.");
        var anillos = new List<double[][]> { Cerrar(Anillo(exterior)) };
        anillos.AddRange(poly.Elements().Where(e => e.Name.LocalName == "innerBoundaryIs").Select(e => Cerrar(Anillo(e))));
        return new PoligonoGeoJsonDto { Coordinates = anillos.ToArray() };
    }

    private static PoligonoGeoJsonDto DesdeGeoJson(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException ex) { throw new FormatException($"El archivo GeoJSON no es JSON válido: {ex.Message}"); }

        using (doc)
        {
            var geometria = BuscarPoligono(doc.RootElement)
                            ?? throw new FormatException("El GeoJSON no contiene una geometría Polygon o MultiPolygon.");
            var tipo = geometria.GetProperty("type").GetString();
            var coords = geometria.GetProperty("coordinates");
            if (string.Equals(tipo, "MultiPolygon", StringComparison.OrdinalIgnoreCase)) coords = coords[0];

            var anillos = coords.EnumerateArray()
                .Select(a => Cerrar(a.EnumerateArray().Select(p => new[] { p[0].GetDouble(), p[1].GetDouble() }).ToArray()))
                .ToArray();
            return new PoligonoGeoJsonDto { Coordinates = anillos };
        }
    }

    private static JsonElement? BuscarPoligono(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("type", out var t)) return null;
        switch (t.GetString())
        {
            case "Polygon" or "MultiPolygon":
                return e;
            case "Feature":
                return e.TryGetProperty("geometry", out var g) ? BuscarPoligono(g) : null;
            case "FeatureCollection":
                if (e.TryGetProperty("features", out var fs))
                    foreach (var f in fs.EnumerateArray())
                        if (BuscarPoligono(f) is { } p) return p;
                return null;
            case "GeometryCollection":
                if (e.TryGetProperty("geometries", out var gs))
                    foreach (var x in gs.EnumerateArray())
                        if (BuscarPoligono(x) is { } p) return p;
                return null;
            default:
                return null;
        }
    }

    private static double[][] Cerrar(double[][] anillo)
    {
        if (anillo.Length > 0 && (anillo[0][0] != anillo[^1][0] || anillo[0][1] != anillo[^1][1]))
            anillo = [.. anillo, anillo[0]];
        return anillo;
    }

    private static void Validar(PoligonoGeoJsonDto p)
    {
        if (p.Coordinates.Length == 0 || p.Coordinates[0].Length < 4)
            throw new FormatException("El polígono debe tener al menos 3 vértices distintos.");
        foreach (var pos in p.Coordinates.SelectMany(a => a))
            if (pos[0] is < -180 or > 180 || pos[1] is < -90 or > 90)
                throw new FormatException("Las coordenadas deben estar en WGS 84 (longitud, latitud en grados).");
    }

    private static double Num(string s) =>
        double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new FormatException($"Coordenada inválida: '{s}'.");
}

/// <summary>Elemento a dibujar en un <c>Mapa</c>. Coordenadas en [latitud, longitud].</summary>
public sealed record CapaMapa(
    string Tipo, double[][] Coordenadas, string? Color = null, string? Etiqueta = null, string? Detalle = null,
    string? Url = null, double? Radio = null, double? Peso = null)
{
    public const string Poligono = "poligono";
    public const string Punto = "punto";
    public const string Celda = "celda";

    public static CapaMapa? DePoligono(PoligonoGeoJsonDto? p, string color, string etiqueta, string? detalle = null, string? url = null) =>
        Geo.Vertices(p) is { Count: >= 3 } v ? new(Poligono, v.ToArray(), color, etiqueta, detalle, url) : null;

    public static CapaMapa? DePunto(double? lat, double? lng, string color, string etiqueta, string? detalle = null, string? url = null, double? radio = null) =>
        lat is { } a && lng is { } b ? new(Punto, [[a, b]], color, etiqueta, detalle, url, radio) : null;

    public static string ColorSeveridad(string severidad) => severidad switch
    {
        Severidades.Critica => "#212529",
        Severidades.Alta => "#c62828",
        Severidades.Media => "#ef6c00",
        _ => "#f9a825"
    };
}
