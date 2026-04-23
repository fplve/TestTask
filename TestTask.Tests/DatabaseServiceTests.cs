using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestTask.Data;
using TestTask.Models;
using TestTask.Services;

namespace TestTask.Tests;

public class DatabaseServiceTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private List<CbValute> GetTestValutes() => new()
    {
        new CbValute { ID = "R01235", NumCode = "840", CharCode = "USD", Nominal = 1, Value = 80.7597m },
        new CbValute { ID = "R01239", NumCode = "978", CharCode = "EUR", Nominal = 1, Value = 93.6714m }
    };

    [Fact]
    public async Task SaveRatesAsync_AddsCurrenciesIfNotExist()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);

        Assert.Equal(2, db.Currencies.Count());
    }

    [Fact]
    public async Task SaveRatesAsync_DoesNotDuplicateCurrency()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        // Сохраняем два раза
        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);
        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today.AddDays(1));

        // Валюты не должны задвоиться
        Assert.Equal(2, db.Currencies.Count());
    }

    [Fact]
    public async Task SaveRatesAsync_AddsRates()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);

        Assert.Equal(2, db.Rates.Count());
    }

    [Fact]
    public async Task SaveRatesAsync_UpdatesExistingRate()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);

        // Обновляем значение
        var updated = GetTestValutes();
        updated[0].Value = 99.9999m;
        await service.SaveRatesAsync(updated, DateTime.Today);

        var rate = db.Rates.First(r => r.CurrencyID ==
            db.Currencies.First(c => c.CharCode == "USD").CurrencyID);

        Assert.Equal(99.9999m, rate.Value);
    }

    [Fact]
    public async Task SaveRatesAsync_OnlyOneRatePerCurrencyPerDate()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);
        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);

        Assert.Equal(2, db.Rates.Count());
    }

    [Fact]
    public async Task GetRatesForDateAsync_ReturnsCorrectDate()
    {
        using var db = CreateInMemoryContext();
        var service = new DatabaseService(db);

        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today);
        await service.SaveRatesAsync(GetTestValutes(), DateTime.Today.AddDays(-1));

        var result = await service.GetRatesForDateAsync(DateTime.Today);

        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(DateTime.Today, r.Rate.Date));
    }
}
