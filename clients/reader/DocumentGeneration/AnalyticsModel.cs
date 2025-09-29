using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.ReportGeneration.ReportDocument
{
    public record RegionStats(string Region, int Count, int Population);
    public record CategoryStats(string Category, int Count);
    public record PriorityStats(string Priority, int Count);
    public record ReporterInfo(string Identifier, int Reports);

    public class AnalyticsModel
    {

        
        [JsonPropertyName("reportsPerDay")]
        public Dictionary<DateTime, int> ReportsPerDay { get; set; }

        [JsonPropertyName("channelDistribution")]
        public List<ChannelStats> ChannelDistribution { get; set; }

        [JsonPropertyName("anonymityStats")]
        public AnonymityStats AnonymityStats { get; set; }

        [JsonPropertyName("regionalTrust")]
        public Dictionary<string, double> RegionalTrust { get; set; }

        [JsonPropertyName("regionalUrgency")]
        public Dictionary<string, double> RegionalUrgency { get; set; }

        [JsonPropertyName("regionalFinancial")]
        public Dictionary<string, double> RegionalFinancial { get; set; }

        [JsonPropertyName("regionalOrganized")]
        public Dictionary<string, double> RegionalOrganized { get; set; }

        [JsonPropertyName("regionalTerrorism")]
        public Dictionary<string, double> RegionalTerrorism { get; set; }

        [JsonPropertyName("regionalViolent")]
        public Dictionary<string, double> RegionalViolent { get; set; }

        [JsonPropertyName("regionalCorruption")]
        public Dictionary<string, double> RegionalCorruption { get; set; }

        [JsonPropertyName("regionalOther")]
        public Dictionary<string, double> RegionalOther { get; set; }

        [JsonPropertyName("executiveSummary")]
        public string ExecutiveSummary { get; set; }

        [JsonPropertyName("keyFindings")]
        public List<string> KeyFindings { get; set; }

        [JsonPropertyName("coreInsights")]
        public Insights CoreInsights { get; set; }

        [JsonPropertyName("recommendations")]
        public List<string> Recommendations { get; set; }

        [JsonPropertyName("startDate")]
        public DateTime StartDate { get; set; }

        [JsonPropertyName("endDate")]
        public DateTime EndDate { get; set; }
    }

    public class ChannelStats
    {
        [JsonPropertyName("channel")]
        public string Channel { get; set; }

        [JsonPropertyName("count")]
        public int Count { get; set; }


    }

    public class AnonymityStats
    {
        [JsonPropertyName("anonymous")]
        public int Anonymous { get; set; }

        [JsonPropertyName("nonAnonymous")]
        public int NonAnonymous { get; set; }
    }

    public class Insights
    {
        [JsonPropertyName("volume")]
        public string Volume { get; set; }

        [JsonPropertyName("anonymity")]
        public string Anonymity { get; set; }

        [JsonPropertyName("regionalTrust")]
        public string RegionalTrust { get; set; }

        [JsonPropertyName("regionalUrgency")]
        public string RegionalUrgency { get; set; }

        [JsonPropertyName("channelDistribution")]
        public string ChannelDistribution { get; set; }
    }
    /*
    List<RegionStats> RegionalDistribution,
    List<CategoryStats> CategoryDistribution,
    List<PriorityStats> PriorityDistribution,
    Dictionary<string, int> KeywordCounts,
    List<(string AddressOrIncident, int Count)> DuplicateReports,
    Dictionary<string, double> ChannelAnonymityRatios, // channel => % anonymous [0..1]

    Dictionary<string, double> RegionAnonymousRatios,  // region => % anonymous
    List<ReporterInfo> RepeatReporters,
    List<(string Region, string Category, int Count)> RegionCategoryCounts,
    Dictionary<string, double> UnderreportingSignals, // region => indicator (0..1)
    */

}
