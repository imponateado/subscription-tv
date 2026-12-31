using System.Collections.Concurrent;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace SubscriptionTv;

public record Channel(string Id, string Title);

public record Video(string Id, string Title, string Channel, DateTimeOffset Published);

public class Feeds(List<Channel> channels, HttpClient http)
{
    static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    static readonly XNamespace Yt = "http://www.youtube.com/xml/schemas/2015";

    /// <summary>Vídeos de todos os canais publicados desde <paramref name="since"/>, mais novos primeiro.</summary>
    public async Task<List<Video>> GetVideos(DateTimeOffset since)
    {
        var all = new ConcurrentBag<Video>();
        await Parallel.ForEachAsync(channels, new ParallelOptions { MaxDegreeOfParallelism = 16 }, async (c, ct) =>
        {
            try
            {
                var xml = await http.GetStringAsync($"https://www.youtube.com/feeds/videos.xml?channel_id={c.Id}", ct);
                foreach (var v in ParseFeed(xml)) all.Add(v);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or XmlException or FormatException)
            {
                Console.Error.WriteLine($"falhou {c.Title} ({c.Id}): {e.Message}");
            }
        });
        return all.Where(v => v.Published >= since).OrderByDescending(v => v.Published).ToList();
    }

    /// <summary>Formato do Takeout: id, url, título. O cabeçalho varia com o idioma, então só aceitamos linhas cujo id começa com UC.</summary>
    public static List<Channel> ParseSubscriptions(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv)) { Delimiters = [","] };
        var channels = new List<Channel>();
        while (!parser.EndOfData)
        {
            string[]? row;
            try { row = parser.ReadFields(); }
            catch (MalformedLineException) { continue; }
            if (row?[0].StartsWith("UC", StringComparison.Ordinal) == true)
                channels.Add(new(row[0], row.ElementAtOrDefault(2) ?? ""));
        }
        return channels;
    }

    // shortcut: o RSS do YouTube só traz os 15 uploads mais recentes do canal; para períodos longos em canais muito ativos, migrar pra YouTube Data API.
    public static List<Video> ParseFeed(string xml) =>
    [
        .. from e in XDocument.Parse(xml).Root!.Elements(Atom + "entry")
           let id = (string?)e.Element(Yt + "videoId")
           let published = (DateTimeOffset?)e.Element(Atom + "published")
           where !string.IsNullOrEmpty(id) && published != null
           select new Video(
               id,
               (string?)e.Element(Atom + "title") ?? "",
               (string?)e.Element(Atom + "author")?.Element(Atom + "name") ?? "",
               published.Value)
    ];
}
