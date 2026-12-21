using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Models;

namespace ReservationApp.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly AppDbContext db;

    public ReservationsController(AppDbContext db)
    {
        this.db = db;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<ReservationDto>>> GetAll([FromQuery] int? ressourceId)
    {
        var requete = db.Reservations.AsNoTracking();

        if (ressourceId is not null)
        {
            requete = requete.Where(r => r.RessourceId == ressourceId);
        }

        var reservations = await requete.OrderBy(r => r.Debut).ToListAsync();
        return Ok(reservations.Select(r => ToDto(r)).ToList());
    }

    [HttpGet("mes-reservations")]
    [Authorize(Roles = "Client")]
    public async Task<ActionResult<List<ReservationDto>>> MesReservations()
    {
        var utilisateurId = IdUtilisateurConnecte();

        var reservations = await db.Reservations.AsNoTracking()
            .Where(r => r.UtilisateurId == utilisateurId)
            .OrderBy(r => r.Debut)
            .ToListAsync();

        return Ok(reservations.Select(r => ToDto(r)).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReservationDto>> GetById(int id)
    {
        var reservation = await db.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
            return NotFound();

        if (!PeutAcceder(reservation))
            return Forbid();

        return Ok(ToDto(reservation));
    }

    [HttpPost]
    [Authorize(Roles = "Client")]
    public async Task<ActionResult<ReservationDto>> Create(CreerReservationDto dto)
    {
        if (dto.Debut.Kind != DateTimeKind.Utc || dto.Fin.Kind != DateTimeKind.Utc)
        {
            ModelState.AddModelError(nameof(dto.Debut), "Les dates doivent être en UTC (ex. 2026-12-20T10:00:00Z).");
            return ValidationProblem(ModelState);
        }

        if (dto.Fin <= dto.Debut)
        {
            ModelState.AddModelError(nameof(dto.Fin), "La date de fin doit être après la date de début.");
            return ValidationProblem(ModelState);
        }

        if (dto.Debut < DateTime.UtcNow)
        {
            ModelState.AddModelError(nameof(dto.Debut), "Impossible de réserver dans le passé.");
            return ValidationProblem(ModelState);
        }

        var ressourceExiste = await db.Ressources.AnyAsync(r => r.Id == dto.RessourceId);
        if (!ressourceExiste)
        {
            return Problem(
                title: "Ressource introuvable",
                detail: "Aucune ressource avec l'identifiant " + dto.RessourceId + ".",
                statusCode: StatusCodes.Status404NotFound);
        }

        var chevauche = await db.Reservations.AnyAsync(r =>
            r.RessourceId == dto.RessourceId
            && r.Statut != StatutReservation.Annulee
            && dto.Debut < r.Fin
            && dto.Fin > r.Debut);

        if (chevauche)
        {
            return Problem(
                title: "Créneau indisponible",
                detail: "Ce créneau est déjà réservé pour cette ressource.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var reservation = new Reservation
        {
            RessourceId = dto.RessourceId,
            UtilisateurId = IdUtilisateurConnecte(),
            NomClient = dto.NomClient.Trim(),
            EmailClient = dto.EmailClient.Trim(),
            Debut = dto.Debut,
            Fin = dto.Fin,
            Statut = StatutReservation.Confirmee
        };

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, ToDto(reservation));
    }

    [HttpPost("{id:int}/annuler")]
    public async Task<IActionResult> Annuler(int id)
    {
        var reservation = await db.Reservations.FindAsync(id);
        if (reservation is null)
            return NotFound();

        if (!PeutAcceder(reservation))
            return Forbid();

        reservation.Statut = StatutReservation.Annulee;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private string? IdUtilisateurConnecte()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private bool PeutAcceder(Reservation reservation)
    {
        return User.IsInRole("Admin") || reservation.UtilisateurId == IdUtilisateurConnecte();
    }

    private static ReservationDto ToDto(Reservation r)
    {
        return new ReservationDto
        {
            Id = r.Id,
            RessourceId = r.RessourceId,
            NomClient = r.NomClient,
            EmailClient = r.EmailClient,
            // SQLite ne mémorise pas le fuseau : on précise que ces dates sont en UTC
            Debut = DateTime.SpecifyKind(r.Debut, DateTimeKind.Utc),
            Fin = DateTime.SpecifyKind(r.Fin, DateTimeKind.Utc),
            Statut = r.Statut.ToString()
        };
    }
}