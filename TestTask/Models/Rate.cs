namespace TestTask.Models;
public class Rate
{
    public int RateID { get; set; }
    public int CurrencyID { get; set; }
    public DateTime Date { get; set; }
    public int Nominal { get; set; }
    public decimal Value { get; set; }
}