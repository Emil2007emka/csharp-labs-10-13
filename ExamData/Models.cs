using System;
using System.ComponentModel.DataAnnotations;

namespace ExamData;

// Атрибуты моделей задают правила проверки для обеих лабораторных.
public class Student
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите ФИО."), StringLength(120)]
    [Display(Name = "ФИО")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Введите название школы."), StringLength(100)]
    [Display(Name = "Школа")]
    public string School { get; set; } = "";
}

public class Subject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название предмета."), StringLength(80)]
    [Display(Name = "Предмет")]
    public string Name { get; set; } = "";
}

public class ExamResult
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите участника.")]
    [Display(Name = "Участник")]
    public int StudentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Выберите предмет.")]
    [Display(Name = "Предмет")]
    public int SubjectId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Дата экзамена")]
    public DateOnly ExamDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(0, 100, ErrorMessage = "Балл должен быть от 0 до 100.")]
    [Display(Name = "Балл")]
    public int Score { get; set; }

    // EF Core заполняет эти свойства при загрузке связанных данных.
    public Student? Student { get; set; }
    public Subject? Subject { get; set; }
}
