using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RessourcesController : ControllerBase
{
    private readonly AppDbContext db;

    public RessourcesController(AppDbContext db)
    {
        this.db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<RessourceDto>>> GetAll()
    {
        var ressources = await db.Ressources.AsNoTracking().OrderBy(r => r.Nom).ToListAsync();
        return Ok(ressources.Select(r => ToDto(r)).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RessourceDto>> GetById(int id)
    {
        var ressource = await db.Ressources.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (ressource is null)
            return NotFound();

        return Ok(ToDto(ressource));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RessourceDto>> Create(SaisieRessourceDto dto)
    {
        var nom = dto.Nom.Trim();

        var nomExiste = await db.Ressources.AnyAsync(r => r.Nom == nom);
        if (nomExiste)
        {
            return Problem(
                title: "Nom déjà utilisé",
                detail: "Une ressource porte déjà ce nom.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var ressource = new Ressource
        {
            Nom = nom,
            Description = dto.Description,
            Capacite = dto.Capacite
        };

        db.Ressources.Add(ressource);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ressource.Id }, ToDto(ressource));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, SaisieRessourceDto dto)
    {
        var ressource = await db.Ressources.FindAsync(id);
        if (ressource is null)
            return NotFound();

        var nom = dto.Nom.Trim();

        var nomPris = await db.Ressources.AnyAsync(r => r.Nom == nom && r.Id != id);
        if (nomPris)
        {
            return Problem(
                title: "Nom déjà utilisé",
                detail: "Une autre ressource porte déjà ce nom.",
                statusCode: StatusCodes.Status409Conflict);
        }

        ressource.Nom = nom;
        ressource.Description = dto.Description;
        ressource.Capacite = dto.Capacite;

        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var ressource = await db.Ressources.FindAsync(id);
        if (ressource is null)
            return NotFound();

        
        var aDesReservations = await db.Reservations.AnyAsync(r =>
            r.Creneau!.RessourceId == id && r.Statut != StatutReservation.Annulee);

        if (aDesReservations)
        {
            return Problem(
                title: "Ressource réservée",
                detail: "Annule d'abord les réservations de cette ressource.",
                statusCode: StatusCodes.Status409Conflict);
        }

        db.Ressources.Remove(ressource);
        await db.SaveChangesAsync();
        return NoContent();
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