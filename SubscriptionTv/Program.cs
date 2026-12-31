using SubscriptionTv;

var csvPath = args.FirstOrDefault() ?? "subscriptions.csv";
string csv;
try
{
    csv = File.ReadAllText(csvPath);
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"não consegui ler {csvPath}: {e.Message}");
    return 1;
}
var channels = Feeds.ParseSubscriptions(csv);
Console.WriteLine($"{channels.Count} canais carregados de {csvPath}");

// O wwwroot fica junto do executável, não na pasta de onde ele é chamado
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Services.AddSingleton(new Feeds(channels, new HttpClient { Timeout = TimeSpan.FromSeconds(15) }));
builder.Services.AddRazorComponents().AddInteractiveServerComponents(o =>
    // Sem isso, um celular com a tela apagada por mais de 3 min perde a fila
    o.DisconnectedCircuitRetentionPeriod = TimeSpan.FromHours(12));

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// 0.0.0.0 = escuta na rede local, pra abrir no celular
app.Run("http://0.0.0.0:3000");
return 0;
