namespace siga_desktop.Models;

// ---------- Autenticación (RNF-05: JWT + Refresh Token) ----------

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public class AuthResponse
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public DateTimeOffset ExpiraEn { get; set; }
    public Usuario Usuario { get; set; } = new();
}

// ---------- Comandos específicos ----------

public record CambioEstadoCampanaRequest(EstadoCampana NuevoEstado, DateOnly? Fecha);

/// <summary>Crea una tarea y, opcionalmente, la vincula a los eventos que la originan (RF-14, RN-05).</summary>
public class CrearTareaRequest
{
    public Tarea Tarea { get; set; } = new();
    public List<Guid> IdEventosOrigen { get; set; } = [];
}

public class EvaluacionRequest
{
    public SolucionoProblema SolucionoProblema { get; set; } = SolucionoProblema.Si;
    public DateTimeOffset FechaHoraComprobacion { get; set; } = DateTimeOffset.Now;
    public string? ObservacionesResultado { get; set; }
}

public class FiltroAuditoria
{
    public string? Entidad { get; set; }
    public Guid? IdUsuario { get; set; }
    public Guid? IdRegistro { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
}

public class PaginaResultado<T>
{
    public List<T> Items { get; set; } = [];
    public int Total { get; set; }
}

// ---------- Reportes (Módulo 7) ----------

public class CostoCampanaReporte
{
    public Guid IdCampana { get; set; }
    public decimal TotalInsumos { get; set; }
    public decimal TotalMaquinaria { get; set; }
    public decimal TotalManoObraInterna { get; set; }
    public decimal TotalContratistas { get; set; }
    public decimal Total => TotalInsumos + TotalMaquinaria + TotalManoObraInterna + TotalContratistas;
    public double SuperficieHa { get; set; }
    public List<CostoTareaLinea> Tareas { get; set; } = [];
}

public class CostoTareaLinea
{
    public Guid IdTarea { get; set; }
    public string IdTipoTarea { get; set; } = "";
    public DateTimeOffset? FechaRealizacion { get; set; }
    public bool EsContratista { get; set; }
    public decimal Insumos { get; set; }
    public decimal Maquinaria { get; set; }
    public decimal ManoObra { get; set; }
    public decimal Total => Insumos + Maquinaria + ManoObra;
}

public enum TipoItemCronologia { Evento, Tarea, Fotografia, Evaluacion, Campana }

public class ItemCronologia
{
    public DateTimeOffset Fecha { get; set; }
    public TipoItemCronologia Tipo { get; set; }
    public string Titulo { get; set; } = "";
    public string? Detalle { get; set; }
    public Guid? IdReferencia { get; set; }
    public Guid? IdUsuario { get; set; }
}

public class FiltroReporte
{
    public Guid? IdEstablecimiento { get; set; }
    public Guid? IdPotrero { get; set; }
    public Guid? IdCampana { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
}

public class FilaFitosanitaria
{
    public Guid IdEvento { get; set; }
    public Guid IdEstablecimiento { get; set; }
    public Guid IdPotrero { get; set; }
    public Guid IdCampana { get; set; }
    public string IdTipoEvento { get; set; } = "";
    public string? SubtipoAgente { get; set; }
    public Severidad Severidad { get; set; }
    public DateTimeOffset FechaHoraOcurrencia { get; set; }
    public Guid IdUsuarioRegistro { get; set; }
}

public class FilaTrazabilidad
{
    public Evento Evento { get; set; } = new();
    public List<TareaRespuesta> Tareas { get; set; } = [];
}

public class TareaRespuesta
{
    public Tarea Tarea { get; set; } = new();
    public EventoTarea Vinculo { get; set; } = new();
    public List<TareaInsumo> Insumos { get; set; } = [];
    public List<TareaMaquinaria> Maquinaria { get; set; } = [];
}
