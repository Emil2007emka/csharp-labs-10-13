using System.Threading.Tasks;
using ExamData;
using Microsoft.Maui.Controls;

namespace ConsoleApp13;

public class SubjectsPage : ExamPage
{
    private readonly Entry name;
    private readonly Button save;
    private int selectedId;

    public SubjectsPage(ExamStore store, Task databaseReady) : base("Предметы", store, databaseReady)
    {
        name = MakeEntry("Название предмета", 80);
        AddFormField("Предмет", name);
        save = AddSaveButton(SaveAsync, Clear);
    }

    protected override async Task LoadAsync()
    {
        var subjects = await Store.GetSubjectsAsync();
        Rows.Children.Clear();
        if (subjects.Count == 0)
            ShowEmpty("Предметы ещё не добавлены.");

        foreach (Subject subject in subjects)
        {
            AddRow(subject.Name, () =>
            {
                // Идентификатор предмета нужен для сохранения изменений в той же записи.
                selectedId = subject.Id;
                name.Text = subject.Name;
                save.Text = "Сохранить";
            }, async () =>
            {
                await Store.DeleteSubjectAsync(subject.Id);
                if (selectedId == subject.Id)
                    Clear();
                await LoadAsync();
            });
        }
    }

    private async Task SaveAsync()
    {
        var subject = new Subject { Id = selectedId, Name = name.Text ?? "" };
        // Хранилище проверяет название и сообщает, если оно уже занято.
        await Store.SaveSubjectAsync(subject);
        Clear();
        await LoadAsync();
    }

    private void Clear()
    {
        selectedId = 0;
        name.Text = "";
        save.Text = "Добавить";
    }
}
