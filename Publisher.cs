using Google.Apis.YouTube.v3;
using Google.Apis.YouTube.v3.Data;
using Google.Apis.Upload;
using System.Text.Json;

static class Publisher
{
    static void Complete(IUploadProgress result)
    {
        if (result.Status != UploadStatus.Completed)
            throw result.Exception ?? new IOException("Upload incomplete");
    }

    public static async Task Upload(YouTubeService api, Episode e, string description,
        DateTimeOffset? schedule, string manifest, string channel)
    {
        var video = new Video
        {
            Snippet = new VideoSnippet
            {
                Title = e.Title, Description = description, CategoryId = e.CategoryId,
                Tags = e.Tags, DefaultLanguage = e.Language
            },
            Status = new VideoStatus
            {
                PrivacyStatus = e.Privacy, PublishAtDateTimeOffset = schedule,
                SelfDeclaredMadeForKids = e.MadeForKids, ContainsSyntheticMedia = e.ContainsSyntheticMedia
            }
        };
        using var file = File.OpenRead(e.Video);
        var request = api.Videos.Insert(video,"snippet,status",file,"application/octet-stream");
        request.NotifySubscribers = e.NotifySubscribers;
        request.ChunkSize = 8*1024*1024;
        request.ProgressChanged += p => Console.Error.Write($"\rUploaded {p.BytesSent * 100.0/file.Length:F1}%");
        var receipt = manifest + ".receipt.json";
        if (File.Exists(receipt)) throw new Exception($"Check existing receipt before uploading again: {receipt}");
        // Reserve the manifest even if the server response is lost.
        using (var output = new FileStream(receipt, FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(output, new {channel, e.Video, state = "started"});
        Complete(await request.UploadAsync());
        var id = request.ResponseBody.Id ?? throw new Exception("No video ID returned");
        Console.WriteLine($"\nhttps://youtu.be/{id}");
        var done = new List<string>();
        void Save(string step)
        {
            done.Add(step);
            File.WriteAllText(receipt + ".tmp", JsonSerializer.Serialize(new {channel, e.Video, id, done}));
            File.Move(receipt + ".tmp", receipt, true);
            Console.WriteLine(step);
        }
        Save("video");
        if (e.Thumbnail != null)
        {
            using var thumb = File.OpenRead(e.Thumbnail);
            var mime = e.Thumbnail.EndsWith(".png",StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
            Complete(await api.Thumbnails.Set(id,thumb,mime).UploadAsync());
            Save("thumbnail");
        }
        foreach (var track in e.Subtitles ?? [])
        {
            using var stream = File.OpenRead(track.File);
            var caption = new Google.Apis.YouTube.v3.Data.Caption
            {
                Snippet = new CaptionSnippet
                {
                    VideoId = id, Language = track.Language, Name = track.Name, IsDraft = false
                }
            };
            Complete(await api.Captions.Insert(caption,"snippet",stream,"application/octet-stream").UploadAsync());
            Save($"caption {track.Language} {track.Name}");
        }
        if (e.PlaylistId != null)
        {
            var item = new PlaylistItem { Snippet = new PlaylistItemSnippet
            {
                PlaylistId = e.PlaylistId, ResourceId = new ResourceId {Kind = "youtube#video", VideoId = id}
            }};
            await api.PlaylistItems.Insert(item,"snippet").ExecuteAsync();
            Save("playlist");
        }
        Save("complete");
    }
}
