using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace siga_desktop.Services;

/// <summary>
/// Almacén en memoria de archivos de corta vida servidos por <c>/archivo/{token}</c>.
/// Permite mostrar en un &lt;img&gt; las fotografías que la API sólo entrega con JWT, sin exponer el token:
/// el circuito descarga el binario con las credenciales del usuario y publica una URL aleatoria e imposible de adivinar.
/// </summary>
public sealed class ArchivosTemporales : IDisposable
{
    /// <summary>Caché propia con tope de 256 MB para que un pico de fotos no agote la memoria del servidor.</summary>
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 256L * 1024 * 1024 });

    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(30);

    public sealed record Archivo(byte[] Contenido, string TipoContenido, string? NombreDescarga);

    public string Publicar(byte[] contenido, string tipoContenido, string? nombreDescarga = null)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        cache.Set(Clave(token), new Archivo(contenido, tipoContenido, nombreDescarga), new MemoryCacheEntryOptions
        {
            SlidingExpiration = Vigencia,
            Size = contenido.Length
        });
        return $"archivo/{token}";
    }

    public Archivo? Obtener(string token) => cache.Get<Archivo>(Clave(token));

    public bool Existe(string url) => Obtener(url[(url.LastIndexOf('/') + 1)..]) is not null;

    private static string Clave(string token) => "siga.archivo." + token;

    public void Dispose() => cache.Dispose();
}

/// <summary>Caché por circuito de las URLs temporales de fotografías ya descargadas.</summary>
public sealed class Evidencias(SigaApi api, ArchivosTemporales archivos)
{
    private readonly Dictionary<Guid, Task<string>> _urls = [];

    public Task<string> UrlAsync(Guid idFotografia)
    {
        if (_urls.TryGetValue(idFotografia, out var t) && !t.IsFaulted && (!t.IsCompletedSuccessfully || archivos.Existe(t.Result))) return t;
        return _urls[idFotografia] = CargarAsync(idFotografia);
    }

    private async Task<string> CargarAsync(Guid id)
    {
        var (contenido, tipo) = await api.ArchivoFotografiaAsync(id);
        return archivos.Publicar(contenido, tipo);
    }
}
