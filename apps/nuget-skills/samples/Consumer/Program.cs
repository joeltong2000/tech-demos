using TechDemos.JdeHelpers;

var today = DateOnly.FromDateTime(DateTime.UtcNow);
var julian = JdeJulianDate.ToJulian(today);
var key = new JdeDocumentKey("00001", "SO", 1001);

Console.WriteLine("TechDemos.JdeHelpers consumer sample");
Console.WriteLine($"  Package:         {typeof(JdeJulianDate).Assembly.GetName().Version}");
Console.WriteLine($"  Today (UTC):     {today:yyyy-MM-dd}");
Console.WriteLine($"  JDE Julian:      {JdeJulianDate.Format(julian)}");
Console.WriteLine($"  Document key:    {key.ToCanonical()}");
Console.WriteLine($"  Batch number:    {JdeBatchNumber.Format(42)}");
Console.WriteLine("OK");
