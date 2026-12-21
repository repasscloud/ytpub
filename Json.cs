using System.Text.Json.Serialization;

// Source-generated JSON keeps the native AOT binary free of reflection-based serialization.
// Property names match the files written by earlier versions.
record ChannelRecord(string Id, string Title);

record StartedReceipt(
    [property: JsonPropertyName("channel")] string Channel,
    [property: JsonPropertyName("Video")] string Video,
    [property: JsonPropertyName("state")] string State);

record ProgressReceipt(
    [property: JsonPropertyName("channel")] string Channel,
    [property: JsonPropertyName("Video")] string Video,
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("done")] List<string> Done);

[JsonSerializable(typeof(Episode))]
[JsonSerializable(typeof(ChannelRecord))]
[JsonSerializable(typeof(StartedReceipt))]
[JsonSerializable(typeof(ProgressReceipt))]
partial class AppJson : JsonSerializerContext;
