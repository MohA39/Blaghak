using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace reader.ReportGeneration.ReportDocument
{

    public static class RegionMapper
    {
        private static readonly Dictionary<string, string> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Cairo", "AlQahirah" },
        { "Alexandria", "AlIskandariyah" },
        { "Giza", "AlJizah" },
        { "Port Said", "BurSa`id" },
        { "Suez", "AsSuways" },
        { "Damietta", "Dumyat" },
        { "Dakahlia", "AdDaqahliyah" },
        { "Sharqia", "AshSharqiyah" },
        { "Kafr El Sheikh", "KafrashShaykh" },
        { "Gharbia", "AlGharbiyah" },
        { "Monufia", "AlMinufiyah" },
        { "Qalyubia", "AlQalyubiyah" },
        { "Beheira", "AlBuhayrah" },
        { "Ismailia", "AlIsma`iliyah" },
        { "Minya", "AlMinya" },
        { "Beni Suef", "BaniSuwayf" },
        { "Faiyum", "AlFayyum" },
        { "Asyut", "Asyut" },
        { "Sohag", "Suhaj" },
        { "Qena", "Qina" },
        { "Luxor", "AlUqsur" },
        { "Aswan", "Aswan" },
        { "Red Sea", "AlBahralAhmar" },
        { "New Valley", "AlWadialJadid" },
        { "Matrouh", "Matrouh" },
        { "North Sinai", "ShamalSina'" },
        { "South Sinai", "JanubSina'" }
    };

        public static string Normalize(string input)
        {
            return Map.TryGetValue(input.Trim(), out var normalized)
                ? normalized
                : input;
        }

        public static void NormalizeRegions(AnalyticsModel model)
        {
            model.RegionalTrust = NormalizeDict(model.RegionalTrust);
            model.RegionalUrgency = NormalizeDict(model.RegionalUrgency);
            model.RegionalFinancial = NormalizeDict(model.RegionalFinancial);
            model.RegionalOrganized = NormalizeDict(model.RegionalOrganized);
            model.RegionalTerrorism = NormalizeDict(model.RegionalTerrorism);
            model.RegionalViolent = NormalizeDict(model.RegionalViolent);
            model.RegionalCorruption = NormalizeDict(model.RegionalCorruption);
            model.RegionalOther = NormalizeDict(model.RegionalOther);
        }

        private static Dictionary<string, double> NormalizeDict(Dictionary<string, double> dict)
        {
            if (dict == null) return null;

            return dict.ToDictionary(
                kvp => Normalize(kvp.Key),
                kvp => kvp.Value
            );
        }
    }

}
