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
    public async Task<ActionResult<List<ReservationDto>>> GetAll()
    {
        var reservations = await db.Reservations.AsNoTracking()
            .Include(r => r.Creneau).ThenInclude(c => c!.Ressource)
            .OrderBy(r => r.Creneau!.Debut)
            .ToListAsync();

        return Ok(reservations.Select(r => ToDto(r)).ToList());
    }

    
    [HttpGet("mes-reservations")]
    [Authorize(Roles = "Client")]
    public async Task<ActionResult<List<ReservationDto>>> MesReservations()
    {
        var utilisateurId = IdUtilisateurConnecte();

        var reservations = await db.Reservations.AsNoTracking()
            .Include(r => r.Creneau).ThenInclude(c => c!.Ressource)
            .Where(r => r.UtilisateurId == utilisateurId)
            .OrderBy(r => r.Creneau!.Debut)
            .ToListAsync();

        return Ok(reservations.Select(r => ToDto(r)).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReservationDto>> GetById(int id)
    {
        var reservation = await db.Reservations.AsNoTracking()
            .Include(r => r.Creneau).ThenInclude(c => c!.Ressource)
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
        var creneau = await db.Creneaux
            .Include(c => c.Ressource)
            .FirstOrDefaultAsync(c => c.Id == dto.CreneauId);

        if (creneau is null)
        {
            return Problem(
                title: "Créneau introuvable",
                detail: "Aucun créneau avec l'identifiant " + dto.CreneauId + ".",
                statusCode: StatusCodes.Status404NotFound);
        }

        if (creneau.Debut < DateTime.UtcNow)
        {
            return Problem(
                title: "Créneau indisponible",
                detail: "Ce créneau a déjà commencé.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var dejaReserve = await db.Reservations.AnyAsync(r =>
            r.CreneauId == creneau.Id && r.Statut != StatutReservation.Annulee);

        if (dejaReserve)
        {
            return Problem(
                title: "Créneau indisponible",
                detail: "Ce créneau est déjà réservé.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var reservation = new Reservation
        {
            CreneauId = creneau.Id,
            Creneau = creneau,
            UtilisateurId = IdUtilisateurConnecte(),
            NomClient = dto.NomClient.Trim(),
            EmailClient = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            Statut = StatutReservation.Confirmee
        };

        db.Reservations.Add(reservation);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            
            return Problem(
                title: "Créneau indisponible",
                detail: "Ce créneau vient d'être réservé par quelqu'un d'autre.",
                statusCode: StatusCodes.Status409Conflict);
        }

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
            CreneauId = r.CreneauId,
            RessourceId = r.Creneau!.RessourceId,
            NomRessource = r.Creneau.Ressource!.Nom,
            NomClient = r.NomClient,
            EmailClient = r.EmailClient,
            Debut = DateTime.SpecifyKind(r.Creneau.Debut, DateTimeKind.Utc),
            Fin = DateTime.SpecifyKind(r.Creneau.Fin, DateTimeKind.Utc),
            Statut = r.Statut.ToString()
        };
    }
}