using System.Text.Json;
using System.Text.Json.Serialization;

namespace Entities.Game;

public static class HybridJson
{
    static readonly JsonSerializerOptions Options = new(GameJson.Options) {
        IgnoreReadOnlyProperties=false, DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull
    };
    /// <summary>Serialize hybrid AI data with read-only properties included and null values omitted.</summary>
    public static string Write<T>(T value)=>JsonSerializer.Serialize(value,Options);
}
