using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace reader.API.Types
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChannelType
    {
        tor,
        i2p,
        clearnet
    }
}
