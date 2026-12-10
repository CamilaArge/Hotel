using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Services
{
    public class ExportacionService
    {
        public byte[] GenerarExcel(string titulo, string[] encabezados, List<string[]> filas)
        {
            using var libro = new XLWorkbook();
            var hoja = libro.Worksheets.Add("Reporte");

            hoja.Cell(1, 1).Value = titulo;
            hoja.Cell(1, 1).Style.Font.Bold = true;

            for (int i = 0; i < encabezados.Length; i++)
            {
                hoja.Cell(3, i + 1).Value = encabezados[i];
                hoja.Cell(3, i + 1).Style.Font.Bold = true;
            }

            for (int f = 0; f < filas.Count; f++)
            {
                for (int c = 0; c < filas[f].Length; c++)
                {
                    hoja.Cell(f + 4, c + 1).Value = filas[f][c];
                }
            }

            hoja.Columns().AdjustToContents();

            using var memoria = new MemoryStream();
            libro.SaveAs(memoria);
            return memoria.ToArray();
        }

        public byte[] GenerarPdf(string titulo, string[] encabezados, List<string[]> filas)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            return Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    pagina.Size(PageSizes.A4.Landscape());
                    pagina.Margin(30);
                    pagina.DefaultTextStyle(x => x.FontSize(10));

                    pagina.Header().Text(titulo).FontSize(16).Bold();

                    pagina.Content().PaddingTop(10).Table(tabla =>
                    {
                        tabla.ColumnsDefinition(columnas =>
                        {
                            foreach (string encabezado in encabezados)
                            {
                                columnas.RelativeColumn();
                            }
                        });

                        tabla.Header(cabecera =>
                        {
                            foreach (string encabezado in encabezados)
                            {
                                cabecera.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text(encabezado).Bold();
                            }
                        });

                        foreach (string[] fila in filas)
                        {
                            foreach (string valor in fila)
                            {
                                tabla.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(valor);
                            }
                        }
                    });

                    pagina.Footer().AlignCenter().Text(texto =>
                    {
                        texto.Span("Página ");
                        texto.CurrentPageNumber();
                    });
                });
            }).GeneratePdf();
        }
    }
}
