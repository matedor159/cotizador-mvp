namespace Cotizador.Api.Dominio;

public static class CalculoCotizacion
{
    public const decimal TasaIgv = 0.18m;

    public sealed record Linea(decimal Cantidad, decimal PrecioUnitario);

    public sealed record Resultado(
        IReadOnlyList<decimal> Importes,
        decimal Subtotal,
        decimal Descuento,
        decimal BaseImponible,
        decimal Igv,
        decimal Total);

    public static decimal Redondear(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    public static Resultado Calcular(IEnumerable<Linea> lineas, decimal descuentoPorcentaje, bool afectoIgv)
    {
        if (descuentoPorcentaje is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(descuentoPorcentaje), "El descuento debe estar entre 0 y 100.");

        var importes = new List<decimal>();
        foreach (var l in lineas)
        {
            if (l.Cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor que cero.");
            if (l.PrecioUnitario < 0) throw new ArgumentException("El precio no puede ser negativo.");
            importes.Add(Redondear(l.Cantidad * l.PrecioUnitario));
        }

        var subtotal = importes.Sum();
        var descuento = Redondear(subtotal * descuentoPorcentaje / 100m);
        var baseImponible = subtotal - descuento;
        var igv = afectoIgv ? Redondear(baseImponible * TasaIgv) : 0m;
        return new Resultado(importes, subtotal, descuento, baseImponible, igv, baseImponible + igv);
    }
}
