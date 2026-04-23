using OfficeOpenXml;
using TestTask.Interfaces;
using TestTask.Models;

namespace TestTask.Services;
public class ExcelService : IExcelService
{
    public void GenerateFile(List<(Currency Currency, Rate Rate)> rates, DateTime date)
    {
        // Установка лицензии для EPPlus 8+
        ExcelPackage.License.SetNonCommercialPersonal("Test Corp");

        var fileName = $"{date:yyyyMMdd}.xlsx";
        var filePath = Path.Combine(Directory.GetCurrentDirectory(), fileName);

        using var package = new ExcelPackage();

        foreach (var (baseCurrency, baseRate) in rates)
        {
            // Один лист на каждую валюту
            var sheet = package.Workbook.Worksheets.Add(baseCurrency.CharCode);

            // Заголовки
            sheet.Cells[1, 1].Value = "Валюта";
            sheet.Cells[1, 2].Value = "Код";
            sheet.Cells[1, 3].Value = $"Курс в {baseCurrency.CharCode}";

            // Базовый курс в рублях за единицу
            var baseRatePerUnit = baseRate.Value / baseRate.Nominal;

            int row = 2;
            foreach (var (targetCurrency, targetRate) in rates)
            {
                var targetRatePerUnit = targetRate.Value / targetRate.Nominal;

                // Кросс-курс: сколько единиц targetCurrency за 1 единицу baseCurrency
                var crossRate = baseRatePerUnit / targetRatePerUnit;

                sheet.Cells[row, 1].Value = targetCurrency.CharCode;
                sheet.Cells[row, 2].Value = targetCurrency.NumCode;
                sheet.Cells[row, 3].Value = Math.Round(crossRate, 4);
                row++;
            }

            // Автоширина колонок
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }

        // Если файл уже существует, то перезаписываем
        package.SaveAs(new FileInfo(filePath));

        Console.WriteLine($"Файл сохранён: {filePath}");
    }
}
