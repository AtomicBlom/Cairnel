using System.Text.Json.Serialization;

namespace BinaryVibrance.Cairnel.Client;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Answer))]
internal sealed partial class ClientJson : JsonSerializerContext;
