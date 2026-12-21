using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

record Caption(string File, string Language, string Name);

record Episode(string Channel, string Video, string Title, bool MadeForKids,
    string? DescriptionFile = null, string? Thumbnail = null, Caption[]? Subtitles = null,
    string? PlaylistId = null, string Privacy = "private", string? PublishAt = null,
    string CategoryId = "24", string Language = "en-AU", string[]? Tags = null,
    bool NotifySubscribers = false, bool? ContainsSyntheticMedia = null)
{
    public static Episode Load(string path)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };
        return JsonSerializer.Deserialize<Episode>(File.ReadAllText(path), options)
            ?? throw new Exception("Empty manifest");
    }

    public static void CheckAlias(string name)
    {
        if (!Regex.IsMatch(name, @"\A[a-z0-9][a-z0-9_-]{0,63}\z"))
            throw new Exception("Use a lowercase channel alias with letters, numbers, - or _");
    }

    static void CheckFile(string path, string extensions, long limit = long.MaxValue)
    {
        if (!Path.IsPathFullyQualified(path)) throw new Exception($"Expected absolute path: {path}");
        if (!extensions.Split(' ').Contains(Path.GetExtension(path).ToLowerInvariant()))
            throw new Exception($"Expected {extensions}: {path}");
        using var stream = File.OpenRead(path);
        if (stream.Length == 0 || stream.Length > limit) throw new Exception($"Invalid file size: {path}");
        Console.WriteLine($"OK  {path} ({stream.Length:N0} bytes)");
    }

    public (string Description, DateTimeOffset? Schedule) Validate()
    {
        CheckAlias(Channel);
        CheckFile(Video, ".mp4 .mov .webm .mkv .m4v .avi");
        if (Thumbnail != null) CheckFile(Thumbnail, ".jpg .jpeg .png", 2*1024*1024);
        if (DescriptionFile != null) CheckFile(DescriptionFile, ".txt .md");
        var description = DescriptionFile == null ? "" : File.ReadAllText(DescriptionFile);
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 100 ||
            System.Text.Encoding.UTF8.GetByteCount(description) > 5000 ||
            (Title + description).IndexOfAny(['<','>']) >= 0)
            throw new Exception("Check title (1–100), description (5000 UTF-8 bytes) and remove < or >");
        if (Privacy is not ("private" or "public" or "unlisted")) throw new Exception("Invalid privacy");
        if (!Regex.IsMatch(CategoryId, "^[0-9]+$") || string.IsNullOrWhiteSpace(Language)
            || PlaylistId != null && !Regex.IsMatch(PlaylistId, "^[a-zA-Z0-9_-]+$"))
            throw new Exception("Invalid category, language or playlist ID");
        if (Tags != null && (Tags.Any(string.IsNullOrWhiteSpace) ||
            Tags.Sum(t => t.Length + (t.Contains(' ') ? 2 : 0)) + Tags.Length - 1 > 500))
            throw new Exception("Invalid or excessive tags");
        var seen = new HashSet<(string,string)>();
        foreach (var c in Subtitles ?? [])
        {
            if (c == null || string.IsNullOrWhiteSpace(c.Language) || string.IsNullOrWhiteSpace(c.Name)
                || !seen.Add((c.Language,c.Name))) throw new Exception("Invalid or duplicate caption track");
            CheckFile(c.File, ".srt .vtt", 100*1024*1024);
        }
        DateTimeOffset? schedule = null;
        if (PublishAt != null)
        {
            if (Privacy != "private" || !Regex.IsMatch(PublishAt, @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(Z|[+-]\d\d:\d\d)$")
                || !DateTimeOffset.TryParse(PublishAt, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var time) || time <= DateTimeOffset.UtcNow)
                throw new Exception("Scheduling requires private visibility and a future timestamp with UTC offset");
            schedule = time.ToUniversalTime();
        }
        Console.WriteLine($"{Channel} | {Title} | {Privacy} | {schedule:O}");
        return (description, schedule);
    }
}
