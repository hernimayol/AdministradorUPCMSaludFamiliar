using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>
/// Una visita a UPCM. En la base son dos filas, la asistencia y las mediciones, porque vienen de planillas distintas:
/// se juntan por la fecha y el número de control.
/// </summary>
public sealed record Visita(AtencionUpcm? Atencion, SeguimientoUpcm? Seguimiento)
{
    public DateTime? Fecha => Atencion?.FechaAtencion ?? Seguimiento?.FechaControl;
    public short? Numero => Atencion?.NumeroAtencion ?? Seguimiento?.NumeroControl;
    public bool Cancelada => Atencion?.TurnoCancelado == true;
    public string Id => Atencion is not null ? $"A{Atencion.AtencionUPCMId}" : $"S{Seguimiento!.SeguimientoUPCMId}";
    /// <summary>Qué número de atención es para el paciente (1ª, 2ª...). Null en los turnos cancelados.</summary>
    public int? Orden { get; private init; }

    /// <summary>
    /// Las visitas de un paciente, de la más antigua a la más nueva. El orden respeta el número de la planilla cuando
    /// es mayor: si la primera cargada dice 3, es la 3ª atención, y las dos anteriores no están en el sistema.
    /// </summary>
    public static List<Visita> De(RegistroUpcm registro)
    {
        var sueltos = registro.Seguimientos.ToList();
        var visitas = new List<Visita>();
        foreach (var atencion in registro.Atenciones)
        {
            var seguimiento = sueltos.FirstOrDefault(s => s.FechaControl == atencion.FechaAtencion
                && MismoNumero(s.NumeroControl, atencion.NumeroAtencion));
            if (seguimiento is not null) sueltos.Remove(seguimiento);
            visitas.Add(new Visita(atencion, seguimiento));
        }
        visitas.AddRange(sueltos.Select(s => new Visita(null, s)));

        var orden = 0;
        return visitas.OrderBy(v => v.Fecha ?? DateTime.MaxValue).ThenBy(v => v.Numero)
            .Select(v => v.Cancelada ? v : v with { Orden = orden = Math.Max(orden + 1, v.Numero ?? 0) }).ToList();
    }

    /// <summary>Sin número no se puede decir que sean dos visitas distintas.</summary>
    public static bool MismoNumero(short? uno, short? otro) => uno is null || otro is null || uno == otro;
}
