using System.Text.Json;
using System.Text.Json.Serialization;

namespace Backend.Agent.Evaluation;

/// <summary>How the cases, the reports and the baselines are written as JSON.</summary>
internal static class EvaluationJson
{
    /// <summary>The options of every file of the evaluation: camel case, enums by name, indented, strict.</summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}
