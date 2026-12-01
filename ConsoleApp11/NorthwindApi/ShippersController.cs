using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace NorthwindApi;

// Атрибут ApiController проверяет входную модель перед вызовом метода.
[ApiController]
[Route("api/shippers")]
public class ShippersController : ControllerBase
{
    private readonly NorthwindContext db;

    public ShippersController(NorthwindContext db)
    {
        this.db = db;
    }

    [HttpGet]
    public async Task<List<Shipper>> GetAll(CancellationToken stop)
    {
        // Список только читается, поэтому отключаем отслеживание изменений.
        return await db.Shippers.AsNoTracking().OrderBy(shipper => shipper.Id).ToListAsync(stop);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Shipper>> Get(short id, CancellationToken stop)
    {
        Shipper? shipper = await db.Shippers.FindAsync(new object[] { id }, stop);
        if (shipper == null)
            return NotFound();

        return shipper;
    }

    [HttpPost]
    public async Task<ActionResult<Shipper>> Create(ShipperInput input, CancellationToken stop)
    {
        var shipper = new Shipper();
        CopyInput(input, shipper);
        db.Shippers.Add(shipper);
        await db.SaveChangesAsync(stop);
        // Ответ 201 содержит созданную запись и адрес для её получения.
        return CreatedAtAction(nameof(Get), new { id = shipper.Id }, shipper);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(short id, ShipperInput input, CancellationToken stop)
    {
        Shipper? shipper = await db.Shippers.FindAsync(new object[] { id }, stop);
        if (shipper == null)
            return NotFound();

        CopyInput(input, shipper);
        await db.SaveChangesAsync(stop);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(short id, CancellationToken stop)
    {
        Shipper? shipper = await db.Shippers.FindAsync(new object[] { id }, stop);
        if (shipper == null)
            return NotFound();

        db.Shippers.Remove(shipper);
        try
        {
            await db.SaveChangesAsync(stop);
        }
        // Если на перевозчика ссылаются другие записи, возвращаем 409.
        catch (DbUpdateException error) when (
            error.InnerException is PostgresException postgres && postgres.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return Conflict("Этого перевозчика используют заказы Northwind.");
        }

        return NoContent();
    }

    private static void CopyInput(ShipperInput input, Shipper shipper)
    {
        shipper.CompanyName = input.CompanyName.Trim();
        shipper.Phone = input.Phone?.Trim();
    }
}

public class ShipperInput
{
    [Required, StringLength(40)]
    public string CompanyName { get; set; } = "";

    [StringLength(24)]
    public string? Phone { get; set; }
}
