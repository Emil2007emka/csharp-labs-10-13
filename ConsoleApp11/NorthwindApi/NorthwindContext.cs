using Microsoft.EntityFrameworkCore;

namespace NorthwindApi;

public class NorthwindContext : DbContext
{
    public NorthwindContext(DbContextOptions<NorthwindContext> options) : base(options)
    {
    }

    public DbSet<Shipper> Shippers => Set<Shipper>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Связываем свойства модели со столбцами таблицы shippers в Northwind.
        var entity = builder.Entity<Shipper>();
        entity.ToTable("shippers");
        entity.HasKey(shipper => shipper.Id);
        // Номер нового перевозчика выдаёт PostgreSQL.
        entity.Property(shipper => shipper.Id).HasColumnName("shipper_id").ValueGeneratedOnAdd();
        entity.Property(shipper => shipper.CompanyName).HasColumnName("company_name").HasMaxLength(40);
        entity.Property(shipper => shipper.Phone).HasColumnName("phone").HasMaxLength(24);
    }
}

public class Shipper
{
    public short Id { get; set; }
    public string CompanyName { get; set; } = "";
    public string? Phone { get; set; }
}
