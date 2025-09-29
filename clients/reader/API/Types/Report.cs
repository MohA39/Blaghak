using reader.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{

    public record Report
    {
        public static Dictionary<string, string> categories = new Dictionary<string, string>()
{
    { "Financial", "الجرائم المالية" },
    { "Organized", "الجريمة المنظمة" },
    { "Terrorism", "الإرهاب" },
    { "Violent", "الجرائم العنيفة" },
    { "Corruption", "الفساد" },
    { "Other", "أخرى" }
};

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("category")]
        public string Category { get; set; }

        public string CategoryArabic => categories[Category];
        [JsonPropertyName("summary")]
        public string Summary { get; set; }

        [JsonPropertyName("priority")]
        public float Priority { get; set; }

        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonPropertyName("channel")]
        public string Channel { get; set; }

        [JsonPropertyName("region")]
        public string Region { get; set; }

        [JsonPropertyName("_client_ts")]
        public DateTime ClientTimestamp { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyName("govid")]
        public string? GovId { get; set; }

        [JsonPropertyName("fullname")]
        public string? FullName { get; set; }

        [JsonPropertyName("phone")]
        public string? Phone { get; set; }


        [JsonPropertyName("is_anonymous")]
        public bool IsAnonymous { get; set; }

        [JsonPropertyName("files")]
        public List<Attachment>? Files { get; set; }

        [JsonPropertyName("comments")]
        public List<Comment> Comments { get; set; } = new List<Comment>();

        [JsonPropertyName("status")]
        public string Status { get; set; }

        public string StatusArabic => ActionOption.Actions[Status];
    }

}
