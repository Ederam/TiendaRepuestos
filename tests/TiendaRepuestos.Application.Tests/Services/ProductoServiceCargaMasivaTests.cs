namespace TiendaRepuestos.Application.Tests.Services;

using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Application.DTOs;
using TiendaRepuestos.Application.Services;
using TiendaRepuestos.Domain.Constants;
using TiendaRepuestos.Domain.Enums;
using TiendaRepuestos.Domain.Models;
using TiendaRepuestos.Domain.Ports;
using Xunit;

/// <summary>
/// Pruebas unitarias para la orquestación de carga masiva en <see cref="ProductoService"/>.
/// </summary>
public class ProductoServiceCargaMasivaTests
{
    private readonly Mock<IProductoRepository> _repositoryMock;
    private readonly ProductoService _sut;

    public ProductoServiceCargaMasivaTests()
    {
        _repositoryMock = new Mock<IProductoRepository>();
        _sut = new ProductoService(_repositoryMock.Object);
    }

    [Fact]
    public async Task CargaMasivaAsync_ConMultiOrigenYCondicionSegunda_DebeDelegarABulkUpsertNormalizado()
    {
        // Arrange
        List<CargaMasivaItemDto> items = new List<CargaMasivaItemDto>
        {
            new CargaMasivaItemDto(
                CodigoParte: "  bm-001 ",
                Nombre: "Bomper Delantero Spark",
                Descripcion: "Original",
                PrecioVenta: 280000m,
                Costo: 190000m,
                StockActual: 4,
                Ubicacion: "a1-02",
                Origen: "propio_macrolatas",
                MarcaRepuesto: "DEPO",
                MarcaVehiculo: "CHEVROLET",
                Condicion: "Nuevo",
                CategoriaId: null,
                EsPrecioFallback: false
            ),
            new CargaMasivaItemDto(
                CodigoParte: "BM-001",
                Nombre: "Bomper Delantero Spark Eurocar",
                Descripcion: "Aliado Eurocar",
                PrecioVenta: 265000m,
                Costo: 0m,
                StockActual: 2,
                Ubicacion: "UBI EURO 3",
                Origen: "EXTERNO_EUROCAR",
                MarcaRepuesto: "TYC",
                MarcaVehiculo: "CHEVROLET",
                Condicion: "SEG",
                CategoriaId: null,
                EsPrecioFallback: true
            ),
            new CargaMasivaItemDto(
                CodigoParte: "",
                Nombre: "Registro invalido sin codigo",
                Descripcion: null,
                PrecioVenta: 0m,
                Costo: 0m,
                StockActual: 0,
                Ubicacion: null,
                Origen: null,
                MarcaRepuesto: null,
                MarcaVehiculo: null,
                Condicion: null,
                CategoriaId: null
            )
        };

        IReadOnlyCollection<ProductoCargaMasivaRegistro>? capturados = null;
        _repositoryMock
            .Setup(r => r.EjecutarUpsertMasivoAsync(
                It.IsAny<IReadOnlyCollection<ProductoCargaMasivaRegistro>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<ProductoCargaMasivaRegistro>, CancellationToken>((regs, _) => capturados = regs)
            .ReturnsAsync(new ResultadoCargaMasivaLote(Insertados: 2, Actualizados: 0, SinCambios: 0));

        // Act
        CargaMasivaResultadoDto resultado = await _sut.CargaMasivaAsync(items);

        // Assert
        resultado.TotalProcesados.Should().Be(3);
        resultado.Insertados.Should().Be(2);
        resultado.Omitidos.Should().Be(1);

        capturados.Should().NotBeNull();
        capturados!.Count.Should().Be(2);

        ProductoCargaMasivaRegistro propio = capturados.Single(r => r.Origen == OrigenesInventario.PropioMacrolatas);
        propio.CodigoParte.Should().Be("BM-001");
        propio.Estado.Should().Be(EstadoProducto.Nuevo);
        propio.EsPrecioFallback.Should().BeFalse();

        ProductoCargaMasivaRegistro eurocar = capturados.Single(r => r.Origen == OrigenesInventario.ExternoEurocar);
        eurocar.CodigoParte.Should().Be("BM-001");
        eurocar.Estado.Should().Be(EstadoProducto.SegundaMano);
        eurocar.EsPrecioFallback.Should().BeTrue();
    }

    [Fact]
    public async Task CargaMasivaAsync_ConDuplicadoEnMismoLote_NoDebeSobrescribirPrecioRealConFallback()
    {
        // Arrange
        List<CargaMasivaItemDto> items = new List<CargaMasivaItemDto>
        {
            new CargaMasivaItemDto(
                CodigoParte: "FAR-100",
                Nombre: "Farola Aveo LH",
                Descripcion: "",
                PrecioVenta: 145000m,
                Costo: 95000m,
                StockActual: 5,
                Ubicacion: "B1",
                Origen: OrigenesInventario.PropioMacrolatas,
                MarcaRepuesto: "DEPO",
                MarcaVehiculo: "CHEVROLET",
                Condicion: "Nuevo",
                CategoriaId: null,
                EsPrecioFallback: false
            ),
            new CargaMasivaItemDto(
                CodigoParte: "far-100",
                Nombre: "Farola Aveo LH Actualizada",
                Descripcion: "",
                PrecioVenta: 50000m,
                Costo: 0m,
                StockActual: 8,
                Ubicacion: "B1",
                Origen: OrigenesInventario.PropioMacrolatas,
                MarcaRepuesto: "DEPO",
                MarcaVehiculo: "CHEVROLET",
                Condicion: "Nuevo",
                CategoriaId: null,
                EsPrecioFallback: true
            )
        };

        IReadOnlyCollection<ProductoCargaMasivaRegistro>? capturados = null;
        _repositoryMock
            .Setup(r => r.EjecutarUpsertMasivoAsync(
                It.IsAny<IReadOnlyCollection<ProductoCargaMasivaRegistro>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<ProductoCargaMasivaRegistro>, CancellationToken>((regs, _) => capturados = regs)
            .ReturnsAsync(new ResultadoCargaMasivaLote(Insertados: 1, Actualizados: 0, SinCambios: 0));

        // Act
        CargaMasivaResultadoDto resultado = await _sut.CargaMasivaAsync(items);

        // Assert
        resultado.Insertados.Should().Be(1);
        capturados.Should().HaveCount(1);

        ProductoCargaMasivaRegistro consolidado = capturados!.Single();
        consolidado.PrecioVenta.Should().Be(145000m);
        consolidado.Costo.Should().Be(95000m);
        consolidado.EsPrecioFallback.Should().BeFalse();
        consolidado.StockActual.Should().Be(8);
    }
}

