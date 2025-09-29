
using HarfBuzzSharp;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using ScottPlot;
using ScottPlot.Colormaps;
using ScottPlot.Panels;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace reader.ReportGeneration.ReportDocument
{
    static class ChartGenerator
    {
        // returns dictionary of named file paths to PNG images
        public static Dictionary<string, string> GenerateCharts(AnalyticsModel data)
        {
            var map = new Dictionary<string, string>();
            map["volume_trend"] = MakeVolumeTrendChart(data.ReportsPerDay, "Volume trends (reports/day)");
            map["channel_pie"] = MakeChannelPieChart(data.ChannelDistribution, "Channel distribution");
            map["anonymity_pie"] = MakeAnonymityPieChart(data.AnonymityStats, "Anonymous %");

            map["regional_trust"] = GenerateEgyptHeatmap(data.RegionalTrust);
            map["regional_urgency"] = GenerateEgyptHeatmap(data.RegionalUrgency);

            map["regional_financial"] = GenerateEgyptHeatmap(data.RegionalFinancial);
            map["regional_organized"] = GenerateEgyptHeatmap(data.RegionalOrganized);
            map["regional_terrorism"] = GenerateEgyptHeatmap(data.RegionalTerrorism);
            map["regional_violent"] = GenerateEgyptHeatmap(data.RegionalViolent);
            map["regional_corruption"] = GenerateEgyptHeatmap(data.RegionalCorruption);
            map["regional_other"] = GenerateEgyptHeatmap(data.RegionalOther);

            return map;
        }

        static string SaveTempPlot(Plot plt, string name, int width, int height)
        {
            var path = Path.Combine(Path.GetTempPath(), $"{name}_{Guid.NewGuid():N}.png");
            plt.SavePng(path, width, height);
            return path;
        }

        static string MakeVolumeTrendChart(Dictionary<DateTime, int> series, string title)
        {
            var plt = new Plot();
            var dates = series.Keys.OrderBy(d => d).ToArray();
            var values = dates.Select(d => (double)series[d]).ToArray();
            double[] xs = Enumerable.Range(0, dates.Length).Select(i => (double)i).ToArray();

            var bar = plt.Add.Scatter(xs, values);
            plt.Title(title);
            plt.YLabel("Reports");

            return SaveTempPlot(plt, "volume_trend", 900, 320);
        }

        static string MakeChannelPieChart(List<ChannelStats> channels, string title)
        {
            var plt = new Plot();
            var values = channels.Select(c => (double)c.Count).ToArray();
            var labels = channels.Select(c => c.Channel).ToArray();

            List<PieSlice> slices = new List<PieSlice>();

            Color[] colors = { Colors.LightBlue, Colors.Coral, Colors.MediumPurple };
            for (int i = 0; i < channels.Count; i++)
            {
                PieSlice slice = new PieSlice(channels[i].Count, colors[i], "");
                slice.LegendText = channels[i].Channel;
                slices.Add(slice);
            }
            plt.Add.Pie(slices);//, labels: labels);

            plt.Legend.IsVisible = true;
            plt.Title(title);
            // plt.Layout.Fixed(new PixelPadding(left: 10, right: 10, top: 30, bottom: 10));
            return SaveTempPlot(plt, "channel_pie", 450, 300);
        }

        static string MakeAnonymityPieChart(AnonymityStats stats, string title)
        {
            var plt = new Plot();
            double[] values = { stats.Anonymous, stats.NonAnonymous };
            string[] labels = { "Anonymous", "Non-anonymous" };

            PieSlice AnonymousPie = new PieSlice(stats.Anonymous, Colors.Gray, "");
            AnonymousPie.LegendText = "Anonymous";

            PieSlice NonAnonymousPie = new PieSlice(stats.NonAnonymous, Colors.OrangeRed, "");
            NonAnonymousPie.LegendText = "Identified";
            plt.Add.Pie(new List<PieSlice> { AnonymousPie, NonAnonymousPie });//, labels: labels);

            // plt.Add.Legend();
            plt.Legend.IsVisible = true;
            plt.Title(title);
            //plt.Layout.Fixed(new PixelPadding(left: 10, right: 10, top: 30, bottom: 10));
            return SaveTempPlot(plt, "channel_pie", 450, 300);
        }
        public static string GenerateEgyptHeatmap(Dictionary<string, double> regionValues)
        {
            LabelStyle.RTLSupport = true;
            string geoJson = File.ReadAllText("gadm41_EGY_1.json");

            var reader = new GeoJsonReader();
            var featureCollection = reader.Read<FeatureCollection>(geoJson);

            var plt = new Plot();

            // Normalize values safely (fixes issue when there isn't data)
            double minVal, maxVal;
            if (regionValues == null || regionValues.Count == 0)
            {
                minVal = 0;
                maxVal = 0;
            }
            else
            {
                minVal = regionValues.Values.Min();
                maxVal = regionValues.Values.Max();
            }


            IColormap colormap = new Viridis();

            // Fixes luxor disappearing issue
            var features = featureCollection
                .Select(f =>
                {
                    var poly = f.Geometry as Polygon;
                    var multi = f.Geometry as MultiPolygon;

                    double area = 0;
                    if (poly != null)
                        area = poly.Area;
                    else if (multi != null)
                        area = multi.Area;

                    return new
                    {
                        Feature = f,
                        Area = area
                    };
                })
                .OrderByDescending(f => f.Area).Select(f => f.Feature) // largest first
                .ToList();

            foreach (var feature in features)
            {



                string regionNameEnglish = feature.Attributes["NAME_1"].ToString();
                Console.WriteLine(regionNameEnglish);
                double value = regionValues.TryGetValue(regionNameEnglish, out var v) ? v : minVal;

                Color color = colormap.GetColor(value, new ScottPlot.Range(minVal, maxVal));

                if (feature.Geometry is Polygon poly)
                    DrawPolygon(plt, poly, color);
                else if (feature.Geometry is MultiPolygon multi)
                    foreach (Polygon p in multi.Geometries)
                        DrawPolygon(plt, p, color);

                string regionName = feature.Attributes["NL_NAME_1"].ToString();
                // Add region label
                var centroid = feature.Geometry.Centroid;
                var txt = plt.Add.Text(regionName, centroid.X, centroid.Y);

                txt.LabelFontSize = 10;
                txt.Alignment = Alignment.MiddleCenter;
                txt.LabelFontColor = Colors.Black;
                txt.LabelBackgroundColor = Colors.White.WithAlpha(0.7);

            }

            // Add a dummy heatmap to provide ColorAxis
            double[,] dummyData = new double[,] { { minVal, maxVal } };
            var hm = plt.Add.Heatmap(dummyData);
            hm.Colormap = colormap;
            hm.IsVisible = false; // don't actually draw it

            var cb = plt.Add.ColorBar(hm);
            cb.Label = "Value";
            cb.LabelStyle.FontSize = 14;
            plt.Axes.AutoScale();
            return SaveTempPlot(plt, "egypt_heatmap", 1600, 1200);
        }

        private static void DrawPolygon(Plot plt, Polygon poly, Color fillColor)
        {
            double[] xs = poly.ExteriorRing.Coordinates.Select(c => c.X).ToArray();
            double[] ys = poly.ExteriorRing.Coordinates.Select(c => c.Y).ToArray();

            var polyPlot = plt.Add.Polygon(xs.Zip(ys, (x, y) => new ScottPlot.Coordinates(x, y)).ToArray());

            polyPlot.FillColor = fillColor;
            polyPlot.LineColor = Colors.Black;
            polyPlot.LineWidth = 1;


            // Handle holes
            foreach (var hole in poly.Holes)
            {
                double[] hx = hole.Coordinates.Select(c => c.X).ToArray();
                double[] hy = hole.Coordinates.Select(c => c.Y).ToArray();
                var holePoly = plt.Add.Polygon(hx.Zip(hy, (x, y) => new ScottPlot.Coordinates(x, y)).ToArray());

                holePoly.FillColor = Colors.White;
                holePoly.LineColor = Colors.Black;
                holePoly.LineWidth = 1;
            }
        }
    }

}
