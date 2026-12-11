using Cotizador.Api.Dominio;
using Xunit;
using static Cotizador.Api.Dominio.CalculoCotizacion;

namespace Cotizador.Tests;

public class CalculoCotizacionTests
{
    [Fact]
    public void Calcula_subtotal_igv_y_total()
    {
        var r = Calcular([new Linea(12, 389m), new Linea(6, 459m), new Linea(1, 150m)], 0, afectoIgv: true);

        Assert.Equal(new[] { 4668m, 2754m, 150m }, r.Importes);
        Assert.Equal(7572m, r.Subtotal);
        Assert.Equal(1362.96m, r.Igv);
        Assert.Equal(8934.96m, r.Total);
    }

    [Fact]
    public void Aplica_descuento_antes_del_igv()
    {
        var r = Calcular([new Linea(10, 100m)], 10, afectoIgv: true);

        Assert.Equal(100m, r.Descuento);
        Assert.Equal(900m, r.BaseImponible);
        Assert.Equal(162m, r.Igv);
        Assert.Equal(1062m, r.Total);
    }

    [Fact]
    public void Inafecto_no_suma_igv()
    {
        var r = Calcular([new Linea(3, 10m)], 0, afectoIgv: false);
        Assert.Equal(0m, r.Igv);
        Assert.Equal(30m, r.Total);
    }

    [Fact]
    public void Redondea_al_centimo_alejandose_de_cero()
    {
        var r = Calcular([new Linea(1.5m, 0.25m)], 0, afectoIgv: false); // 0.375
        Assert.Equal(0.38m, r.Importes[0]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Rechaza_descuento_fuera_de_rango(decimal descuento) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Calcular([new Linea(1, 1m)], descuento, true));

    [Fact]
    public void Rechaza_cantidad_cero_o_precio_negativo()
    {
        Assert.Throws<ArgumentException>(() => Calcular([new Linea(0, 1m)], 0, true));
        Assert.Throws<ArgumentException>(() => Calcular([new Linea(1, -5m)], 0, true));
    }

    [Fact]
    public void Formatea_numero_con_serie()
    {
        Assert.Equal("COT-000042", Numeracion.Formatear("COT", 42));
    }
}
