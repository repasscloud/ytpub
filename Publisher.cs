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

    public static async Task Upload(YouTubeService api, Episode e, Metadata m, string manifest, string channel)
    {
        var parts = new List<string> {"snippet", "status"};
        var video = new Video
        {
            Snippet = new VideoSnippet
            {
                Title = e.Title, Description = m.Description, CategoryId = e.CategoryId,
                Tags = e.Tags, DefaultLanguage = e.Language, DefaultAudioLanguage = e.AudioLanguage ?? e.Language
            },
            Status = new VideoStatus
            {
                PrivacyStatus = e.Privacy, PublishAtDateTimeOffset = m.Schedule,
                SelfDeclaredMadeForKids = e.MadeForKids, ContainsSyntheticMedia = e.ContainsSyntheticMedia,
                License = e.License, Embeddable = e.Embeddable, PublicStatsViewable = e.PublicStatsViewable
            }
        };
        if (m.Recorded != null)
        {
            video.RecordingDetails = new VideoRecordingDetails { RecordingDateDateTimeOffset = m.Recorded };
            parts.Add("recordingDetails");
        }
        if (e.PaidProductPlacement != null)
        {
            video.PaidProductPlacementDetails = new VideoPaidProductPlacementDetails
                { HasPaidProductPlacement = e.PaidProductPlacement };
            parts.Add("paidProductPlacementDetails");
        }
        if (m.Localizations.Count > 0)
        {
            video.Localizations = m.Localizations.ToDictionary(l => l.Key,
                l => new VideoLocalization { Title = l.Value.Title, Description = l.Value.Description });
            parts.Add("localizations");
        }
        using var file = File.OpenRead(e.Video);
        var request = api.Videos.Insert(video,string.Join(",",parts),file,"application/octet-stream");
        request.NotifySubscribers = e.NotifySubscribers;
        request.ChunkSize = 8*1024*1024;
        request.ProgressChanged += p => Console.Error.Write($"\rUploaded {p.BytesSent * 100.0/file.Length:F1}%");
        var receipt = manifest + ".receipt.json";
        if (File.Exists(receipt)) throw new Exception($"Check existing receipt before uploading again: {receipt}");
        // Reserve the manifest even if the server response is lost.
        using (var output = new FileStream(receipt, FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(output, new StartedReceipt(channel, e.Video, "started"), AppJson.Default.StartedReceipt);
        Complete(await request.UploadAsync());
        var id = request.ResponseBody.Id ?? throw new Exception("No video ID returned");
        Console.WriteLine($"\nhttps://youtu.be/{id}");
        var done = new List<string>();
        void Save(string step)
        {
            done.Add(step);
            File.WriteAllText(receipt + ".tmp", JsonSerializer.Serialize(new ProgressReceipt(channel, e.Video, id, done), AppJson.Default.ProgressReceipt));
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
        if (m.Recorded == null)
            Console.Error.WriteLine($"WARNING: no recording date was set. To add it to this video:\n  ytpub update {id} --recording-date YYYY-MM-DD --channel {e.Channel}");
    }
}
