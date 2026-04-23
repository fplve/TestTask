using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Text;
using TestTask.Data;
using TestTask.Interfaces;
using TestTask.Services;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

// Читаем дату или берём текущую
DateTime date;
if (args.Length > 0 && DateTime.TryParseExact(args[0], "dd.MM.yyyy", null,
                            System.Globalization.DateTimeStyles.None, out var parsedDate))
{
    date = parsedDate;
}
else
{
    Console.Write("Введите дату (ДД.ММ.ГГГГ) или нажмите Enter для текущей даты: ");
    var input = Console.ReadLine();

    if (!string.IsNullOrWhiteSpace(input) && DateTime.TryParseExact(input, "dd.MM.yyyy", null,
                            System.Globalization.DateTimeStyles.None, out var enteredDate))
    {
        date = enteredDate;
    }
    else
    {
        date = DateTime.Today;
        Console.WriteLine("Используется текущая дата.");
    }
}

Console.WriteLine($"Загрузка котировок на {date:dd.MM.yyyy}...");

// Конфигурация
var config = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .Build();

var connectionString = config.GetConnectionString("DefaultConnection");

// Создаём зависимости
var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(connectionString)
    .Options;

using var db = new AppDbContext(options);
using var httpClient = new HttpClient();

ICbService cbrService = new CbService(httpClient, config);
IDatabaseService dbService = new DatabaseService(db);
IExcelService excelService = new ExcelService();

// Основной поток
try
{
    Console.WriteLine("Получение котировок с сайта ЦБ РФ...");
    var valutes = await cbrService.GetRatesAsync(date);
    Console.WriteLine($"Получено валют: {valutes.Count}");

    Console.WriteLine("Сохранение в базу данных...");
    await dbService.SaveRatesAsync(valutes, date);
    Console.WriteLine("Данные сохранены.");

    Console.WriteLine("Формирование Excel-файла...");
    var rates = await dbService.GetRatesForDateAsync(date);
    excelService.GenerateFile(rates, date);
}
catch (Exception ex)
{
    Console.WriteLine($"Ошибка: {ex.Message}");
}