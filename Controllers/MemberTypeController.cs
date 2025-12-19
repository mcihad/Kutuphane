using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;

namespace Kutuphane.Controllers;

[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
public class MemberTypeController : Controller
{
    private readonly ApplicationDbContext _context;

    public MemberTypeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var types = await _context.MemberTypes
            .Include(m => m.Members)
            .OrderBy(m => m.Name)
            .ToListAsync();
        return View(types);
    }

    public IActionResult Create()
    {
        return View(new MemberType());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MemberType model)
    {
        if (!ModelState.IsValid) return View(model);

        if (await _context.MemberTypes.AnyAsync(m => m.Name == model.Name))
        {
            ModelState.AddModelError("Name", "Bu üyelik türü zaten mevcut.");
            return View(model);
        }

        _context.MemberTypes.Add(model);
        await _context.SaveChangesAsync();
        
        TempData["SuccessMessage"] = "Üyelik türü eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var type = await _context.MemberTypes.FindAsync(id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MemberType model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return View(model);

        if (await _context.MemberTypes.AnyAsync(m => m.Name == model.Name && m.Id != id))
        {
            ModelState.AddModelError("Name", "Bu üyelik türü zaten mevcut.");
            return View(model);
        }

        var type = await _context.MemberTypes.FindAsync(id);
        if (type == null) return NotFound();

        type.Name = model.Name;
        type.Description = model.Description;
        type.MaxBookLimit = model.MaxBookLimit;
        type.LoanPeriodDays = model.LoanPeriodDays;
        type.DailyFineAmount = model.DailyFineAmount;
        type.IsActive = model.IsActive;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Üyelik türü güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await _context.MemberTypes.Include(t => t.Members).FirstOrDefaultAsync(t => t.Id == id);
        if (type == null) return NotFound();

        if (type.Members.Any())
        {
            TempData["ErrorMessage"] = "Bu türe bağlı üyeler var, silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.MemberTypes.Remove(type);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Üyelik türü silindi.";
        return RedirectToAction(nameof(Index));
    }
}
