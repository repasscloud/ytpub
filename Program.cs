using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Upload;
using Google.Apis.Util.Store;
using Google.Apis.YouTube.v3;
using Google.Apis.YouTube.v3.Data;
using System.Text.Json;

const string usage = """
ytpub --version
ytpub auth login ALIAS
ytpub auth list
ytpub upload MANIFEST [--dry-run]
ytpub status VIDEO_ID [--channel ALIAS]
ytpub update VIDEO_ID [--recording-date DATE] [--audio-language CODE] [--publish-at TIME|none] [--channel ALIAS] [--dry-run]
ytpub scheduled [--channel ALIAS]
ytpub videos [--channel ALIAS] > list.tsv
ytpub schedule FILE [--channel ALIAS] [--dry-run]
ytpub playlists [--channel ALIAS]
""";
try
{
    if (args is [] or ["--help"] or ["-h"]) { Console.WriteLine(usage); return 0; }
    if (args is ["--version"] or ["-v"])
    {
        Console.WriteLine(typeof(Episode).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "unknown");
        return 0;
    }
    var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ytpub");
    var profiles = Path.Combine(root, "channels");
    var saved = Directory.Exists(profiles) ? Directory.GetFiles(profiles, "*.json") : [];
    if (args is ["auth","list"])
    {
        if (saved.Length == 0) Console.WriteLine("No saved channels");
        foreach (var path in saved)
            Console.WriteLine($"{Path.GetFileNameWithoutExtension(path)}  {File.ReadAllText(path)}");
        return 0;
    }
    var login = args is ["auth","login",_];
    string alias;
    Episode? episode = null;
    Metadata? metadata = null;
    UpdateRequest? update = null;
    List<ChannelCommands.Line>? scheduleFile = args is ["schedule", var file, ..] ? ChannelCommands.ParseSchedule(file) : null;
    string? channelOption = null;
    if (args is ["update", _, ..])
    {
        DateTimeOffset? date = null, publishAt = null; string? audio = null; bool dry = false, schedule = false;
        for (var i = 2; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new Exception($"{args[i]} needs a value");
            switch (args[i])
            {
                case "--recording-date": date = Episode.ParseRecordingDate(Next()); break;
                case "--audio-language":
                    audio = Next();
                    if (!Episode.IsLanguage(audio)) throw new Exception("Invalid audio language, e.g. en-AU");
                    break;
                case "--publish-at":
                    var value = Next();
                    publishAt = value == "none" ? null : Episode.ParsePublishAt(value);
                    schedule = true;
                    break;
                case "--channel": channelOption = Next(); break;
                case "--dry-run": dry = true; break;
                default: throw new Exception(usage);
            }
        }
        if (!ChannelCommands.IsVideoId(args[1]))
            throw new Exception("Expected an 11-character video ID, e.g. 3TL3XKPIjms");
        if (date == null && audio == null && !schedule)
            throw new Exception("Pass at least one of --recording-date, --audio-language or --publish-at");
        update = new UpdateRequest(args[1], date, audio, schedule, publishAt, dry);
    }
    if (args is ["upload",_] or ["upload",_,"--dry-run"])
    {
        episode = Episode.Load(args[1]);
        metadata = episode.Validate();
        if (args.Length == 3) { Console.WriteLine("Local checks passed. No API calls."); return 0; }
        alias = episode.Channel;
    }
    else if (login) alias = args[2];
    else if (update != null && channelOption != null) alias = channelOption;
    else if (args is ["status",_,"--channel",_] or ["scheduled" or "playlists" or "videos","--channel",_]
        or ["schedule",_,"--channel",_] or ["schedule",_,"--channel",_,"--dry-run"] or ["schedule",_,"--dry-run","--channel",_])
        alias = args[Array.IndexOf(args, "--channel") + 1];
    else if (args is ["status",_] or ["scheduled" or "playlists" or "videos"] or ["schedule",_] or ["schedule",_,"--dry-run"] || update != null)
        alias = saved.Length == 1 ? Path.GetFileNameWithoutExtension(saved[0])
            : throw new Exception("Log in first or specify --channel ALIAS");
    else throw new Exception(usage);
    Episode.CheckAlias(alias);
    var profile = Path.Combine(profiles, alias + ".json");
    if (!login && !File.Exists(profile)) throw new Exception($"Run ytpub auth login {alias}");
    Directory.CreateDirectory(profiles);
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(root, (UnixFileMode)448);
    using var secrets = File.OpenRead(Path.Combine(root,"client_secret.json"));
    var store = new FileDataStore(Path.Combine(root,"tokens"), true);
    if (login) await store.DeleteAsync<Google.Apis.Auth.OAuth2.Responses.TokenResponse>(alias);
    var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
        GoogleClientSecrets.FromStream(secrets).Secrets, [YouTubeService.Scope.YoutubeForceSsl],
        alias, CancellationToken.None, store);
    using var api = new YouTubeService(new BaseClientService.Initializer
        { HttpClientInitializer = credential, ApplicationName = "ytpub" });
    var mine = api.Channels.List("snippet,contentDetails");
    mine.Mine = true;
    var channel = (await mine.ExecuteAsync()).Items.Single();
    // stderr, so `ytpub videos > list.tsv` captures only the list.
    Console.Error.WriteLine($"{alias}  {channel.Id}  {channel.Snippet.Title}");
    if (File.Exists(profile) && JsonDocument.Parse(File.ReadAllText(profile))
        .RootElement.GetProperty("Id").GetString() != channel.Id)
        throw new Exception("Channel mismatch. Log in with the original account or use a new alias.");
    if (login)
    {
        File.WriteAllText(profile, JsonSerializer.Serialize(new ChannelRecord(channel.Id, channel.Snippet.Title), AppJson.Default.ChannelRecord));
        return 0;
    }
    if (episode != null)
        await Publisher.Upload(api, episode, metadata!, args[1], channel.Id);
    else if (update != null)
    {
        var query = api.Videos.List("snippet,recordingDetails,status");
        query.Id = update.VideoId;
        var v = (await query.ExecuteAsync()).Items.SingleOrDefault();
        if (v == null || v.Snippet.ChannelId != channel.Id) throw new Exception("Video not found on selected channel");
        Console.WriteLine(v.Snippet.Title);
        var body = new Video { Id = v.Id };
        var parts = new List<string>();
        if (update.RecordingDate != null)
        {
            Console.WriteLine($"recording date: {v.RecordingDetails?.RecordingDateDateTimeOffset?.ToString("yyyy-MM-dd") ?? "not set"} -> {update.RecordingDate:yyyy-MM-dd}");
            body.RecordingDetails = new VideoRecordingDetails { RecordingDateDateTimeOffset = update.RecordingDate };
            parts.Add("recordingDetails");
        }
        if (update.AudioLanguage != null)
        {
            Console.WriteLine($"audio language: {v.Snippet.DefaultAudioLanguage ?? "not set"} -> {update.AudioLanguage}");
            // videos.update replaces the whole snippet, so send back every writable field unchanged.
            var s = v.Snippet;
            body.Snippet = new VideoSnippet
            {
                Title = s.Title, Description = s.Description, Tags = s.Tags, CategoryId = s.CategoryId,
                DefaultLanguage = s.DefaultLanguage, DefaultAudioLanguage = update.AudioLanguage
            };
            parts.Add("snippet");
        }
        if (update.Schedule)
        {
            var st = v.Status;
            if (st.PrivacyStatus != "private")
                throw new Exception($"Only private videos can be scheduled; this one is {st.PrivacyStatus}. Make it private in Studio first.");
            Console.WriteLine($"publish at: {Local(st.PublishAtDateTimeOffset) ?? "not scheduled"} -> {Local(update.PublishAt) ?? "not scheduled (stays private)"}");
            body.Status = ChannelCommands.ScheduleStatus(st, update.PublishAt);
            parts.Add("status");
        }
        if (update.DryRun) { Console.WriteLine("Dry run: nothing changed."); return 0; }
        var result = await api.Videos.Update(body, string.Join(",", parts)).ExecuteAsync();
        Console.WriteLine("updated");
        if (update.Schedule)
            Console.WriteLine($"YouTube now reports publish at: {Local(result.Status?.PublishAtDateTimeOffset) ?? "not scheduled"}");
    }
    else if (args[0] == "status")
    {
        var query = api.Videos.List("snippet,status,processingDetails");
        query.Id = args[1];
        var v = (await query.ExecuteAsync()).Items.SingleOrDefault();
        if (v == null || v.Snippet.ChannelId != channel.Id) throw new Exception("Video not found on selected channel");
        Console.WriteLine($"{v.Snippet.Title}\n{v.Status.UploadStatus} {v.ProcessingDetails?.ProcessingStatus} {v.Status.PrivacyStatus} {v.Status.PublishAtDateTimeOffset:O} {v.Status.FailureReason} {v.Status.RejectionReason}");
    }
    else if (args[0] == "videos") await ChannelCommands.ListVideos(api, channel);
    else if (args[0] == "schedule") return await ChannelCommands.Schedule(api, channel, scheduleFile!, args.Contains("--dry-run"));
    else if (args[0] == "playlists")
    {
        var query = api.Playlists.List("snippet,status,contentDetails");
        query.Mine = true;
        query.MaxResults = 50;
        var count = 0;
        Console.WriteLine("Playlist ID\tVisibility\tVideos\tTitle");
        do
        {
            var page = await query.ExecuteAsync();
            foreach (var item in page.Items)
            {
                Console.WriteLine($"{item.Id}\t{item.Status?.PrivacyStatus}\t{item.ContentDetails?.ItemCount}\t{item.Snippet.Title}");
                count++;
            }
            query.PageToken = page.NextPageToken;
        } while (!string.IsNullOrEmpty(query.PageToken));
        Console.WriteLine($"{count} playlists");
    }
    else
    {
        var page = api.PlaylistItems.List("contentDetails");
        page.PlaylistId = channel.ContentDetails.RelatedPlaylists.Uploads;
        page.MaxResults = 50;
        var results = new List<Video>();
        do
        {
            var batch = await page.ExecuteAsync();
            if (batch.Items.Count == 0) break;
            var videos = api.Videos.List("snippet,status");
            videos.Id = string.Join(",",batch.Items.Select(i => i.ContentDetails.VideoId));
            results.AddRange((await videos.ExecuteAsync()).Items.Where(v =>
                v.Status.PrivacyStatus == "private" && v.Status.PublishAtDateTimeOffset > DateTimeOffset.UtcNow));
            page.PageToken = batch.NextPageToken;
        } while (!string.IsNullOrEmpty(page.PageToken));
        foreach (var v in results.OrderBy(v => v.Status.PublishAtDateTimeOffset))
            Console.WriteLine($"{v.Status.PublishAtDateTimeOffset:O}  {v.Id}  {v.Snippet.Title}");
        Console.WriteLine($"{results.Count} scheduled");
    }
    return 0;
}
catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }

static string? Local(DateTimeOffset? time) => ChannelCommands.Local(time);

record UpdateRequest(string VideoId, DateTimeOffset? RecordingDate, string? AudioLanguage,
    bool Schedule, DateTimeOffset? PublishAt, bool DryRun);
