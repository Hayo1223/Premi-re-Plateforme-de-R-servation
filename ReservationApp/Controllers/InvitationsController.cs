using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Models;
using ReservationApp.Services;

namespace ReservationApp.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public class InvitationsController : ControllerBase
{
    private readonly AppDbContext db;

    public InvitationsController(AppDbContext db)
    {
        this.db = db;
    }

    
    [HttpPost]
    public async Task<ActionResult<InvitationDto>> Creer()
    {
        var code = CodesInvitation.Generer();
        var maintenant = DateTime.UtcNow;

        var invitation = new InvitationAdmin
        {
            CodeHash = CodesInvitation.Hasher(code),
            CreeLe = maintenant,
            ExpireLe = maintenant.AddHours(48),
            CreeParUtilisateurId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        };

        db.Invitations.Add(invitation);
        await db.SaveChangesAsync();

        return Ok(new InvitationDto
        {
            Code = code,
            ExpireLe = DateTime.SpecifyKind(invitation.ExpireLe, DateTimeKind.Utc)
        });
    }
}