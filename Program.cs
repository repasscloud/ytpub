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
ytpub scheduled [--channel ALIAS]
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
    if (args is ["upload",_] or ["upload",_,"--dry-run"])
    {
        episode = Episode.Load(args[1]);
        metadata = episode.Validate();
        if (args.Length == 3) { Console.WriteLine("Local checks passed. No API calls."); return 0; }
        alias = episode.Channel;
    }
    else if (login) alias = args[2];
    else if (args is ["status",_,"--channel",_] or ["scheduled" or "playlists","--channel",_]) alias = args[^1];
    else if (args is ["status",_] or ["scheduled" or "playlists"])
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
    Console.WriteLine($"{alias}  {channel.Id}  {channel.Snippet.Title}");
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
    else if (args[0] == "status")
    {
        var query = api.Videos.List("snippet,status,processingDetails");
        query.Id = args[1];
        var v = (await query.ExecuteAsync()).Items.SingleOrDefault();
        if (v == null || v.Snippet.ChannelId != channel.Id) throw new Exception("Video not found on selected channel");
        Console.WriteLine($"{v.Snippet.Title}\n{v.Status.UploadStatus} {v.ProcessingDetails?.ProcessingStatus} {v.Status.PrivacyStatus} {v.Status.PublishAtDateTimeOffset:O} {v.Status.FailureReason} {v.Status.RejectionReason}");
    }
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
