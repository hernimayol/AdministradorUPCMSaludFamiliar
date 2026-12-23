namespace ISSUNNE.Api.Planillas;

/// <summary>AtencionSaludFamiliar no es una hoja de las planillas: sus datos se cargan solo desde la ficha.</summary>
public enum TipoHoja { RegistroUpcm, SeguimientoUpcm, SaludFamiliar, AtencionSaludFamiliar }

public enum TipoDato
{
    Texto,
    Entero,
    Decimal,
    Fecha,
    /// <summary>Sí, No o sin dato.</summary>
    SiNo,
    /// <summary>Se guarda como texto: admite Sí, No, Pendiente y otras respuestas.</summary>
    Respuesta,
    /// <summary>Un factor de riesgo: Sí, No, o un texto que queda como detalle.</summary>
    Factor,
    /// <summary>Pesos, o un texto (por ejemplo "en proceso") que queda como observación.</summary>
    Importe
}

/// <summary>A qué tabla va el dato.</summary>
public enum Destino
{
    /// <summary>No va directo a una columna: lo resuelven el importador y el exportador.</summary>
    Especial,
    Paciente,
    /// <summary>RegistroUPCM o RegistroSaludFamiliar, según la hoja.</summary>
    Registro,
    Factor,
    Atencion,
    Seguimiento,
    Gasto
}

/// <param name="Clave">Nombre de la columna en la API.</param>
/// <param name="Titulo">Encabezado en las planillas que genera el sistema.</param>
/// <param name="Propiedad">Propiedad de la entidad de destino, o código de factor o de categoría de gasto.</param>
public sealed record Columna(string Clave, string Titulo, TipoDato Tipo, Destino Destino = Destino.Especial, string Propiedad = "")
{
    /// <summary>Otros encabezados con los que aparece en las planillas que se usan hoy.</summary>
    public string[] Alias { get; init; } = [];
    public decimal Minimo { get; init; } = 0;
    public decimal Maximo { get; init; } = short.MaxValue;
    /// <summary>Lista desplegable en la planilla generada.</summary>
    public string[] Opciones { get; init; } = [];
    /// <summary>False: se acepta al importar, pero no está en las planillas que genera el sistema.</summary>
    public bool EnPlanilla { get; init; } = true;
    /// <summary>La fecha puede ser posterior a hoy.</summary>
    public bool Futura { get; init; }
    /// <summary>Si ya había otro valor se conserva sin avisar: la edad, por ejemplo, cambia entre una visita y otra.</summary>
    public bool SinAviso { get; init; }
}

public sealed record Hoja(TipoHoja Tipo, string Nombre, IReadOnlyList<Columna> Columnas)
{
    public string Programa => Tipo is TipoHoja.SaludFamiliar or TipoHoja.AtencionSaludFamiliar ? "SALUD_FAMILIAR" : "UPCM";

    private readonly Dictionary<string, Columna> _porEncabezado = Columnas
        .SelectMany(c => c.Alias.Append(c.Titulo).Select(Catalogo.Normalizar).Distinct().Select(t => (Texto: t, Columna: c)))
        .ToDictionary(x => x.Texto, x => x.Columna);

    public Columna? PorEncabezado(string encabezado) => _porEncabezado.GetValueOrDefault(Catalogo.Normalizar(encabezado));
    public Columna? PorClave(string clave) => Columnas.FirstOrDefault(c => c.Clave == clave);
}
