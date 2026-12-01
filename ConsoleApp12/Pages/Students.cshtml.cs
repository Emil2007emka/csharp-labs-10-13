using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ExamData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ConsoleApp12.Pages;

public class StudentsModel : PageModel
{
    private readonly ExamStore store;

    public StudentsModel(ExamStore store)
    {
        this.store = store;
    }

    // Razor Pages заполняет Input значениями из отправленной формы.
    [BindProperty]
    public Student Input { get; set; } = new();
    public List<Student> Rows { get; private set; } = new();

    [TempData]
    public string? Notice { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        Rows = await store.GetStudentsAsync();
        if (!id.HasValue)
            return Page();

        Student? row = Rows.FirstOrDefault(item => item.Id == id.Value);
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
                await store.SaveStudentAsync(Input);
                Notice = "Запись сохранена.";
                // После POST открываем страницу через GET, чтобы обновление не повторяло запись.
                return RedirectToPage();
            }
            catch (ValidationException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }

        Rows = await store.GetStudentsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        try
        {
            await store.DeleteStudentAsync(id);
            Notice = "Запись удалена.";
            return RedirectToPage();
        }
        catch (ValidationException error)
        {
            // Показываем причину отказа, например наличие результатов у участника.
            ModelState.Clear();
            ModelState.AddModelError("", error.Message);
            Rows = await store.GetStudentsAsync();
            return Page();
        }
    }
}
