using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CreneauxController : ControllerBase
{
    private readonly AppDbContext db;

    public CreneauxController(AppDbContext db)
    {
        this.db = db;
    }

    
    [HttpGet]
    public async Task<ActionResult<List<CreneauDto>>> GetAll(
        [FromQuery] int? ressourceId,
        [FromQuery] bool disponiblesSeulement = false)
    {
        var maintenant = DateTime.UtcNow;

        IQueryable<Creneau> requete = db.Creneaux.AsNoTracking()
            .Where(c => c.Debut > maintenant);

        if (ressourceId is not null)
        {
            requete = requete.Where(c => c.RessourceId == ressourceId);
        }

        if (disponiblesSeulement)
        {
            requete = requete.Where(c => !c.Reservations.Any(r => r.Statut != StatutReservation.Annulee));
        }

        var creneaux = await requete
            .OrderBy(c => c.Debut)
            .Select(c => new CreneauDto
            {
                Id = c.Id,
                RessourceId = c.RessourceId,
                NomRessource = c.Ressource!.Nom,
                Debut = c.Debut,
                Fin = c.Fin,
                Disponible = !c.Reservations.Any(r => r.Statut != StatutReservation.Annulee)
            })
            .ToListAsync();

        foreach (var c in creneaux)
        {
            c.Debut = DateTime.SpecifyKind(c.Debut, DateTimeKind.Utc);
            c.Fin = DateTime.SpecifyKind(c.Fin, DateTimeKind.Utc);
        }

        return Ok(creneaux);
    }

    
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CreneauDto>> Create(SaisieCreneauDto dto)
    {
        if (dto.Debut.Kind != DateTimeKind.Utc || dto.Fin.Kind != DateTimeKind.Utc)
        {
            ModelState.AddModelError(nameof(dto.Debut), "Les dates doivent être en UTC (ex. 2026-12-28T10:00:00Z).");
            return ValidationProblem(ModelState);
        }

        if (dto.Fin <= dto.Debut)
        {
            ModelState.AddModelError(nameof(dto.Fin), "La date de fin doit être après la date de début.");
            return ValidationProblem(ModelState);
        }

        if (dto.Debut < DateTime.UtcNow)
        {
            ModelState.AddModelError(nameof(dto.Debut), "Impossible de publier un créneau dans le passé.");
            return ValidationProblem(ModelState);
        }

        var ressource = await db.Ressources.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == dto.RessourceId);

        if (ressource is null)
        {
            return Problem(
                title: "Ressource introuvable",
                detail: "Aucune ressource avec l'identifiant " + dto.RessourceId + ".",
                statusCode: StatusCodes.Status404NotFound);
        }

        
        var chevauche = await db.Creneaux.AnyAsync(c =>
            c.RessourceId == dto.RessourceId
            && dto.Debut < c.Fin
            && dto.Fin > c.Debut);

        if (chevauche)
        {
            return Problem(
                title: "Créneau en conflit",
                detail: "Un créneau existe déjà sur cette période pour cette ressource.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var creneau = new Creneau
        {
            RessourceId = dto.RessourceId,
            Debut = dto.Debut,
            Fin = dto.Fin
        };

        db.Creneaux.Add(creneau);
        await db.SaveChangesAsync();

        var resultat = new CreneauDto
        {
            Id = creneau.Id,
            RessourceId = creneau.RessourceId,
            NomRessource = ressource.Nom,
            Debut = DateTime.SpecifyKind(creneau.Debut, DateTimeKind.Utc),
            Fin = DateTime.SpecifyKind(creneau.Fin, DateTimeKind.Utc),
            Disponible = true
        };

        return Created("/api/creneaux/" + creneau.Id, resultat);
    }


    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var creneau = await db.Creneaux.FindAsync(id);
        if (creneau is null)
            return NotFound();

        var estReserve = await db.Reservations.AnyAsync(r =>
            r.CreneauId == id && r.Statut != StatutReservation.Annulee);

        if (estReserve)
        {
            return Problem(
                title: "Créneau réservé",
                detail: "Annule d'abord la réservation avant de supprimer ce créneau.",
                statusCode: StatusCodes.Status409Conflict);
        }

        db.Creneaux.Remove(creneau);
        await db.SaveChangesAsync();
        return NoContent();
    }
}