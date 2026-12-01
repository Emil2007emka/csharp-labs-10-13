using System.Threading.Tasks;
using ExamData;
using Microsoft.Maui.Controls;

namespace ConsoleApp13;

public class StudentsPage : ExamPage
{
    private readonly Entry fullName;
    private readonly Entry school;
    private readonly Button save;
    private int selectedId;

    public StudentsPage(ExamStore store, Task databaseReady) : base("Участники", store, databaseReady)
    {
        fullName = MakeEntry("Фамилия Имя Отчество", 120);
        school = MakeEntry("Название школы", 100);
        AddFormField("ФИО", fullName);
        AddFormField("Школа", school);
        save = AddSaveButton(SaveAsync, Clear);
    }

    protected override async Task LoadAsync()
    {
        var students = await Store.GetStudentsAsync();
        Rows.Children.Clear();
        if (students.Count == 0)
            ShowEmpty("Участники ещё не добавлены.");

        foreach (Student student in students)
        {
            AddRow($"{student.FullName}\n{student.School}", () =>
            {
                // Переносим данные выбранного участника в форму редактирования.
                selectedId = student.Id;
                fullName.Text = student.FullName;
                school.Text = student.School;
                save.Text = "Сохранить";
            }, async () =>
            {
                await Store.DeleteStudentAsync(student.Id);
                if (selectedId == student.Id)
                    Clear();
                await LoadAsync();
            });
        }
    }

    private async Task SaveAsync()
    {
        var student = new Student
        {
            Id = selectedId,
            FullName = fullName.Text ?? "",
            School = school.Text ?? ""
        };
        await Store.SaveStudentAsync(student);
        Clear();
        await LoadAsync();
    }

    private void Clear()
    {
        // После сброса форма снова готова к добавлению участника.
        selectedId = 0;
        fullName.Text = "";
        school.Text = "";
        save.Text = "Добавить";
    }
}
