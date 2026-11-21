using System.Net.Http.Json;
using OpinionesETL.Worker.CsvModels;

namespace OpinionesETL.Worker.Extractors;

public class ApiExtractor : IExtractor<SocialCommentCsv>
{
    private readonly HttpClient _http;
    private readonly string _url;

    public ApiExtractor(HttpClient http, string url)
    {
        _http = http;
        _url = url;
    }

    public string Fuente => "API REST";

    public async Task<List<SocialCommentCsv>> ExtraerAsync()
    {
        var datos = await _http.GetFromJsonAsync<List<SocialCommentCsv>>(_url);
        return datos ?? new List<SocialCommentCsv>();
    }
}
