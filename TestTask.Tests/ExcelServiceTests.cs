using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestTask.Interfaces;
using TestTask.Models;
using TestTask.Services;

namespace TestTask.Tests;

public class ExcelServiceTests : IDisposable
{
    private readonly IExcelService _excelService;
    private readonly DateTime _testDate = new DateTime(2026, 4, 22);
    private readonly string _expectedFileName;

    public ExcelServiceTests()
    {
        _excelService = new ExcelService();
        _expectedFileName = Path.Combine(Directory.GetCurrentDirectory(),
            $"{_testDate:yyyyMMdd}.xlsx");
    }

    private List<(Currency Currency, Rate Rate)> GetTestData() => new()
    {
        (
            new Currency { CurrencyID = 1, ID = "R01235", NumCode = "840", CharCode = "USD" },
            new Rate { RateID = 1, CurrencyID = 1, Date = _testDate, Nominal = 1, Value = 80.7597m }
        ),
        (
            new Currency { CurrencyID = 2, ID = "R01239", NumCode = "978", CharCode = "EUR" },
            new Rate { RateID = 2, CurrencyID = 2, Date = _testDate, Nominal = 1, Value = 93.6714m }
        )
    };

    [Fact]
    public void GenerateFile_CreatesFile()
    {
        _excelService.GenerateFile(GetTestData(), _testDate);
        Assert.True(File.Exists(_expectedFileName));
    }

    [Fact]
    public void GenerateFile_CreatesCorrectNumberOfSheets()
    {
        _excelService.GenerateFile(GetTestData(), _testDate);
        ExcelPackage.License.SetNonCommercialPersonal("Test Corp");
        using var package = new ExcelPackage(new FileInfo(_expectedFileName));

        Assert.Equal(2, package.Workbook.Worksheets.Count);
    }

    [Fact]
    public void GenerateFile_SheetNamesMatchCurrencies()
    {
        _excelService.GenerateFile(GetTestData(), _testDate);
        ExcelPackage.License.SetNonCommercialPersonal("Test Corp");
        using var package = new ExcelPackage(new FileInfo(_expectedFileName));

        var sheetNames = package.Workbook.Worksheets.Select(w => w.Name).ToList();
        Assert.Contains("USD", sheetNames);
        Assert.Contains("EUR", sheetNames);
    }

    [Fact]
    public void GenerateFile_OverwritesExistingFile()
    {
        // Создаём файл первый раз
        _excelService.GenerateFile(GetTestData(), _testDate);
        var firstWriteTime = File.GetLastWriteTime(_expectedFileName);

        // Небольшая задержка чтобы время записи отличалось
        Thread.Sleep(1000);

        // Создаём файл второй раз
        _excelService.GenerateFile(GetTestData(), _testDate);
        var secondWriteTime = File.GetLastWriteTime(_expectedFileName);

        Assert.True(secondWriteTime > firstWriteTime);
    }

    [Fact]
    public void GenerateFile_ContainsCorrectRowCount()
    {
        _excelService.GenerateFile(GetTestData(), _testDate);
        ExcelPackage.License.SetNonCommercialPersonal("Test Corp");
        using var package = new ExcelPackage(new FileInfo(_expectedFileName));

        var sheet = package.Workbook.Worksheets["USD"];
        // 1 строка заголовок + 2 валюты
        Assert.Equal(3, sheet.Dimension.Rows);
    }

    // Удаляем тестовый файл после каждого теста
    public void Dispose()
    {
        if (File.Exists(_expectedFileName))
            File.Delete(_expectedFileName);
    }
}

