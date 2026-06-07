using System.Text.Json;
using System.Text.Json.Serialization;

namespace DropDownTerminal.Contracts.Messages;

public static class BridgeJson
{
    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
