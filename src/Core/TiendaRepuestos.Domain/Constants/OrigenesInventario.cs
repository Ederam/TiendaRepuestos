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
    /// Inventario de aliado comercial EUROCAR importado con prefijo de aliado.
    /// </summary>
    public const string AliadoEurocar = "ALIADO_EUROCAR";

    /// <summary>
    /// Prefijo estándar que identifica los orígenes de inventario propio.
    /// </summary>
    public const string PrefijoPropio = "PROPIO";

    /// <summary>
    /// Prefijo estándar para orígenes externos.
    /// </summary>
    public const string PrefijoExterno = "EXTERNO";

    /// <summary>
    /// Prefijo estándar para orígenes de aliados comerciales.
    /// </summary>
    public const string PrefijoAliado = "ALIADO";

    /// <summary>
    /// Alias de agrupación para filtrar cualquier inventario de terceros/aliados.
    /// </summary>
    public const string GrupoTerceros = "TERCEROS";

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
    /// Normaliza un filtro opcional de origen. Retorna <c>null</c> si no se especificó filtro.
    /// </summary>
    /// <param name="origen">Valor del parámetro de consulta opcional.</param>
    /// <returns>Filtro normalizado en mayúsculas o <c>null</c>.</returns>
    public static string? NormalizarFiltro(string? origen)
    {
        if (string.IsNullOrWhiteSpace(origen))
        {
            return null;
        }

        return origen.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Indica si el filtro normalizado corresponde al grupo de inventario propio.
    /// </summary>
    /// <param name="origenNormalizado">Filtro ya normalizado en mayúsculas.</param>
    /// <returns><c>true</c> si solicita todo el inventario propio.</returns>
    public static bool EsFiltroPropio(string origenNormalizado)
    {
        return string.Equals(origenNormalizado, PrefijoPropio, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Indica si el filtro normalizado corresponde al grupo general de inventario de terceros/aliados.
    /// </summary>
    /// <param name="origenNormalizado">Filtro ya normalizado en mayúsculas.</param>
    /// <returns><c>true</c> si solicita todo el inventario externo o de aliados.</returns>
    public static bool EsFiltroTerceros(string origenNormalizado)
    {
        return string.Equals(origenNormalizado, PrefijoExterno, StringComparison.OrdinalIgnoreCase)
            || string.Equals(origenNormalizado, PrefijoAliado, StringComparison.OrdinalIgnoreCase)
            || string.Equals(origenNormalizado, GrupoTerceros, StringComparison.OrdinalIgnoreCase);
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

