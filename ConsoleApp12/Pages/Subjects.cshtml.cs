using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using ExamData;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ConsoleApp12.Pages;

public class SubjectsModel : PageModel
{
    private readonly ExamStore store;

    public SubjectsModel(ExamStore store)
    {
        this.store = store;
    }

    [BindProperty]
    public Subject Input { get; set; } = new();
    public List<Subject> Rows { get; private set; } = new();

    [TempData]
    public string? Notice { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        Rows = await store.GetSubjectsAsync();
        // Без номера открывается форма добавления предмета.
        if (!id.HasValue)
            return Page();

        Subject? row = Rows.FirstOrDefault(item => item.Id == id.Value);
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
                await store.SaveSubjectAsync(Input);
                Notice = "Запись сохранена.";
                return RedirectToPage();
            }
            // В форме появится сообщение, если предмет с таким названием уже есть.
            catch (ValidationException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }

        Rows = await store.GetSubjectsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        try
        {
            await store.DeleteSubjectAsync(id);
            Notice = "Запись удалена.";
            return RedirectToPage();
        }
        catch (ValidationException error)
        {
            ModelState.Clear();
            ModelState.AddModelError("", error.Message);
            Rows = await store.GetSubjectsAsync();
            return Page();
        }
    }
}
