
using System.Text.RegularExpressions;

namespace APIAlquilerVehiculos.Validators.Auth.Documentos;

/// <summary>
/// Contiene las validaciones de los documentos de identidad.
/// </summary>
public static partial class ValidacionDocumentos
{
    private const string Letras = "TRWAGMYFPDXBNJZSQVHLCKE";
    private static readonly int[] Pesos = [7, 3, 1];

    [GeneratedRegex(@"^\d{8}[A-Za-z]$")]
    private static partial Regex DniRegex();

    [GeneratedRegex(@"^[XYZxyz]\d{7}[A-Za-z]$")]
    private static partial Regex NieRegex();

    // DNI
    public static bool EsDniValido(string? dni)
    {
        if (string.IsNullOrWhiteSpace(dni))
            return false;

        var limpio = dni.Trim().ToUpperInvariant();

        if (!DniRegex().IsMatch(limpio))
            return false;

        var numero = int.Parse(limpio[..8]);
        var letraEsperada = Letras[numero % 23];

        return limpio[8] == letraEsperada;
    }

    // NIE
    public static bool EsNieValido(string? nie)
    {
        if (string.IsNullOrWhiteSpace(nie))
            return false;

        var limpio = nie.Trim().ToUpperInvariant();

        if (!NieRegex().IsMatch(limpio))
            return false;

        var prefijo = limpio[0] switch
        {
            'X' => '0',
            'Y' => '1',
            'Z' => '2',
            _ => '0'
        };

        var numero = int.Parse($"{prefijo}{limpio[1..8]}");
        var letraEsperada = Letras[numero % 23];

        return limpio[8] == letraEsperada;
    }

    // PASAPORTE
    public static bool EsPasaporteMrzValido(string? pasaporte)
    {
        if (string.IsNullOrWhiteSpace(pasaporte))
            return false;

        var limpio = pasaporte.Trim().ToUpperInvariant();

        if (limpio.Length != 10)
            return false;

        var cuerpo = limpio[..9];
        var controlChar = limpio[^1];

        if (!char.IsAsciiDigit(controlChar))
            return false;

        var digitoEsperado = CalcularDigitoControl(cuerpo);

        return digitoEsperado >= 0 &&
               digitoEsperado == controlChar - '0';
    }

    private static int CalcularDigitoControl(string cadena)
    {
        if (string.IsNullOrEmpty(cadena))
            return -1;

        var suma = 0;

        for (var i = 0; i < cadena.Length; i++)
        {
            var valor = ObtenerValorCaracter(cadena[i]);

            if (valor < 0)
                return -1;

            suma += valor * Pesos[i % 3];
        }

        return suma % 10;
    }

    private static int ObtenerValorCaracter(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'A' and <= 'Z' => c - 'A' + 10,
        '<' => 0,
        _ => -1
    };
}
