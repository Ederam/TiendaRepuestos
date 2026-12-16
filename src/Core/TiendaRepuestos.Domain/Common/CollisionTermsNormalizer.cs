namespace TiendaRepuestos.Domain.Common;

using System;
using System.Collections.Generic;

/// <summary>
/// Centraliza la normalización y resolución de sinónimos de autopartes de colisión
/// de forma insensible a mayúsculas y minúsculas.
/// </summary>
public static class CollisionTermsNormalizer
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> SynonymGroups;
    private static readonly IReadOnlyDictionary<string, string> CanonicalTerms;

    static CollisionTermsNormalizer()
    {
        Dictionary<string, IReadOnlyList<string>> synonyms = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> canonicals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "bomper",
            aliases: new string[] { "bomper", "bomperes", "bumper", "bumpers", "defensa", "defensas" },
            searchTerms: new string[] { "bomper", "bumper", "defensa" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "farola",
            aliases: new string[] { "farola", "farolas", "faro", "faros" },
            searchTerms: new string[] { "farola", "faro" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "stop",
            aliases: new string[] { "stop", "stops" },
            searchTerms: new string[] { "stop" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "direccional",
            aliases: new string[] { "direccional", "direccionales" },
            searchTerms: new string[] { "direccional" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "capot",
            aliases: new string[] { "capot", "capots", "capo", "capó" },
            searchTerms: new string[] { "capot", "capo", "capó" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "persiana",
            aliases: new string[] { "persiana", "persianas", "rejilla", "rejillas" },
            searchTerms: new string[] { "persiana", "rejilla" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "espejo",
            aliases: new string[] { "espejo", "espejos", "retrovisor", "retrovisores" },
            searchTerms: new string[] { "espejo", "retrovisor" });

        RegisterGroup(
            synonyms,
            canonicals,
            canonicalTerm: "guardabarro",
            aliases: new string[] { "guardabarro", "guardabarros", "guardapolvo", "guardapolvos" },
            searchTerms: new string[] { "guardabarro", "guardapolvo" });

        SynonymGroups = synonyms;
        CanonicalTerms = canonicals;
    }

    /// <summary>
    /// Normaliza un término de colisión a su forma canónica en minúsculas.
    /// Si el término no pertenece a un grupo de sinónimos registrado, retorna el término limpio en minúsculas.
    /// </summary>
    /// <param name="term">Término de búsqueda original.</param>
    /// <returns>Término canónico normalizado en minúsculas.</returns>
    public static string Normalize(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return string.Empty;
        }

        string trimmed = term.Trim();
        if (CanonicalTerms.TryGetValue(trimmed, out string? canonical))
        {
            return canonical;
        }

        return trimmed.ToLowerInvariant();
    }

    /// <summary>
    /// Obtiene los términos de búsqueda equivalentes en minúsculas para el token indicado.
    /// </summary>
    /// <param name="term">Término de búsqueda original.</param>
    /// <returns>Lista de términos equivalentes para coincidencia; si no tiene sinónimos, contiene únicamente el término normalizado.</returns>
    public static IReadOnlyList<string> GetSynonyms(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return Array.Empty<string>();
        }

        string trimmed = term.Trim();
        if (SynonymGroups.TryGetValue(trimmed, out IReadOnlyList<string>? group))
        {
            return group;
        }

        return new string[] { trimmed.ToLowerInvariant() };
    }

    /// <summary>
    /// Indica si el término pertenece a un grupo de sinónimos de colisión conocido.
    /// </summary>
    /// <param name="term">Término a evaluar.</param>
    /// <returns><c>true</c> si existe una equivalencia registrada; en caso contrario, <c>false</c>.</returns>
    public static bool HasSynonyms(string? term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return false;
        }

        return SynonymGroups.ContainsKey(term.Trim());
    }

    private static void RegisterGroup(
        IDictionary<string, IReadOnlyList<string>> synonyms,
        IDictionary<string, string> canonicals,
        string canonicalTerm,
        IReadOnlyList<string> aliases,
        IReadOnlyList<string> searchTerms)
    {
        IReadOnlyList<string> readOnlyTerms = Array.AsReadOnly(new List<string>(searchTerms).ToArray());

        foreach (string alias in aliases)
        {
            synonyms[alias] = readOnlyTerms;
            canonicals[alias] = canonicalTerm;
        }
    }
}
