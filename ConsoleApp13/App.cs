using System.IO;
using System.Threading.Tasks;
using ExamData;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;

namespace ConsoleApp13;

public class App : Application
{
    private readonly ExamStore store;
    private readonly Task databaseReady;

    public App()
    {
        // SQLite хранится в папке данных приложения на устройстве.
        string fileName = Path.Combine(FileSystem.AppDataDirectory, "exams.db");
        store = new ExamStore(fileName);
        databaseReady = store.InitializeAsync();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var pages = new TabbedPage
        {
            BarBackgroundColor = Color.FromArgb("#113237"),
            BarTextColor = Colors.White,
            SelectedTabColor = Colors.White,
            UnselectedTabColor = Color.FromArgb("#BCD6D8")
        };
        // Все вкладки используют одно хранилище и ждут его инициализации.
        pages.Children.Add(new ResultsPage(store, databaseReady));
        pages.Children.Add(new StudentsPage(store, databaseReady));
        pages.Children.Add(new SubjectsPage(store, databaseReady));
        return new Window(pages);
    }
}
