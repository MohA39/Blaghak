using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    public class UserKeyData
    {
        [JsonPropertyName("user_id")]
        public string UserID { get; set; }

        [JsonPropertyName("key_id")]
        public string KeyID { get; set; }

        public string Signature { get; set; }
    }
}
