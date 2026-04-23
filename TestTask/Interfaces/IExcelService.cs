using TestTask.Models;

namespace TestTask.Interfaces;

public interface IExcelService
{
    void GenerateFile(List<(Currency Currency, Rate Rate)> rates, DateTime date);
}
