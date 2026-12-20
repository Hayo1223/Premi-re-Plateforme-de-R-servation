using Microsoft.AspNetCore.Authorization;
using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RessourcesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RessourceDto>>> GetAll()
    {
        var ressources = await db.Ressources.AsNoTracking()
            .OrderBy(r => r.Nom)
            .ToListAsync();

        return Ok(ressources.Select(ToDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RessourceDto>> GetById(int id)
    {
        var ressource = await db.Ressources.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (ressource is null)
            return NotFound();

        return Ok(ToDto(ressource));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RessourceDto>> Create(SaisieRessourceDto dto)
    {
        var ressource = new Ressource
        {
            Nom = dto.Nom.Trim(),
            Description = dto.Description?.Trim(),
            Capacite = dto.Capacite
        };

        db.Ressources.Add(ressource);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ressource.Id }, ToDto(ressource));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaisieRessourceDto dto)
    {
        var ressource = await db.Ressources.FindAsync(id);
        if (ressource is null)
            return NotFound();

        ressource.Nom = dto.Nom.Trim();
        ressource.Description = dto.Description?.Trim();
        ressource.Capacite = dto.Capacite;

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ressource = await db.Ressources.FindAsync(id);
        if (ressource is null)
            return NotFound();

        db.Ressources.Remove(ressource);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:int}/disponibilite")]
    public async Task<ActionResult<bool>> Disponibilite(
        int id,
        [FromQuery] DateTimeOffset debut,
        [FromQuery] DateTimeOffset fin)
    {
        if (fin <= debut)
        {
            ModelState.AddModelError(nameof(fin), "La date de fin doit être après la date de début.");
            return ValidationProblem(ModelState);
        }

        var ressourceExiste = await db.Ressources.AnyAsync(r => r.Id == id);
        if (!ressourceExiste)
            return NotFound();

        var debutUtc = debut.UtcDateTime;
        var finUtc = fin.UtcDateTime;

        var chevauche = await db.Reservations.AnyAsync(r =>
            r.RessourceId == id
            && r.Statut != StatutReservation.Annulee
            && debutUtc < r.Fin
            && finUtc > r.Debut);

        return Ok(!chevauche);
    }

    private static RessourceDto ToDto(Ressource r)
{
    return new RessourceDto
    {
        Id = r.Id,
        Nom = r.Nom,
        Description = r.Description,
        Capacite = r.Capacite
    };
}

}