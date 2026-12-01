using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ExamData;

// Общие операции с базой для Razor Pages и приложения MAUI.
public class ExamStore
{
    private readonly string fileName;

    public ExamStore(string fileName)
    {
        this.fileName = fileName;
    }

    public async Task InitializeAsync()
    {
        await using var db = new ExamContext(fileName);
        await db.Database.EnsureCreatedAsync();
    }

    public async Task<List<Student>> GetStudentsAsync()
    {
        await using var db = new ExamContext(fileName);
        return await db.Students.AsNoTracking().OrderBy(student => student.FullName).ToListAsync();
    }

    public async Task<List<Subject>> GetSubjectsAsync()
    {
        await using var db = new ExamContext(fileName);
        return await db.Subjects.AsNoTracking().OrderBy(subject => subject.Name).ToListAsync();
    }

    public async Task<List<ExamResult>> GetResultsAsync()
    {
        await using var db = new ExamContext(fileName);
        // Сразу загружаем участника и предмет для показа журнала.
        return await db.Results.AsNoTracking()
            .Include(result => result.Student)
            .Include(result => result.Subject)
            .OrderByDescending(result => result.ExamDate)
            .ThenBy(result => result.Student!.FullName)
            .ThenBy(result => result.Id)
            .ToListAsync();
    }

    public async Task SaveStudentAsync(Student input)
    {
        input.FullName = input.FullName.Trim();
        input.School = input.School.Trim();
        Validator.ValidateObject(input, new ValidationContext(input), true);

        await using var db = new ExamContext(fileName);
        Student student = await GetForSaveAsync<Student>(db, input.Id);
        student.FullName = input.FullName;
        student.School = input.School;
        await db.SaveChangesAsync();
    }

    public async Task SaveSubjectAsync(Subject input)
    {
        input.Name = input.Name.Trim();
        Validator.ValidateObject(input, new ValidationContext(input), true);

        await using var db = new ExamContext(fileName);
        Subject subject = await GetForSaveAsync<Subject>(db, input.Id);
        subject.Name = input.Name;
        await SaveWithUniqueCheckAsync(db, "Предмет с таким названием уже есть.");
    }

    public async Task SaveResultAsync(ExamResult input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), true);
        await using var db = new ExamContext(fileName);

        // Проверяем, что выбранные участник и предмет есть в базе.
        if (!await db.Students.AnyAsync(student => student.Id == input.StudentId) ||
            !await db.Subjects.AnyAsync(subject => subject.Id == input.SubjectId))
        {
            throw new ValidationException("Выберите существующего участника и предмет.");
        }

        // Копируем только поля результата, выбранные пользователем.
        ExamResult result = await GetForSaveAsync<ExamResult>(db, input.Id);
        result.StudentId = input.StudentId;
        result.SubjectId = input.SubjectId;
        result.ExamDate = input.ExamDate;
        result.Score = input.Score;
        await SaveWithUniqueCheckAsync(db, "Результат по этому предмету за указанную дату уже есть.");
    }

    public Task DeleteStudentAsync(int id) => DeleteAsync<Student>(id);
    public Task DeleteSubjectAsync(int id) => DeleteAsync<Subject>(id);
    public Task DeleteResultAsync(int id) => DeleteAsync<ExamResult>(id);

    private static async Task<T> GetForSaveAsync<T>(ExamContext db, int id) where T : class, new()
    {
        // При ненулевом номере ищем существующую запись. Иначе создаём новую.
        if (id != 0)
            return await db.Set<T>().FindAsync(id) ?? throw new ValidationException("Запись не найдена.");

        var entity = new T();
        db.Set<T>().Add(entity);
        return entity;
    }

    private static async Task SaveWithUniqueCheckAsync(ExamContext db, string message)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        // Код 2067 означает нарушение ограничения уникальности.
        catch (DbUpdateException error) when (error.InnerException is SqliteException sqlite &&
            sqlite.SqliteExtendedErrorCode == 2067)
        {
            throw new ValidationException(message, error);
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException sqlite &&
            sqlite.SqliteExtendedErrorCode == 787)
        {
            throw new ValidationException("Участник или предмет больше не существует.", error);
        }
    }

    private async Task DeleteAsync<T>(int id) where T : class
    {
        await using var db = new ExamContext(fileName);
        T? entity = await db.Set<T>().FindAsync(id);
        if (entity == null)
            throw new ValidationException("Запись не найдена.");

        db.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
        }
        // Сообщаем, что у удаляемой записи есть связанные результаты.
        catch (DbUpdateException error) when (error.InnerException is SqliteException sqlite &&
            (sqlite.SqliteExtendedErrorCode == 787 || sqlite.SqliteExtendedErrorCode == 1811))
        {
            throw new ValidationException("Сначала удали связанные результаты экзаменов.", error);
        }
    }
}
