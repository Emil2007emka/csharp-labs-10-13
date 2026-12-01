using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ExamData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ConsoleApp12.Pages;

public class ResultsModel : PageModel
{
    private readonly ExamStore store;

    public ResultsModel(ExamStore store)
    {
        this.store = store;
    }

    [BindProperty]
    public ExamResult Input { get; set; } = new();
    public List<ExamResult> Rows { get; private set; } = new();
    public List<SelectListItem> Students { get; private set; } = new();
    public List<SelectListItem> Subjects { get; private set; } = new();

    // Сообщение о сохранении или удалении читается после перенаправления.
    [TempData]
    public string? Notice { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        await LoadAsync();
        if (!id.HasValue)
            return Page();

        // Если в адресе есть номер, загружаем запись в форму редактирования.
        ExamResult? row = Rows.FirstOrDefault(item => item.Id == id.Value);
        if (row == null)
            return NotFound();

        Input = row;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (ModelState.IsValid)
        {
            try
            {
                await store.SaveResultAsync(Input);
                Notice = "Результат сохранён.";
                return RedirectToPage();
            }
            catch (ValidationException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }

        // При ошибке возвращаем форму с введёнными данными и заново загружаем списки.
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        try
        {
            await store.DeleteResultAsync(id);
            Notice = "Результат удалён.";
            return RedirectToPage();
        }
        catch (ValidationException error)
        {
            ModelState.Clear();
            ModelState.AddModelError("", error.Message);
            await LoadAsync();
            return Page();
        }
    }

    private async Task LoadAsync()
    {
        Rows = await store.GetResultsAsync();
        // В раскрывающихся списках показываем имена, а в форму передаём номера.
        Students = (await store.GetStudentsAsync())
            .Select(student => new SelectListItem(student.FullName, student.Id.ToString()))
            .ToList();
        Subjects = (await store.GetSubjectsAsync())
            .Select(subject => new SelectListItem(subject.Name, subject.Id.ToString()))
            .ToList();
    }
}
