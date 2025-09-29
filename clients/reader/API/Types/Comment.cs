using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public class Comment
    {
        [JsonPropertyName("author")]
        public UserDetails Author { get; set; }

        [JsonPropertyName("created_at")]
        public DateTimeOffset CreatedAt { get; set; }
        [JsonPropertyName("comment_content")]
        public string Text { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ActionType Action { get; set; }

        [JsonPropertyName("new_status")]
        public string Status { get; set; }

        [JsonPropertyName("new_priority")]
        public double? Priority { get; set; }
    }
}
