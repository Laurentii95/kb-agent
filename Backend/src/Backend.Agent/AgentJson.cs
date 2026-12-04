using System.Text.Encodings.Web;
using System.Text.Json;

namespace Backend.Agent;

/// <summary>The JSON format of the arguments and the results of the tools.</summary>
internal static class AgentJson
{
    /// <summary>
    /// Camel-case names, with required and non-nullable values enforced when reading; text is written unescaped, since
    /// it is read by the model and never embedded in a web page.
    /// </summary>
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
