using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using ExamData;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace ConsoleApp13;

public class ResultsPage : ExamPage
{
    private readonly Picker studentPicker;
    private readonly Picker subjectPicker;
    private readonly DatePicker date;
    private readonly Entry score;
    private readonly Button save;
    private List<Student> students = new();
    private List<Subject> subjects = new();
    private int selectedId;

    public ResultsPage(ExamStore store, Task databaseReady) : base("Результаты ЕГЭ", store, databaseReady)
    {
        studentPicker = MakePicker("Выберите участника", nameof(Student.FullName));
        subjectPicker = MakePicker("Выберите предмет", nameof(Subject.Name));
        date = new DatePicker { Date = DateTime.Today, Format = "dd.MM.yyyy", TextColor = Color.FromArgb("#113237") };
        score = MakeEntry("От 0 до 100", 3);
        score.Keyboard = Keyboard.Numeric;
        AddFormField("Участник", studentPicker);
        AddFormField("Предмет", subjectPicker);
        AddFormField("Дата экзамена", date);
        AddFormField("Балл", score);
        save = AddSaveButton(SaveAsync, Clear);
    }

    protected override async Task LoadAsync()
    {
        // Запоминаем выбранные номера, чтобы восстановить выбор после обновления списков.
        int studentId = SelectedStudentId();
        int subjectId = SelectedSubjectId();
        students = await Store.GetStudentsAsync();
        subjects = await Store.GetSubjectsAsync();
        studentPicker.ItemsSource = students;
        subjectPicker.ItemsSource = subjects;
        studentPicker.SelectedIndex = students.FindIndex(student => student.Id == studentId);
        subjectPicker.SelectedIndex = subjects.FindIndex(subject => subject.Id == subjectId);
        // Для добавления результата нужны хотя бы один участник и один предмет.
        bool canAddResult = students.Count > 0 && subjects.Count > 0;
        save.IsEnabled = canAddResult;

        var results = await Store.GetResultsAsync();
        Rows.Children.Clear();
        if (!canAddResult)
            ShowEmpty("Сначала добавь участника и предмет на соседних вкладках.");
        else if (results.Count == 0)
            ShowEmpty("Результаты ещё не добавлены.");

        foreach (ExamResult result in results)
        {
            string text = $"{result.Student?.FullName} · {result.Subject?.Name}\n{result.ExamDate:dd.MM.yyyy} · {result.Score} баллов";
            AddRow(text, () => Edit(result), async () =>
            {
                await Store.DeleteResultAsync(result.Id);
                if (selectedId == result.Id)
                    Clear();
                await LoadAsync();
            });
        }
    }

    private async Task SaveAsync()
    {
        if (!int.TryParse(score.Text, out int points))
            throw new ValidationException("Введи целое число баллов от 0 до 100.");

        // Передаём в хранилище номера участника и предмета, дату и балл.
        var result = new ExamResult
        {
            Id = selectedId,
            StudentId = SelectedStudentId(),
            SubjectId = SelectedSubjectId(),
            ExamDate = DateOnly.FromDateTime(date.Date),
            Score = points
        };
        await Store.SaveResultAsync(result);
        Clear();
        await LoadAsync();
    }

    private void Edit(ExamResult result)
    {
        // Номер загруженной записи определяет, что при сохранении её нужно обновить.
        selectedId = result.Id;
        studentPicker.SelectedIndex = students.FindIndex(student => student.Id == result.StudentId);
        subjectPicker.SelectedIndex = subjects.FindIndex(subject => subject.Id == result.SubjectId);
        date.Date = result.ExamDate.ToDateTime(TimeOnly.MinValue);
        score.Text = result.Score.ToString();
        save.Text = "Сохранить";
    }

    private void Clear()
    {
        selectedId = 0;
        studentPicker.SelectedIndex = -1;
        subjectPicker.SelectedIndex = -1;
        date.Date = DateTime.Today;
        score.Text = "";
        save.Text = "Добавить";
    }

    private int SelectedStudentId() => (studentPicker.SelectedItem as Student)?.Id ?? 0;
    private int SelectedSubjectId() => (subjectPicker.SelectedItem as Subject)?.Id ?? 0;

    private static Picker MakePicker(string title, string property)
    {
        return new Picker
        {
            Title = title,
            TextColor = Color.FromArgb("#113237"),
            TitleColor = Color.FromArgb("#51696A"),
            ItemDisplayBinding = new Binding(property),
            BackgroundColor = Colors.White
        };
    }
}
