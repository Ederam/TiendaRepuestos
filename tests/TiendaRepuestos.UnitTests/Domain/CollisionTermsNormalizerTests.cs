namespace TiendaRepuestos.UnitTests.Domain;

using System.Collections.Generic;
using TiendaRepuestos.Domain.Common;

/// <summary>
/// Pruebas unitarias para <see cref="CollisionTermsNormalizer"/>.
/// </summary>
public class CollisionTermsNormalizerTests
{
    [Theory]
    [InlineData("bomper")]
    [InlineData("BOMPER")]
    [InlineData("Bumper")]
    [InlineData("BUMPERS")]
    [InlineData("bomperes")]
    [InlineData("Defensa")]
    [InlineData("DEFENSAS")]
    public void GetSynonyms_ConVariantesDeBomper_DebeRetornarGrupoCompletoInsensibleAMayusculas(string termino)
    {
        IReadOnlyList<string> resultados = CollisionTermsNormalizer.GetSynonyms(termino);

        Assert.Contains("bomper", resultados);
        Assert.Contains("bumper", resultados);
        Assert.Contains("defensa", resultados);
        Assert.Equal("bomper", CollisionTermsNormalizer.Normalize(termino));
        Assert.True(CollisionTermsNormalizer.HasSynonyms(termino));
    }

    [Theory]
    [InlineData("Farolas", "farola", "faro")]
    [InlineData("RETROVISORES", "espejo", "retrovisor")]
    [InlineData("Rejilla", "persiana", "rejilla")]
    [InlineData("Guardapolvo", "guardabarro", "guardapolvo")]
    public void GetSynonyms_ConOtrosTerminosDeColision_DebeResolverEquivalencias(
        string termino,
        string esperadoCanonico,
        string esperadoSinonimo)
    {
        IReadOnlyList<string> resultados = CollisionTermsNormalizer.GetSynonyms(termino);

        Assert.Equal(esperadoCanonico, CollisionTermsNormalizer.Normalize(termino));
        Assert.Contains(esperadoCanonico, resultados);
        Assert.Contains(esperadoSinonimo, resultados);
    }

    [Fact]
    public void GetSynonyms_ConTerminoNoRegistrado_DebeRetornarTerminoEnMinusculas()
    {
        IReadOnlyList<string> resultados = CollisionTermsNormalizer.GetSynonyms("  Chevrolet  ");

        Assert.Single(resultados);
        Assert.Equal("chevrolet", resultados[0]);
        Assert.Equal("chevrolet", CollisionTermsNormalizer.Normalize("  Chevrolet  "));
        Assert.False(CollisionTermsNormalizer.HasSynonyms("Chevrolet"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSynonyms_ConEntradaVaciaONula_DebeRetornarVacio(string? termino)
    {
        IReadOnlyList<string> resultados = CollisionTermsNormalizer.GetSynonyms(termino);

        Assert.Empty(resultados);
        Assert.Equal(string.Empty, CollisionTermsNormalizer.Normalize(termino));
        Assert.False(CollisionTermsNormalizer.HasSynonyms(termino));
    }
}
