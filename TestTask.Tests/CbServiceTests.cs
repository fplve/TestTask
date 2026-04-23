using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using TestTask.Interfaces;
using TestTask.Services;

namespace TestTask.Tests;

public class CbServiceTests
{
    private ICbService CreateService(string xmlContent)
    {
        // Конвертируем xml в windows-1251 байты, как реальный ЦБ РФ
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding("windows-1251").GetBytes(xmlContent);

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new ByteArrayContent(bytes)
            });

        var httpClient = new HttpClient(handlerMock.Object);

        var configMock = new Mock<IConfiguration>();
        configMock.Setup(c => c["CbSettings:BaseUrl"])
                  .Returns("https://www.cbr.ru/scripts/XML_daily.asp");

        return new CbService(httpClient, configMock.Object);
    }

    private const string ValidXml = """
    <?xml version="1.0" encoding="windows-1251"?>
    <ValCurs Date="22.04.2025" name="Foreign Currency Market">
        <Valute ID="R01235">
            <NumCode>840</NumCode>
            <CharCode>USD</CharCode>
            <Nominal>1</Nominal>
            <Name>Доллар США</Name>
            <Value>80,7597</Value>
            <VunitRate>80,7597</VunitRate>
        </Valute>
        <Valute ID="R01239">
            <NumCode>978</NumCode>
            <CharCode>EUR</CharCode>
            <Nominal>1</Nominal>
            <Name>Евро</Name>
            <Value>93,6714</Value>
            <VunitRate>93,6714</VunitRate>
        </Valute>
    </ValCurs>
    """;

    [Fact]
    public async Task GetRatesAsync_ReturnsCorrectCount()
    {
        var service = CreateService(ValidXml);
        var result = await service.GetRatesAsync(new DateTime(2026, 4, 22));
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetRatesAsync_ParsesFieldsCorrectly()
    {
        var service = CreateService(ValidXml);
        var result = await service.GetRatesAsync(new DateTime(2026, 4, 22));

        var usd = result.First(v => v.CharCode == "USD");
        Assert.Equal("R01235", usd.ID);
        Assert.Equal("840", usd.NumCode);
        Assert.Equal(1, usd.Nominal);
        Assert.Equal(80.7597m, usd.Value);
    }

    [Fact]
    public async Task GetRatesAsync_ParsesDecimalWithCommaCorrectly()
    {
        var service = CreateService(ValidXml);
        var result = await service.GetRatesAsync(new DateTime(2026, 4, 22));

        var eur = result.First(v => v.CharCode == "EUR");
        Assert.Equal(93.6714m, eur.Value);
    }

    [Fact]
    public async Task GetRatesAsync_ThrowsOnEmptyResponse()
    {
        var emptyXml = """
        <?xml version="1.0" encoding="windows-1251"?>
        <ValCurs Date="22.04.2025" name="Foreign Currency Market">
        </ValCurs>
        """;

        var service = CreateService(emptyXml);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            service.GetRatesAsync(new DateTime(2026, 4, 22)));
    }

    [Fact]
    public async Task GetRatesAsync_ThrowsOnFutureDate()
    {
        var service = CreateService(ValidXml);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetRatesAsync(DateTime.Today.AddDays(1)));
    }

}
