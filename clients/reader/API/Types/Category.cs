using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public class Category
    {
        public static new Dictionary<string, string> categories = new Dictionary<string, string>
{
    { "Financial", "مالية" },
    { "Organized", "منظمة" },
    { "Terrorism", "إرهاب" },
    { "Violent", "عنف" },
    { "Corruption", "فساد" },
    { "Other", "أخرى" }
};

        [JsonPropertyName("id")]
        public string Id { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("arabic_name")]
        public string Arabic_name { get; set; }
    }
}
