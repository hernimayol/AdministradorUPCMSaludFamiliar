using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>
/// Cuándo le toca repetir la HbA1c a un paciente de UPCM. Según la guía de la ADA (Standards of Care, sección 6):
/// cada 3 meses si no está en meta y cada 6 si está en meta. Es para quienes tienen diabetes: no corresponde si en los
/// factores de riesgo dice que no tiene DM2. Si no se respondió, corresponde cuando ya tiene alguna HbA1c cargada.
/// </summary>
public static class ControlHbA1c
{
    public const string AlDia = "AL_DIA";
    public const string Proxima = "PROXIMA";
    public const string Vencida = "VENCIDA";
    public const string SinDato = "SIN_DATO";
    public const string NoCorresponde = "NO_CORRESPONDE";

    public const int MesesEnMeta = 6;
    public const int MesesFueraDeMeta = 3;
    /// <summary>Con cuántos días de anticipación se avisa que vence.</summary>
    public const int DiasDeAviso = 30;

    public const string FactorDm2 = "DM2";

    /// <param name="metaSede">La meta de HbA1c de la sede del paciente.</param>
    /// <param name="hoy">La fecha del día, sin hora.</param>
    public static ControlHbA1cResponse Evaluar(RegistroUpcm? registro, decimal metaSede, bool deBaja, DateTime hoy)
    {
        var meta = registro?.MetaHbA1c ?? metaSede;
        var propia = registro?.MetaHbA1c is not null;
        var motivo = propia ? registro!.MotivoMetaHbA1c : null;
        var (valor, fecha, alIngreso) = Ultima(registro);
        var dm2 = registro?.Factores.FirstOrDefault(f => f.CodigoFactor == FactorDm2)?.Presente;

        ControlHbA1cResponse Respuesta(string estado, bool? enMeta = null, int? cada = null, DateTime? proxima = null) =>
            new(meta, metaSede, propia, motivo, valor, fecha, alIngreso, enMeta, cada, proxima, estado);

        if (deBaja || dm2 == false || (valor is null && dm2 is null))
            return valor is null ? Respuesta(NoCorresponde) : Respuesta(NoCorresponde, valor < meta);
        if (valor is not { } medido)
            return Respuesta(SinDato);
        var enMeta = medido < meta;
        var cada = enMeta ? MesesEnMeta : MesesFueraDeMeta;
        if (fecha is not { } desde)
            return Respuesta(SinDato, enMeta, cada);
        var proxima = desde.Date.AddMonths(cada);
        var estado = proxima < hoy ? Vencida : proxima <= hoy.AddDays(DiasDeAviso) ? Proxima : AlDia;
        return Respuesta(estado, enMeta, cada, proxima);
    }

    /// <summary>
    /// La última HbA1c: la del control más nuevo que la tenga o, si ninguno, la del ingreso. Igual que en las metas, un
    /// control sin fecha va último.
    /// </summary>
    public static (decimal? Valor, DateTime? Fecha, bool AlIngreso) Ultima(RegistroUpcm? registro)
    {
        if (registro is null)
            return (null, null, false);
        var control = registro.Seguimientos.Where(s => s.HbA1c is not null).OrderByDescending(s => s.FechaControl)
            .ThenByDescending(s => s.NumeroControl).ThenByDescending(s => s.SeguimientoUPCMId).FirstOrDefault();
        if (control is not null)
            return (control.HbA1c, control.FechaControl, false);
        return registro.HbA1cInicial is { } inicial ? (inicial, registro.FechaIngreso, true) : (null, null, false);
    }
}
