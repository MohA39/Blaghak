using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Security.Cryptography.X509Certificates;

namespace reader.ReportGeneration.ReportDocument
{
    public class AnalyticsReportDocument : IDocument
    {
        private static Dictionary<string, Color> ColorScheme = new Dictionary<string, Color>
        {
            { "primary", Color.FromHex("#9F6B53") },
            { "header", Color.FromHex("#D44C47")  },
            { "subheader", Color.FromHex("#C14C8A") },
            { "bullets", Colors.Grey.Darken2 }
        };
        private readonly AnalyticsModel _data;
        private readonly Dictionary<string, string> _charts;

        public AnalyticsReportDocument(AnalyticsModel data, Dictionary<string, string> charts)
        {
            _data = data;
            _charts = charts;
        }

        public DocumentMetadata GetMetadata() =>
           (new DocumentMetadata() { Title = "تحليلات البلاغات", Author = "Blaghak" });

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20);
                page.PageColor(QuestPDF.Helpers.Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1));
                page.Header().ContentFromRightToLeft().Element(ComposeHeader);
                page.Content().ContentFromRightToLeft().PaddingVertical(10).Element(ComposeContent);
                page.Footer().ContentFromRightToLeft().AlignCenter().Text(txt =>
                {
                    txt.Span("تم إنشاؤها ");
                    txt.Span(DateTime.UtcNow.ToString("dd-MM-yyyy HH:mm")).SemiBold();

                });
            });
        }


        void ComposeHeader(IContainer container)
        {
            // Outer padding -> gives breathing room and avoids unbounded growth
            container.PaddingBottom(2).Column(col =>
            {
                // Accent stripe (fixed height)
                col.Item().Height(6).Background(ColorScheme["primary"]);

                // Title row with constrained right column for metadata
                col.Item().PaddingTop(12).Row(r =>
                {
                    // Left: title + subtitle (relative so it takes remaining space)
                    r.RelativeItem().Column(left =>
                    {
                        left.Item().Text("تحليلات البلاغات")
                            .FontSize(22).Bold().FontColor(ColorScheme["primary"]);

                        left.Item().PaddingTop(4).Text("تحليل شامل لأنماط البلاغات واتجاهات إخفاء هوية المبلغين، وكفاءة استجابة الجهات المختصة")
                            .FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                    });

                    // Right: metadata (fixed width to avoid layout cycling)
                    r.ConstantItem(180).AlignRight().Column(right =>
                    {
                        //right.Item().Text("ملخّص آلي").FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                        right.Item().PaddingTop(6).Text($"الفترة الزمنية: {_data.StartDate.ToString("dd-MM-yyyy")} - {_data.EndDate.ToString("dd-MM-yyyy")}").FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                    });
                });

                // Divider
                col.Item().PaddingTop(12).LineHorizontal(1).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten2);
            });
        }


        void ComposeContent(IContainer container)
        {
            container.Column(col =>
            {
                col.Spacing(5);
                // Executive Summary
                col.Item().BigSectionHeader("ملخص تنفيذي", ColorScheme["header"]);
                col.Item().PaddingBottom(12).Text(_data.ExecutiveSummary)
                    .FontSize(10).FontColor(Colors.Grey.Darken2);

                // Key Findings
                col.Item().BigSectionHeader("الاستنتاجات الرئيسية", ColorScheme["header"]);
                col.Item().BulletList(_data.KeyFindings, ColorScheme["bullets"]);


                col.Item().PageBreak();

                // Core Insights
                col.Item().BigSectionHeader("الرؤى", ColorScheme["header"]);

                // Reporting Patterns
                col.Item().SmallSectionHeader("أنماط رفع البلاغات", ColorScheme["subheader"]);
                col.Item().PaddingBottom(6).Text("أعداد البلاغات ووسائل تقديمها توضح مجالات تركّز الاهتمام، ومسار الثقة في القنوات المختلفة.")
                    .FontSize(9).FontColor(Colors.Grey.Darken2);

                col.Item().Card("📈 اتجاهات عدد البلاغات", ColorScheme["header"], c =>
                {
                    c.Column(inner =>
                    {

                        inner.Item().Element(img => img.ImageBox(_charts["volume_trend"], ""));
                        inner.Item().PaddingTop(4).Text(_data.CoreInsights.Volume)
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });

                col.Item().PreventPageBreak().Card("🌐 فعالية القنوات", Colors.Purple.Darken2, c =>
                {
                    c.Column(inner =>
                    {
                        inner.Item().Element(img => img.ImageBox(_charts["channel_pie"], ""));
                        inner.Item().PaddingTop(4).Text(_data.CoreInsights.ChannelDistribution)
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });

                // Anonymity & Trust
                col.Item().SmallSectionHeader("الخصوصية والثقة", ColorScheme["subheader"]);
                col.Item().PaddingBottom(6).Text("تعكس نسبة التقارير المجهولة مقارنة بالمحدَّدة هوية أصحابها تحوّلات في تقبّل المخاطر لدى المستخدمين. وتُظهر الأنماط الإقليمية فروقاً واضحة في الرغبة بالإفصاح عن الهوية.")
                    .FontSize(9).FontColor(Colors.Grey.Darken2);

                col.Item().PreventPageBreak().Card("🔒 نسبة المبلغين المجهولين", Colors.Orange.Darken2, c =>
                {
                    c.Column(inner =>
                    {
                        inner.Item().Element(img => img.ImageBox(_charts["anonymity_pie"], ""));
                        inner.Item().PaddingTop(4).Text(_data.CoreInsights.Anonymity)
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });

                col.Item().PreventPageBreak().Card("🌍 اختلافات الثقة الإقليمية", Colors.Orange.Darken2, c =>
                {
                    c.Column(inner =>
                    {
                        inner.Item().Element(img => img.ImageBox(_charts["regional_trust"], ""));
                        inner.Item().PaddingTop(4).Text(_data.CoreInsights.RegionalTrust)
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });

                col.Item().PageBreak();

                // Regional Crime & Urgency
                col.Item().SmallSectionHeader("الجريمة الإقليمية ومستوى الإلحاح", ColorScheme["subheader"]);
                col.Item().PaddingBottom(6).Text("تعمل مؤشرات الإلحاح على موازنة النشاط الإجرامي وفق حجم السكان، بما يوضح أماكن تركّز الأزمات الأكثر حدّة.")
                    .FontSize(9).FontColor(Colors.Grey.Darken2);

                col.Item().Card("🔥 خريطة النقاط الساخنة", Colors.Red.Medium, c =>
                {
                    c.Column(inner =>
                    {
                        inner.Item().Element(img => img.ImageBox(_charts["regional_urgency"], ""));
                        inner.Item().PaddingTop(4).Text(_data.CoreInsights.RegionalUrgency)
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    });
                });
                col.Item().PageBreak();

                col.Item().Card("🔥 مؤشر شدة الاستعجال", Colors.Red.Medium, c =>
              c.Row(row =>
              {
                  row.Spacing(6);

                  row.RelativeItem().Column(inner =>
                  {
                      inner.Spacing(3);
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_financial"], "💰 الجرائم المالية");
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_organized"], "🕸 الجريمة المنظمة");
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_terrorism"], "💣 الإرهاب");
                  });

                  row.RelativeItem().Column(inner =>
                  {
                      inner.Spacing(3);
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_violent"], "🔪 جريمة عنيفة");
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_corruption"], "⚖️ فساد");
                      inner.Item().Scale(0.5f).ImageBox(_charts["regional_other"], "❓ آخر");
                  });
              }));

                // Police Accountability
                col.Item().SmallSectionHeader("مسؤولية الشرطة", ColorScheme["subheader"]);
                col.Item().PaddingBottom(6).Text("تُقاس مساءلة الشرطة عبر زمن الاستجابة ومقارنته بالأداء في الشهر الماضي.")
                    .FontSize(9).FontColor(Colors.Grey.Darken2);

                col.Item().ContentFromRightToLeft().StyledTable(new List<List<string>>()
        {
            new() { "المنطقة", "متوسط زمن الاستجابة (دقائق)", "التغير عن الشهر السابق" },
            new() { "القاهرة", "32", "▲ 8%" },
            new() { "الأقصر", "57", "▼ -3%" },
            new() { "الإسكندرية", "41", "▲ 2%" }
        }, HorizontalAlignment.Right);
                // Recommendations
                col.Item().BigSectionHeader("توصيات", ColorScheme["header"]);
                col.Item().BulletList(_data.Recommendations, ColorScheme["bullets"]);

                // Footer
                col.Item().PaddingTop(16).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            });
        }

    }

}
