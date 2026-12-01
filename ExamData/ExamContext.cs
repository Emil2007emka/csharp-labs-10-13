using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ExamData;

public class ExamContext : DbContext
{
    private readonly string fileName;

    public ExamContext(string fileName)
    {
        this.fileName = fileName;
    }

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<ExamResult> Results => Set<ExamResult>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = fileName,
            ForeignKeys = true
        };

        options.UseSqlite(connection.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // База данных не допускает одинаковых названий предметов.
        builder.Entity<Subject>().HasIndex(subject => subject.Name).IsUnique();

        var result = builder.Entity<ExamResult>();
        // Ограничение SQLite проверяет балл при записи результата.
        result.ToTable("ExamResults", table =>
            table.HasCheckConstraint("CK_ExamResults_Score", "Score BETWEEN 0 AND 100"));
        // Нельзя удалить участника или предмет, пока на него ссылается результат.
        result.HasOne(row => row.Student).WithMany()
            .HasForeignKey(row => row.StudentId).OnDelete(DeleteBehavior.Restrict);
        result.HasOne(row => row.Subject).WithMany()
            .HasForeignKey(row => row.SubjectId).OnDelete(DeleteBehavior.Restrict);
        // Для участника, предмета и даты допускается один результат.
        result.HasIndex(row => new { row.StudentId, row.SubjectId, row.ExamDate }).IsUnique();
    }
}
