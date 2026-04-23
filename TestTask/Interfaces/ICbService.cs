using TestTask.Models;

namespace TestTask.Interfaces;

public interface ICbService
{
    Task<List<CbValute>> GetRatesAsync(DateTime date);
}
