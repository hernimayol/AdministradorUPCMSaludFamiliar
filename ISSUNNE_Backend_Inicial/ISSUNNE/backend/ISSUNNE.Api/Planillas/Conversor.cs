using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ISSUNNE.Api.Planillas;

/// <summary>Un texto que vino en lugar de un Sí/No o de un importe.</summary>
public sealed record Nota(string Texto);

/// <summary>Convierte un dato según su columna. Lo usan la importación y la carga a mano: aceptan y rechazan lo mismo.</summary>
public static class Conversor
{
    public static (object? Valor, string? Error) Convertir(IModel modelo, Hoja hoja, Columna columna, string texto)
    {
        (object? valor, string? error) = columna.Tipo switch
        {
            TipoDato.Fecha => Par(Valores.Fecha(texto, columna.Futura)),
            TipoDato.SiNo => Par(Valores.SiNo(texto)),
            TipoDato.Entero or TipoDato.Decimal => Par(Valores.Numero(texto, columna)),
            TipoDato.Respuesta => (Valores.Respuesta(texto), null),
            TipoDato.Factor => Valores.SiNo(texto).Valor is { } presente ? (presente, null) : (new Nota(texto), null),
            // "En proceso" se guarda como observación. Si tiene números, puede ser un importe mal escrito.
            TipoDato.Importe => texto.Any(char.IsDigit) ? Par(Valores.Numero(texto, columna)) : (new Nota(texto), null),
            _ => (columna.Clave == "sexo" ? Valores.Sexo(texto) : texto, (string?)null)
        };
        if (error is null && (valor as string ?? (valor as Nota)?.Texto) is { } largo
            && Maximo(modelo, hoja, columna) is var maximo && largo.Length > maximo)
            error = $"tiene más de {maximo} letras";
        return (error is null ? valor : null, error);

        static (object?, string?) Par<T>((T? Valor, string? Error) resultado) where T : struct => (resultado.Valor, resultado.Error);
    }

    private static int Maximo(IModel modelo, Hoja hoja, Columna columna)
    {
        var (tipo, propiedad) = columna.Destino switch
        {
            Destino.Paciente => (typeof(Paciente), columna.Propiedad),
            Destino.Registro => (hoja.Tipo == TipoHoja.SaludFamiliar ? typeof(RegistroSaludFamiliar) : typeof(RegistroUpcm), columna.Propiedad),
            Destino.Factor => (typeof(FactorRiesgoUpcm), nameof(FactorRiesgoUpcm.Detalle)),
            Destino.Atencion => (hoja.Tipo == TipoHoja.AtencionSaludFamiliar ? typeof(AtencionSaludFamiliar) : typeof(AtencionUpcm), columna.Propiedad),
            Destino.Seguimiento => (typeof(SeguimientoUpcm), columna.Propiedad),
            Destino.Gasto => (typeof(GastoSaludFamiliar), nameof(GastoSaludFamiliar.Observaciones)),
            _ => columna.Clave switch
            {
                "nombre" or "apellido" or "nombreCompleto" => (typeof(Paciente), nameof(Paciente.Nombre)),
                "id" => (typeof(RegistroUpcm), nameof(RegistroUpcm.IdPacienteOrigen)),
                "derivaciones" => (typeof(AtencionUpcm), nameof(AtencionUpcm.DerivacionesOtorgadas)),
                _ => (typeof(AtencionUpcm), nameof(AtencionUpcm.Observaciones))
            }
        };
        return modelo.FindEntityType(tipo)!.FindProperty(propiedad)!.GetMaxLength() ?? 10_000;
    }
}
