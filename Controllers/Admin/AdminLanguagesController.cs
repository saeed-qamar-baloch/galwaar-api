using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Controllers;
using RekhtaBalochi.Data;
using RekhtaBalochi.DTOs.Admin;
using RekhtaBalochi.Helpers;
using RekhtaBalochi.Models.Entities;

namespace RekhtaBalochi.Controllers.Admin;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/languages")]
public class AdminLanguagesController : BaseApiController
{
    private readonly ApplicationDbContext _db;

    public AdminLanguagesController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var languages = await _db.Languages.OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync();
        return OkResponse(languages);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLanguageDto dto)
    {
        var language = new Language
        {
            Name = dto.Name,
            NativeName = dto.NativeName,
            Code = dto.Code.ToLower(),
            Script = dto.Script,
            IsRightToLeft = dto.IsRightToLeft,
            IsActive = dto.IsActive,
            SortOrder = dto.SortOrder
        };
        _db.Languages.Add(language);
        await _db.SaveChangesAsync();
        return OkResponse(language, "Language created.");
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateLanguageDto dto)
    {
        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();
        language.Name = dto.Name;
        language.NativeName = dto.NativeName;
        language.Code = dto.Code.ToLower();
        language.Script = dto.Script;
        language.IsRightToLeft = dto.IsRightToLeft;
        language.IsActive = dto.IsActive;
        language.SortOrder = dto.SortOrder;
        await _db.SaveChangesAsync();
        return OkResponse(language, "Language updated.");
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();
        language.IsActive = false;
        await _db.SaveChangesAsync();
        return OkResponse<object?>(null, "Language deleted.");
    }
}
