namespace siga_desktop.Models;

/// <summary>Roles RBAC definidos en la sección 1 del SRS.</summary>
public enum Rol
{
    AdministradorGeneral,
    AdministradorEmpresa,
    IngenieroAgronomo,
    OperarioCampo,
    Contratista
}

/// <summary>Estado de registro común a todas las entidades auditables (RN-07: no hay borrado físico).</summary>
public enum EstadoRegistro
{
    Activo,
    Inactivo,
    Sustituido
}

public enum EstadoCampana
{
    Planificada,
    EnCurso,
    Finalizada,
    Cancelada
}

public enum EstadoTarea
{
    Pendiente,
    EnEjecucion,
    Realizada,
    Cancelada
}

public enum EstadoResolucion
{
    Abierto,
    EnTratamiento,
    Resuelto,
    ParcialmenteResuelto,
    NoResuelto
}

public enum Severidad
{
    Baja,
    Media,
    Alta,
    Critica
}

/// <summary>Resultado de la evaluación de efectividad (RF-17 / HU-07).</summary>
public enum SolucionoProblema
{
    Si,
    Parcialmente,
    No
}

public static class EnumTextos
{
    public static string Texto(this Rol r) => r switch
    {
        Rol.AdministradorGeneral => "Administrador General",
        Rol.AdministradorEmpresa => "Administrador de Empresa",
        Rol.IngenieroAgronomo => "Ingeniero Agrónomo",
        Rol.OperarioCampo => "Operario de Campo",
        Rol.Contratista => "Contratista Externo",
        _ => r.ToString()
    };

    public static string Texto(this EstadoCampana e) => e switch
    {
        EstadoCampana.EnCurso => "En curso",
        _ => e.ToString()
    };

    public static string Texto(this EstadoTarea e) => e switch
    {
        EstadoTarea.EnEjecucion => "En ejecución",
        _ => e.ToString()
    };

    public static string Texto(this EstadoResolucion e) => e switch
    {
        EstadoResolucion.EnTratamiento => "En tratamiento",
        EstadoResolucion.ParcialmenteResuelto => "Parcialmente resuelto",
        EstadoResolucion.NoResuelto => "No resuelto",
        _ => e.ToString()
    };

    public static string Texto(this SolucionoProblema s) => s switch
    {
        SolucionoProblema.Si => "Sí",
        _ => s.ToString()
    };

    public static string Texto(this TipoItemCronologia t) => t switch
    {
        TipoItemCronologia.Campana => "Campaña",
        TipoItemCronologia.Evaluacion => "Evaluación",
        TipoItemCronologia.Fotografia => "Fotografía",
        _ => t.ToString()
    };

    public static string Texto(this Severidad s) => s == Severidad.Critica ? "Crítica" : s.ToString();
}
