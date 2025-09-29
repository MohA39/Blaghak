using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace reader.ReportGeneration.ReportDocument
{
    static class SampleDataProvider
    {
        public static AnalyticsModel GenerateSampleAnalytics()
        {
            // small synthetic dataset for demonstration
            var today = DateTime.Today;
            var days = Enumerable.Range(0, 90).Select(d => today.AddDays(-d)).Reverse().ToList();
            var rand = new Random(42);

            var reportsPerDay = days.ToDictionary(d => d, d => rand.Next(0, 40));

            var channels = new List<ChannelStats>
            {
                new ChannelStats { Channel = "Tor", Count = 420 },
                new ChannelStats { Channel = "I2P", Count = 120 },
                new ChannelStats { Channel = "Clearnet", Count = 860 },
            };
           
            var anonymityStats = new AnonymityStats { Anonymous = 100, NonAnonymous = 200 } ;

            Dictionary<string, double> regionalTrust = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            Dictionary<string, double> regionalUrgency = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } }; 
            Dictionary<string, double> regionalFinancial = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };

            Dictionary<string, double> regionalOrganized = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            Dictionary<string, double> regionalTerrorism = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            Dictionary<string, double> regionalViolent = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            Dictionary<string, double> regionalCorruption = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            Dictionary<string, double> regionalOther = new Dictionary<string, double>() { { "AdDaqahliyah", 509 }, { "AlBahralAhmar", 200 }, { "AlBuhayrah", 100 }, { "AlFayyum", 1000 }, { "AlUqsur", 600 }, { "Qina", 2000 } };
            return new AnalyticsModel() {
                ReportsPerDay = reportsPerDay,
                ChannelDistribution = channels,

                AnonymityStats = anonymityStats,
                RegionalTrust = regionalTrust,
                RegionalUrgency = regionalUrgency,
                RegionalFinancial = regionalFinancial,
                RegionalOrganized = regionalOrganized,
                RegionalTerrorism = regionalTerrorism,
                RegionalViolent = regionalViolent,
                RegionalCorruption = regionalCorruption,
                RegionalOther = regionalOther };

        }
    }

}
