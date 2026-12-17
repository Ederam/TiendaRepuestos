namespace TiendaRepuestos.Domain.Constants;

using System;

/// <summary>
/// Define los orígenes de inventario soportados por el catálogo multi-origen de MACROLATAS.
/// </summary>
public static class OrigenesInventario
{
    /// <summary>
    /// Inventario propio administrado directamente en bodega MACROLATAS.
    /// </summary>
    public const string PropioMacrolatas = "PROPIO_MACROLATAS";

    /// <summary>
    /// Inventario de aliado comercial externo EUROCAR.
    /// </summary>
    public const string ExternoEurocar = "EXTERNO_EUROCAR";

    /// <summary>
    /// Prefijo estándar que identifica los orígenes de inventario propio.
    /// </summary>
    public const string PrefijoPropio = "PROPIO";

    /// <summary>
    /// Normaliza el nombre del origen en mayúsculas aplicando el valor por defecto cuando viene vacío.
    /// </summary>
    /// <param name="origen">Origen recibido en la carga o formulario.</param>
    /// <returns>Identificador de origen normalizado.</returns>
    public static string Normalizar(string? origen)
    {
        if (string.IsNullOrWhiteSpace(origen))
        {
            return PropioMacrolatas;
        }

        return origen.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Determina si el origen corresponde a inventario propio de la tienda.
    /// </summary>
    /// <param name="origen">Origen a evaluar.</param>
    /// <returns><c>true</c> si es inventario propio; <c>false</c> si corresponde a terceros/aliados.</returns>
    public static bool EsPropio(string? origen)
    {
        string normalizado = Normalizar(origen);
        return normalizado.StartsWith(PrefijoPropio, StringComparison.OrdinalIgnoreCase);
    }
}

