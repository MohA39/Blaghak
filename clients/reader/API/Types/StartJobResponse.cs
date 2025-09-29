using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    class StartJobResponse
    {
        [JsonPropertyName("jobId")]

        public string JobId { get; set; }

        [JsonPropertyName("statusUrl")]
        public string StatusUrl { get; set; }
    }
}
