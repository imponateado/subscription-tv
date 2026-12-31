using System.Net;

namespace SubscriptionTv.Tests;

public class FeedsTests
{
    [Fact]
    public void CsvDoTakeout()
    {
        var csv = "ID do canal,URL do canal,Título do canal\n" +
            "UC1,http://www.youtube.com/channel/UC1,Felps\n" +
            "UC2,http://www.youtube.com/channel/UC2,\"Rena Malik, M.D.\"\n\n\n";
        Assert.Equal([new("UC1", "Felps"), new("UC2", "Rena Malik, M.D.")], Feeds.ParseSubscriptions(csv));
    }

    [Fact]
    public void LinhaMalformadaNaoDerrubaAsOutras() =>
        Assert.Equal([new("UC2", "B")], Feeds.ParseSubscriptions("UC1,x,\"a\"b\nUC2,x,B\n"));

    static string Feed(string id, string published) => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <feed xmlns:yt="http://www.youtube.com/xml/schemas/2015" xmlns="http://www.w3.org/2005/Atom">
         <title>Canal</title>
         <entry>
          <id>yt:video:{id}</id>
          <yt:videoId>{id}</yt:videoId>
          <title>Vídeo &amp; teste</title>
          <author><name>Canal X</name></author>
          <published>{published}</published>
         </entry>
        </feed>
        """;

    [Fact]
    public void FeedRss() =>
        Assert.Equal(
            [new("abc123", "Vídeo & teste", "Canal X", new(2026, 11, 3, 15, 0, 12, TimeSpan.Zero))],
            Feeds.ParseFeed(Feed("abc123", "2026-11-03T15:00:12+00:00")));

    [Fact]
    public async Task FiltraOrdenaEIgnoraCanalComErro()
    {
        var http = new HttpClient(new FakeYouTube(new()
        {
            ["UCvelho"] = Feed("velho", "2026-10-01T00:00:00+00:00"),
            ["UCa"] = Feed("a", "2026-11-02T00:00:00+00:00"),
            ["UCb"] = Feed("b", "2026-11-03T00:00:00+00:00"),
            ["UCinvalido"] = "não é xml",
        }));
        Channel[] channels = [new("UCvelho", ""), new("UCa", ""), new("UC404", ""), new("UCinvalido", ""), new("UCb", "")];

        var videos = await new Feeds([.. channels], http).GetVideos(new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(["b", "a"], videos.Select(v => v.Id));
    }

    class FakeYouTube(Dictionary<string, string> feeds) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct) =>
            Task.FromResult(feeds.TryGetValue(req.RequestUri!.Query.Split('=')[1], out var xml)
                ? new HttpResponseMessage { Content = new StringContent(xml) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
