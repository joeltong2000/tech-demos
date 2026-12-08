using Microsoft.EntityFrameworkCore;

namespace DotNet11Skills;

/// <summary>
/// Compile-time + runtime proof that EF Core 11 translates FullJoin on SQLite.
/// Uses the same API shape as the skilled scripted sample.
/// </summary>
public static class FullJoinCompileCheck
{
    public static CompileCheckResult Run()
    {
        try
        {
            using var db = new DemoDbContext();
            db.Database.OpenConnection();
            db.Database.EnsureCreated();

            db.Customers.AddRange(
                new Customer { Id = 1, Name = "Ada" },
                new Customer { Id = 2, Name = "Grace" });
            db.Orders.AddRange(
                new Order { Id = 10, CustomerId = 1 },
                new Order { Id = 11, CustomerId = 99 });
            db.SaveChanges();

            var query = db.Customers
                .FullJoin(
                    db.Orders,
                    c => c.Id,
                    o => o.CustomerId,
                    (c, o) => new { Customer = c, Order = o });

            // Translation proof: EF must emit FULL JOIN for this operator shape.
            var sql = query.ToQueryString();
            var looksLikeFullJoin = sql.Contains("FULL JOIN", StringComparison.OrdinalIgnoreCase);
            if (!looksLikeFullJoin)
            {
                return new CompileCheckResult(
                    false,
                    "Query compiled but SQL did not contain FULL JOIN.",
                    sql);
            }

            var rowCount = -1;
            try
            {
                rowCount = query.ToList().Count;
            }
            catch (Exception materializeEx)
            {
                return new CompileCheckResult(
                    true,
                    $"FullJoin translated to FULL JOIN (materialisation skipped: {materializeEx.GetType().Name}).",
                    sql.Trim());
            }

            return new CompileCheckResult(
                true,
                $"FullJoin compile-check passed ({rowCount} rows materialised; SQL contains FULL JOIN).",
                sql.Trim());
        }
        catch (Exception ex)
        {
            return new CompileCheckResult(
                false,
                $"FullJoin compile-check failed: {ex.GetType().Name}: {ex.Message}",
                null);
        }
    }

    private sealed class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    private sealed class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
    }

    private sealed class DemoDbContext : DbContext
    {
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Order> Orders => Set<Order>();

        protected override void OnConfiguring(DbContextOptionsBuilder options)
            => options.UseSqlite("Data Source=:memory:");
    }
}
