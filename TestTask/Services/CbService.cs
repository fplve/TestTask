using Microsoft.Extensions.Configuration;
using Polly;
using Polly.Retry;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using TestTask.Interfaces;
using TestTask.Models;

namespace TestTask.Services;
public class CbService : ICbService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly AsyncRetryPolicy _retryPolicy;

    public CbService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _baseUrl = config["CbSettings:BaseUrl"]!;

        // 3 попытки
        _retryPolicy = Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (exception, timeSpan, attempt, _) =>
                {
                    Console.WriteLine($"Попытка {attempt} не удалась: {exception.Message}. " +
                                      $"Повтор через {timeSpan.TotalSeconds} сек...");
                });
    }

    public async Task<List<CbValute>> GetRatesAsync(DateTime date)
    {
        if (date > DateTime.Today)
            throw new ArgumentException($"Данные на {date:dd.MM.yyyy} могут быть не коррыктными.");

        var url = $"{_baseUrl}?date_req={date:dd.MM.yyyy}";

        var bytes = await _retryPolicy.ExecuteAsync(() =>
            _httpClient.GetByteArrayAsync(url));

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var xml = Encoding.GetEncoding("windows-1251").GetString(bytes);

        // Проверка на валидность XML перед парсингом
        ValidateXml(xml);

        var doc = XDocument.Parse(xml);

        var result = doc.Root!.Elements("Valute").Select(v => new CbValute
        {
            ID = v.Attribute("ID")!.Value,
            NumCode = v.Element("NumCode")!.Value,
            CharCode = v.Element("CharCode")!.Value,
            Nominal = int.Parse(v.Element("Nominal")!.Value),
            Value = decimal.Parse(v.Element("Value")!.Value,
                           new CultureInfo("ru-RU"))
        }).ToList();

        if (!result.Any())
            throw new InvalidDataException("ЦБ РФ вернул пустой список валют.");

        return result;
    }
    private void ValidateXml(string xml)
    {
        var schemas = new XmlSchemaSet(); 
        schemas.Add("", XmlReader.Create(new StringReader(File.ReadAllText(Path.Combine("Xsd", "ValCurs.xsd")))));

        var doc = XDocument.Parse(xml);
        var errors = new List<string>();

        doc.Validate(schemas, (_, e) => errors.Add(e.Message));

        if (errors.Any())
            throw new InvalidDataException($"XML не прошёл валидацию: {string.Join(", ", errors)}");
    }
}