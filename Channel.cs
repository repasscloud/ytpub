using Google.Apis.YouTube.v3;
using Google.Apis.YouTube.v3.Data;
using System.Text.RegularExpressions;

static class ChannelCommands
{
    public static bool IsVideoId(string id) => Regex.IsMatch(id, "^[A-Za-z0-9_-]{11}$");

    public static string? Local(DateTimeOffset? time) => time?.ToLocalTime().ToString("yyyy-MM-dd HH:mm 'UTC'zzz");

    // Same format that publishAt and --publish-at accept, so `ytpub videos` output can be edited and fed to `ytpub schedule`.
    static string Iso(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm:sszzz");

    // videos.update replaces the whole status part, so send back every writable field we can read.
    // YouTube never returns containsSyntheticMedia, so it can't be carried over.
    public static VideoStatus ScheduleStatus(VideoStatus st, DateTimeOffset? when) => new()
    {
        PrivacyStatus = "private", PublishAtDateTimeOffset = when,
        License = st.License, Embeddable = st.Embeddable, PublicStatsViewable = st.PublicStatsViewable,
        SelfDeclaredMadeForKids = st.SelfDeclaredMadeForKids ?? st.MadeForKids
    };

    static async Task<List<Video>> Fetch(YouTubeService api, IEnumerable<string> ids)
    {
        var result = new List<Video>();
        foreach (var chunk in ids.Chunk(50))
        {
            var q = api.Videos.List("snippet,status");
            q.Id = string.Join(",", chunk);
            q.MaxResults = 50;
            result.AddRange((await q.ExecuteAsync()).Items);
        }
        return result;
    }

    public static async Task<List<Video>> Uploads(YouTubeService api, Channel channel)
    {
        var ids = new List<string>();
        var page = api.PlaylistItems.List("contentDetails");
        page.PlaylistId = channel.ContentDetails.RelatedPlaylists.Uploads;
        page.MaxResults = 50;
        do
        {
            var batch = await page.ExecuteAsync();
            ids.AddRange(batch.Items.Select(i => i.ContentDetails.VideoId));
            page.PageToken = batch.NextPageToken;
        } while (!string.IsNullOrEmpty(page.PageToken));
        return await Fetch(api, ids);
    }

    public static async Task ListVideos(YouTubeService api, Channel channel)
    {
        var videos = await Uploads(api, channel);
        Console.WriteLine("# video_id\tpublish_at\tvisibility\tpublished\ttitle");
        foreach (var v in videos.OrderBy(v => v.Snippet.PublishedAtDateTimeOffset))
        {
            var scheduled = v.Status.PublishAtDateTimeOffset is { } t ? Iso(t) : "-";
            var published = v.Status.PrivacyStatus == "private" ? "-"
                : v.Snippet.PublishedAtDateTimeOffset?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "-";
            Console.WriteLine($"{v.Id}\t{scheduled}\t{v.Status.PrivacyStatus}\t{published}\t{v.Snippet.Title}");
        }
        Console.Error.WriteLine($"{videos.Count} videos. Edit publish_at (or use none to cancel, - to leave as is), then run: ytpub schedule FILE --dry-run");
    }

    public record Line(int Number, string Id, bool Change, DateTimeOffset? When);

    // Check the whole file before any API call.
    public static List<Line> ParseSchedule(string path)
    {
        var lines = new List<Line>();
        var n = 0;
        foreach (var raw in File.ReadAllLines(path))
        {
            n++;
            var text = raw.Trim();
            if (text.Length == 0 || text.StartsWith('#')) continue;
            var fields = text.Contains('\t') ? text.Split('\t') : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 2 || !IsVideoId(fields[0].Trim()))
                throw new Exception($"Line {n}: expected VIDEO_ID and publish time, separated by a tab");
            var value = fields[1].Trim();
            try
            {
                lines.Add(value switch
                {
                    "-" => new Line(n, fields[0].Trim(), false, null),
                    "none" => new Line(n, fields[0].Trim(), true, null),
                    _ => new Line(n, fields[0].Trim(), true, Episode.ParsePublishAt(value))
                });
            }
            catch (Exception ex) { throw new Exception($"Line {n}: {ex.Message}"); }
        }
        var dup = lines.GroupBy(l => l.Id).FirstOrDefault(g => g.Count() > 1);
        if (dup != null) throw new Exception($"Video {dup.Key} is listed more than once");
        Console.WriteLine($"{path}: {lines.Count(l => l.Change)} to schedule or cancel, {lines.Count(l => !l.Change)} left as is");
        return lines;
    }

    public static async Task<int> Schedule(YouTubeService api, Channel channel, List<Line> lines, bool dry)
    {
        var wanted = lines.Where(l => l.Change).ToList();
        if (wanted.Count == 0) { Console.WriteLine("Nothing to change."); return 0; }

        var videos = (await Fetch(api, wanted.Select(l => l.Id))).ToDictionary(v => v.Id);
        int changed = 0, unchanged = 0, problems = 0;
        foreach (var line in wanted)
        {
            var label = $"line {line.Number} {line.Id}";
            if (!videos.TryGetValue(line.Id, out var v) || v.Snippet.ChannelId != channel.Id)
            {
                Console.WriteLine($"SKIP  {label}: not found on this channel"); problems++; continue;
            }
            label += $" {v.Snippet.Title}";
            var current = v.Status.PublishAtDateTimeOffset;
            if (v.Status.PrivacyStatus != "private")
            {
                Console.WriteLine($"SKIP  {label}: it is {v.Status.PrivacyStatus}; only private, never-published videos can be scheduled");
                problems++; continue;
            }
            if (current == line.When) { Console.WriteLine($"SAME  {label}: {Local(current) ?? "not scheduled"}"); unchanged++; continue; }
            Console.WriteLine($"{(dry ? "PLAN" : "SET ")}  {label}: {Local(current) ?? "not scheduled"} -> {Local(line.When) ?? "not scheduled (stays private)"}");
            if (dry) { changed++; continue; }
            try
            {
                var result = await api.Videos.Update(new Video { Id = v.Id, Status = ScheduleStatus(v.Status, line.When) }, "status").ExecuteAsync();
                if (result.Status?.PublishAtDateTimeOffset != line.When)
                    throw new Exception($"YouTube reports {Local(result.Status?.PublishAtDateTimeOffset) ?? "not scheduled"}");
                changed++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAIL  {label}: {ex.Message}"); problems++;
            }
        }
        Console.WriteLine(dry
            ? $"Dry run: {changed} would change, {unchanged} already set, {problems} skipped. Nothing changed."
            : $"{changed} changed, {unchanged} already set, {problems} skipped or failed.");
        return problems == 0 ? 0 : 1;
    }
}
