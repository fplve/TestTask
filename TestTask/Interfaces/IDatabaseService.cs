using TestTask.Models;

namespace TestTask.Interfaces;

public interface IDatabaseService
{
    Task SaveRatesAsync(List<CbValute> valutes, DateTime date);
    Task<List<(Currency Currency, Rate Rate)>> GetRatesForDateAsync(DateTime date);
}
