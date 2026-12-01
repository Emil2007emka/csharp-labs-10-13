using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using ExamData;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace ConsoleApp13;

// Общая страница для формы, списка записей и сообщений об ошибках.
public abstract class ExamPage : ContentPage
{
    private readonly Task databaseReady;
    private readonly ScrollView scroll;
    private readonly Label status;
    private bool busy;

    protected ExamPage(string title, ExamStore store, Task databaseReady)
    {
        Title = title;
        Store = store;
        this.databaseReady = databaseReady;

        BackgroundColor = Color.FromArgb("#F4F7F7");
        Body = new VerticalStackLayout { Padding = new Thickness(18, 20), Spacing = 12 };
        Body.Children.Add(new Label
        {
            Text = title,
            FontAttributes = FontAttributes.Bold,
            FontSize = 26,
            TextColor = Color.FromArgb("#113237")
        });

        Form = new VerticalStackLayout { Spacing = 8 };
        Body.Children.Add(Form);
        status = new Label { TextColor = Color.FromArgb("#9C2727"), IsVisible = false };
        Body.Children.Add(status);
        Rows = new VerticalStackLayout { Spacing = 10 };
        Body.Children.Add(Rows);

        scroll = new ScrollView { Content = Body };
        Content = scroll;
    }

    protected ExamStore Store { get; }
    protected VerticalStackLayout Body { get; }
    protected VerticalStackLayout Form { get; }
    protected VerticalStackLayout Rows { get; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Обновляем список каждый раз при открытии вкладки.
        await RunAsync(LoadAsync);
    }

    protected abstract Task LoadAsync();

    protected async Task RunAsync(Func<Task> work)
    {
        // Пока выполняется одна операция, блокируем повторное нажатие.
        if (busy)
            return;

        busy = true;
        Body.IsEnabled = false;
        status.IsVisible = false;
        try
        {
            // Сначала ждём создания базы, затем выполняем действие.
            await databaseReady;
            await work();
        }
        catch (ValidationException error)
        {
            status.Text = error.Message;
            status.IsVisible = true;
        }
        catch (Exception error) when (error is DbUpdateException || error is Microsoft.Data.Sqlite.SqliteException)
        {
            status.Text = "Не удалось выполнить операцию с базой данных.";
            status.IsVisible = true;
        }
        finally
        {
            Body.IsEnabled = true;
            busy = false;
        }
    }

    protected void AddFormField(string name, View input)
    {
        Form.Children.Add(new Label { Text = name, TextColor = Color.FromArgb("#113237") });
        Form.Children.Add(input);
    }

    protected Button AddSaveButton(Func<Task> save, Action clear)
    {
        var buttons = new HorizontalStackLayout { Spacing = 10 };
        Button primary = MakeButton("Добавить", save, true);
        buttons.Children.Add(primary);
        buttons.Children.Add(MakeButton("Сбросить", () =>
        {
            clear();
            return Task.CompletedTask;
        }));
        Form.Children.Add(buttons);
        return primary;
    }

    protected void AddRow(string text, Action edit, Func<Task> delete)
    {
        var row = new VerticalStackLayout
        {
            Padding = 12,
            Spacing = 6,
            BackgroundColor = Colors.White
        };
        row.Children.Add(new Label { Text = text, TextColor = Color.FromArgb("#113237") });
        var actions = new HorizontalStackLayout { Spacing = 10 };
        actions.Children.Add(MakeButton("Изменить", async () =>
        {
            edit();
            // При редактировании прокручиваем страницу к форме.
            await scroll.ScrollToAsync(0, 0, true);
        }));
        actions.Children.Add(MakeButton("Удалить", async () =>
        {
            // Удаляем запись только после подтверждения.
            if (await DisplayAlert("Удалить запись?", text, "Удалить", "Отмена"))
                await delete();
        }));
        row.Children.Add(actions);
        Rows.Children.Add(row);
    }

    protected void ShowEmpty(string message)
    {
        Rows.Children.Add(new Label { Text = message, TextColor = Color.FromArgb("#425D62") });
    }

    protected static Entry MakeEntry(string placeholder, int length)
    {
        return new Entry
        {
            Placeholder = placeholder,
            PlaceholderColor = Color.FromArgb("#51696A"),
            MaxLength = length,
            TextColor = Color.FromArgb("#113237"),
            BackgroundColor = Colors.White
        };
    }

    private Button MakeButton(string text, Func<Task> action, bool primary = false)
    {
        var button = new Button
        {
            Text = text,
            TextColor = primary ? Colors.White : Color.FromArgb("#113237"),
            BackgroundColor = Color.FromArgb(primary ? "#17656B" : "#DAE9E9"),
            CornerRadius = 8
        };
        button.Clicked += async (_, _) => await RunAsync(action);
        return button;
    }
}
