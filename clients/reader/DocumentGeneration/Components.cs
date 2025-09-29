using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace reader.ReportGeneration.ReportDocument
{
    public static class Components
    {
        // Section Header
        public static void SectionHeader(this IContainer container, string title, string accentColorHex)
        {
            container
                .PaddingVertical(6)
                .Row(row =>
                {
                    // Title
                    row.RelativeItem().PaddingLeft(8).Text(title)
                        .Bold().FontSize(16).FontColor(accentColorHex);
                });
        }

        public static void BigSectionHeader(this IContainer container, string title, string accentColorHex)
        {
            container
                .PaddingVertical(12)
                .Row(row =>
                {
                    row.RelativeItem().PaddingLeft(12).Column(col =>
                    {
                        col.Item().Text(title)
                            .Bold().FontSize(20).FontColor(accentColorHex);

                        col.Item().PaddingTop(2).LineHorizontal(1).LineColor(accentColorHex);
                    });
                });
        }

        public static void SmallSectionHeader(this IContainer container, string title, string accentColorHex)
        {
            container
                .PaddingVertical(4)
                .Row(row =>
                {
                    row.RelativeItem().PaddingRight(6).Text(title)
                        .Bold().FontSize(12).FontColor(accentColorHex);
                });
        }

        public static void Card(this IContainer container, string title, string accentColorHex, Action<IContainer> content)
        {
            container
                .Padding(10)
                .Background(QuestPDF.Helpers.Colors.White)
                .Column(col =>
                {
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().PaddingLeft(6).Text(title).Bold().FontSize(11).FontColor(accentColorHex);
                    });

                    // Body
                    col.Item().PaddingTop(6).Element(content);
                });
        }
        // small helper to render a chart image
        public static void ImageBox(this IContainer container, string imagePath, string caption)
        {
            container
                .Padding(6)
                .Background(QuestPDF.Helpers.Colors.White)
                .Border(1)
                .BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2)
                .Column(col =>
                {
                    col.Item()
                        .ScaleToFit()   // makes sure the image fits, keeps aspect ratio, no cropping
                        .Element(img =>
                        {
                            using var fs = File.OpenRead(imagePath);
                            img.Image(fs);
                        });

                    col.Item()
                        .PaddingTop(6)
                        .Text(caption)
                        .FontSize(9)
                        .FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                });
        }
        public static void StyledTable(
            this IContainer container,
            List<List<string>> rows,
            HorizontalAlignment? columnAlignment = null
        )
        {
            if (rows == null || rows.Count == 0)
                return;

            int columnCount = rows.Max(r => r.Count);

            container.Table(table =>
            {
                // Define columns equally
                table.ColumnsDefinition(cols =>
                {
                    for (int i = 0; i < columnCount; i++)
                        cols.RelativeColumn(1);
                });

                // Header row
                var headerRow = rows[0];
                for (int i = 0; i < columnCount; i++)
                {
                    table.Cell()
                        .Background(QuestPDF.Helpers.Colors.Grey.Lighten2)
                        .Border(1)
                        .Padding(5)
                        .AlignCenter()
                        .Element(cell =>
                        {
                            cell.Text(headerRow.ElementAtOrDefault(i) ?? string.Empty)
                                .SemiBold()
                                .FontSize(10);
                        });
                }

                // Data rows
                for (int r = 1; r < rows.Count; r++)
                {
                    var row = rows[r];
                    var bgColor = r % 2 == 0
                        ? QuestPDF.Helpers.Colors.White
                        : QuestPDF.Helpers.Colors.Grey.Lighten4;

                    for (int c = 0; c < columnCount; c++)
                    {
                        var text = row.ElementAtOrDefault(c) ?? string.Empty;
                        var alignment = columnAlignment != null ? columnAlignment : HorizontalAlignment.Left; // default

                        var cell = table.Cell()
                            .Background(bgColor)
                            .Border(1)
                            .Padding(5);

                        // apply alignment before Text
                        switch (alignment)
                        {
                            case HorizontalAlignment.Left:
                                cell = cell.AlignLeft();
                                break;
                            case HorizontalAlignment.Center:
                                cell = cell.AlignCenter();
                                break;
                            case HorizontalAlignment.Right:
                                cell = cell.AlignRight();
                                break;
                        }

                        cell.Text(text)
                            .FontSize(9)
                            .FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                    }
                }
            });
        }



        public static void Callout(this IContainer container, string title, string body)
        {
            container.Padding(12).Background(QuestPDF.Helpers.Colors.Orange.Lighten5).Border(1).BorderColor(QuestPDF.Helpers.Colors.Orange.Medium).Column(col =>
            {
                col.Item().Text(title).FontSize(11).Bold().FontColor(QuestPDF.Helpers.Colors.Orange.Darken2);
                col.Item().PaddingTop(4).Text(body).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken3);
            });
        }

        public static void BulletList(this IContainer container, IEnumerable<string> items, Color bulletColor)
        {
            container.Column(col =>
            {
                col.Spacing(10);

                foreach (var item in items)
                {
                    col.Item().Row(r =>
                    {
                        r.ConstantItem(10)
                            .Text("•")
                            .AlignRight()
                            .FontColor(bulletColor);

                        r.RelativeItem().Text(text =>
                        {
                            // Split on ** to detect bold markers
                            var parts = item.Split(new[] { "**" }, StringSplitOptions.None);

                            for (int i = 0; i < parts.Length; i++)
                            {
                                bool isBold = i % 2 == 1; // odd indices are between **

                                if (isBold)
                                    text.Span(parts[i])
                                        .Bold()
                                        .FontSize(9)
                                        .FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                                else
                                    text.Span(parts[i])
                                        .FontSize(9)
                                        .FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                            }
                        });
                    });
                }
            });
        }


        public static void Chart(this IContainer container, string chartPath, string caption)
        {
            container.Column(col =>
            {
                col.Item().Image(chartPath).FitWidth();
                col.Item().PaddingTop(4).Text(caption).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken2).Italic();
            });
        }
        public static void Insight(this IContainer container, string insight)
        {
            container.Padding(12).Background(QuestPDF.Helpers.Colors.Blue.Lighten5).BorderLeft(3).BorderColor(QuestPDF.Helpers.Colors.Blue.Medium).Column(col =>
            {
                col.Item().Text("Insight").Bold().FontSize(10).FontColor(QuestPDF.Helpers.Colors.Blue.Darken2);
                col.Item().PaddingTop(4).Text(insight).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
            });
        }
        public static void MetricCard(this IContainer container, string label, string value, string trend)
        {
            container.Padding(10).Background(QuestPDF.Helpers.Colors.Grey.Lighten4).Border(1).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2).Column(col =>
            {
                col.Item().Text(label).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                col.Item().Text(value).FontSize(18).Bold().FontColor(QuestPDF.Helpers.Colors.Blue.Medium);
                col.Item().PaddingTop(2).Text(trend).FontSize(9).FontColor(QuestPDF.Helpers.Colors.Green.Darken2).Italic();
            });
        }

    }
}
