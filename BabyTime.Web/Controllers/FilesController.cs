using BabyTime.Data;
using BabyTime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Controllers;

[Authorize]
public sealed class FilesController(ApplicationDbContext db, FileStorage storage) : Controller
{
    [HttpGet("/bestanden/downloaden/{id:int}")]
    [HttpGet("/files/download/{id:int}")]
    public async Task<IActionResult> Download(int id)
    {
        var file = await db.UploadedFiles.AsNoTracking().FirstOrDefaultAsync(file => file.Id == id);
        if (file is null)
        {
            return NotFound();
        }

        var physicalPath = storage.PhysicalPath(file.Path);
        if (physicalPath is null || !System.IO.File.Exists(physicalPath))
        {
            return NotFound();
        }

        return PhysicalFile(physicalPath, file.ContentType, file.OriginalFileName);
    }
}
