using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

record Caption(string File, string Language, string Name);

record Translation(string Title, string? DescriptionFile = null);

record Metadata(string Description, DateTimeOffset? Schedule, DateTimeOffset? Recorded,
    Dictionary<string, (string Title, string Description)> Localizations);

record Episode(string Channel, string Video, string Title, bool MadeForKids,
    string? DescriptionFile = null, string? Thumbnail = null, Caption[]? Subtitles = null,
    string? PlaylistId = null, string Privacy = "private", string? PublishAt = null,
    string CategoryId = "24", string Language = "en-AU", string[]? Tags = null,
    bool NotifySubscribers = false, bool? ContainsSyntheticMedia = null,
    string? AudioLanguage = null, string? RecordingDate = null, string? License = null,
    bool? Embeddable = null, bool? PublicStatsViewable = null, bool? PaidProductPlacement = null,
    Dictionary<string, Translation>? Localizations = null)
{
    public static Episode Load(string path)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            TypeInfoResolver = AppJson.Default
        };
        var info = (System.Text.Json.Serialization.Metadata.JsonTypeInfo<Episode>)options.GetTypeInfo(typeof(Episode));
        return JsonSerializer.Deserialize(File.ReadAllText(path), info)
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

    static void CheckText(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 100 ||
            System.Text.Encoding.UTF8.GetByteCount(description) > 5000 ||
            (title + description).IndexOfAny(['<','>']) >= 0)
            throw new Exception("Check title (1–100), description (5000 UTF-8 bytes) and remove < or >");
    }

    public static DateTimeOffset ParsePublishAt(string value)
    {
        if (!Regex.IsMatch(value, @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(Z|[+-]\d\d:\d\d)$")
            || !DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var time) || time <= DateTimeOffset.UtcNow)
            throw new Exception("Scheduling requires private visibility and a future timestamp with UTC offset, e.g. 2027-01-09T19:00:00+10:30");
        return time.ToUniversalTime();
    }

    public static DateTimeOffset ParseRecordingDate(string value)
    {
        var styles = System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal;
        if (!Regex.IsMatch(value, @"^\d{4}-\d\d-\d\d(T\d\d:\d\d:\d\d(Z|[+-]\d\d:\d\d))?$")
            || !DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, styles, out var date)
            || date > DateTimeOffset.UtcNow)
            throw new Exception("recordingDate must be a past date such as 2026-12-18 or 2026-12-18T19:00:00+10:30");
        return date.ToUniversalTime();
    }

    public static bool IsLanguage(string? code) =>
        code != null && Regex.IsMatch(code, @"\A[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*\z");

    public Metadata Validate()
    {
        CheckAlias(Channel);
        CheckFile(Video, ".mp4 .mov .webm .mkv .m4v .avi");
        if (Thumbnail != null) CheckFile(Thumbnail, ".jpg .jpeg .png", 2*1024*1024);
        if (DescriptionFile != null) CheckFile(DescriptionFile, ".txt .md");
        var description = DescriptionFile == null ? "" : File.ReadAllText(DescriptionFile);
        CheckText(Title, description);
        if (Privacy is not ("private" or "public" or "unlisted")) throw new Exception("Invalid privacy");
        if (!Regex.IsMatch(CategoryId, "^[0-9]+$") || !IsLanguage(Language)
            || AudioLanguage != null && !IsLanguage(AudioLanguage)
            || PlaylistId != null && !Regex.IsMatch(PlaylistId, "^[a-zA-Z0-9_-]+$"))
            throw new Exception("Invalid category, language, audio language or playlist ID");
        if (License is not (null or "youtube" or "creativeCommon"))
            throw new Exception("License must be youtube or creativeCommon");
        DateTimeOffset? recorded = RecordingDate == null ? null : ParseRecordingDate(RecordingDate);
        var localized = new Dictionary<string, (string Title, string Description)>();
        foreach (var (code, t) in Localizations ?? [])
        {
            if (!IsLanguage(code) || code.Equals(Language, StringComparison.OrdinalIgnoreCase) || t == null)
                throw new Exception($"Invalid localization language {code} (must differ from language)");
            if (t.DescriptionFile != null) CheckFile(t.DescriptionFile, ".txt .md");
            var text = t.DescriptionFile == null ? "" : File.ReadAllText(t.DescriptionFile);
            CheckText(t.Title, text);
            localized[code] = (t.Title, text);
        }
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
            if (Privacy != "private") throw new Exception("Scheduling requires private visibility and a future timestamp with UTC offset");
            schedule = ParsePublishAt(PublishAt);
        }
        Console.WriteLine($"{Channel} | {Title} | {Privacy} | {schedule:O}");
        Console.WriteLine($"language {Language} | audio {AudioLanguage ?? Language} | recorded {(recorded == null ? "not set" : recorded.Value.ToString("yyyy-MM-dd"))} | license {License ?? "default"} | localizations {localized.Count}");
        if (recorded == null)
            Console.Error.WriteLine("WARNING: recordingDate is not set (optional). The upload will go ahead without it. Add e.g. \"recordingDate\": \"2026-12-18\" to the manifest, or add it after the upload with the ytpub update command printed at the end.");
        return new Metadata(description, schedule, recorded, localized);
    }
}
