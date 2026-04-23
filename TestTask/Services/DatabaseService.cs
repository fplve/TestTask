using Microsoft.EntityFrameworkCore;
using TestTask.Data;
using TestTask.Interfaces;
using TestTask.Models;

namespace TestTask.Services;
public class DatabaseService : IDatabaseService
{
    private readonly AppDbContext _db;

    public DatabaseService(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveRatesAsync(List<CbValute> valutes, DateTime date)
    {
        foreach (var valute in valutes)
        {
            // »щем валюту по CharCode, если нет, то добавл€ем
            var currency = await _db.Currencies
                .FirstOrDefaultAsync(c => c.CharCode == valute.CharCode);

            if (currency == null)
            {
                currency = new Currency
                {
                    ID = valute.ID,
                    NumCode = valute.NumCode,
                    CharCode = valute.CharCode
                };
                _db.Currencies.Add(currency);
                await _db.SaveChangesAsync();
            }

            // »щем котировку за эту дату. ќбновл€ем или добавл€ем новую
            var rate = await _db.Rates
                .FirstOrDefaultAsync(r => r.CurrencyID == currency.CurrencyID
                                       && r.Date == date.Date);

            if (rate == null)
            {
                _db.Rates.Add(new Rate
                {
                    CurrencyID = currency.CurrencyID,
                    Date = date.Date,
                    Nominal = valute.Nominal,
                    Value = valute.Value
                });
            }
            else
            {
                rate.Nominal = valute.Nominal;
                rate.Value = valute.Value;
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task<List<(Currency Currency, Rate Rate)>> GetRatesForDateAsync(DateTime date)
    {
        return await _db.Currencies
            .Join(_db.Rates,
                c => c.CurrencyID,
                r => r.CurrencyID,
                (c, r) => new { Currency = c, Rate = r })
            .Where(x => x.Rate.Date == date.Date)
            .Select(x => new ValueTuple<Currency, Rate>(x.Currency, x.Rate))
            .ToListAsync();
    }
}