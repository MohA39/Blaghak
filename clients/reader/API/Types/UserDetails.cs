using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public class UserDetails
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("position")]
        public string Position { get; set; }

        public string TitledName => Position + ". " + Name;

        [JsonPropertyName("department_name")]
        public string Department { get; set; }

    }
}
