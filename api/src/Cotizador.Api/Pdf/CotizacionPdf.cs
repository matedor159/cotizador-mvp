using System.Globalization;
using Cotizador.Api.Datos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Cotizador.Api.Pdf;

public static class CotizacionPdf
{
    const string Oro = "#78530E";
    const string Arena = "#EAE0C5";
    const string Fondo = "#F6F3EA";
    const string Borde = "#D7CFB9";
    const string Texto = "#1C273C";
    const string Suave = "#4E5B72";
    const string Verde = "#17684C";
    const string VerdeFondo = "#E1F4EB";

    static readonly CultureInfo Pe = CultureInfo.GetCultureInfo("es-PE");
    static string Sol(decimal v) => "S/ " + v.ToString("#,##0.00", CultureInfo.InvariantCulture);
    static string Cant(decimal v) => v.ToString("#,##0.###", CultureInfo.InvariantCulture);

    public static byte[] Generar(Cotizacion c, Empresa e)
    {
        var vence = c.Fecha.AddDays(c.ValidezDias);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(34);
            page.DefaultTextStyle(t => t.FontSize(9.5f).FontColor(Texto));

            page.Header().PaddingBottom(14).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(e.RazonSocial).FontSize(16).Bold();
                    if (!string.IsNullOrWhiteSpace(e.Ruc)) col.Item().Text($"RUC {e.Ruc}").FontColor(Suave);
                    if (!string.IsNullOrWhiteSpace(e.Direccion)) col.Item().Text(e.Direccion).FontColor(Suave);
                    var contacto = string.Join(" · ", new[] { e.Telefono, e.Correo }.Where(s => !string.IsNullOrWhiteSpace(s)));
                    if (contacto.Length > 0) col.Item().Text(contacto).FontColor(Suave);
                });
                row.ConstantItem(190).Border(1).BorderColor(Borde).Background(Fondo).Padding(12).Column(col =>
                {
                    col.Item().AlignCenter().Text("COTIZACIÓN").FontSize(9).Bold().FontColor(Oro).LetterSpacing(0.08f);
                    col.Item().AlignCenter().Text(c.Numero).FontSize(15).Bold();
                    col.Item().PaddingTop(4).AlignCenter().Text($"Fecha: {c.Fecha.ToString("dd/MM/yyyy", Pe)}").FontColor(Suave);
                    col.Item().AlignCenter().Text($"Válida hasta: {vence.ToString("dd/MM/yyyy", Pe)}").FontColor(Suave);
                });
            });

            page.Content().Column(col =>
            {
                col.Spacing(14);

                col.Item().Border(1).BorderColor(Borde).Padding(12).Column(cli =>
                {
                    cli.Item().Text("CLIENTE").FontSize(8).Bold().FontColor(Oro).LetterSpacing(0.08f);
                    cli.Item().Text(c.Cliente!.Nombre).FontSize(11).Bold();
                    var datos = new[]
                    {
                        string.IsNullOrWhiteSpace(c.Cliente.Documento) ? "" : (c.Cliente.Documento.Length == 11 ? "RUC " : "DNI ") + c.Cliente.Documento,
                        c.Cliente.Contacto, c.Cliente.Telefono, c.Cliente.Correo
                    }.Where(s => !string.IsNullOrWhiteSpace(s));
                    var linea = string.Join(" · ", datos);
                    if (linea.Length > 0) cli.Item().Text(linea).FontColor(Suave);
                });

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(d =>
                    {
                        d.ConstantColumn(26);
                        d.RelativeColumn();
                        d.ConstantColumn(42);
                        d.ConstantColumn(54);
                        d.ConstantColumn(72);
                        d.ConstantColumn(78);
                    });

                    t.Header(h =>
                    {
                        foreach (var (titulo, derecha) in new[] { ("#", false), ("Descripción", false), ("Und.", false),
                                     ("Cant.", true), ("P. unit.", true), ("Importe", true) })
                        {
                            var celda = h.Cell().Background(Arena).PaddingVertical(6).PaddingHorizontal(6);
                            (derecha ? celda.AlignRight() : celda).Text(titulo).Bold().FontSize(8.5f);
                        }
                    });

                    foreach (var i in c.Items.OrderBy(x => x.Orden))
                    {
                        IContainer Celda(IContainer x) => x.BorderBottom(1).BorderColor(Borde).PaddingVertical(6).PaddingHorizontal(6);
                        t.Cell().Element(Celda).Text(i.Orden.ToString()).FontColor(Suave);
                        t.Cell().Element(Celda).Column(d =>
                        {
                            d.Item().Text(i.Descripcion);
                            if (!string.IsNullOrWhiteSpace(i.Codigo)) d.Item().Text(i.Codigo).FontSize(8).FontColor(Suave);
                        });
                        t.Cell().Element(Celda).Text(i.Unidad);
                        t.Cell().Element(Celda).AlignRight().Text(Cant(i.Cantidad));
                        t.Cell().Element(Celda).AlignRight().Text(Sol(i.PrecioUnitario));
                        t.Cell().Element(Celda).AlignRight().Text(Sol(i.Importe));
                    }
                });

                col.Item().Row(row =>
                {
                    row.RelativeItem().PaddingRight(18).Column(notas =>
                    {
                        if (!string.IsNullOrWhiteSpace(c.Condiciones))
                        {
                            notas.Item().Text("CONDICIONES").FontSize(8).Bold().FontColor(Oro).LetterSpacing(0.08f);
                            notas.Item().PaddingBottom(8).Text(c.Condiciones).FontColor(Suave);
                        }
                        if (!string.IsNullOrWhiteSpace(c.Notas))
                        {
                            notas.Item().Text("NOTAS").FontSize(8).Bold().FontColor(Oro).LetterSpacing(0.08f);
                            notas.Item().Text(c.Notas).FontColor(Suave);
                        }
                    });

                    row.ConstantItem(210).Column(tot =>
                    {
                        void Fila(string etiqueta, decimal valor) => tot.Item().PaddingVertical(2).Row(r =>
                        {
                            r.RelativeItem().Text(etiqueta).FontColor(Suave);
                            r.AutoItem().Text(Sol(valor));
                        });
                        Fila("Subtotal", c.Subtotal);
                        if (c.Descuento > 0) Fila($"Descuento ({c.DescuentoPorcentaje:0.##}%)", -c.Descuento);
                        if (c.Descuento > 0) Fila("Base imponible", c.BaseImponible);
                        Fila(c.AfectoIgv ? "IGV (18%)" : "IGV (inafecto)", c.Igv);
                        tot.Item().PaddingTop(6).Border(1).BorderColor(Verde).Background(VerdeFondo).Padding(8).Row(r =>
                        {
                            r.RelativeItem().Text("TOTAL").Bold().FontColor(Verde);
                            r.AutoItem().Text(Sol(c.Total)).Bold().FontSize(12).FontColor(Verde);
                        });
                    });
                });
            });

            page.Footer().PaddingTop(10).BorderTop(1).BorderColor(Borde).Row(row =>
            {
                row.RelativeItem().Text("Generado con Cotizador MVP · mvplabs.pe").FontSize(7.5f).FontColor(Suave);
                row.AutoItem().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(7.5f).FontColor(Suave));
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            });
        })).GeneratePdf();
    }
}
