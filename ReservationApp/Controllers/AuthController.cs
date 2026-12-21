using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReservationApp.Data;
using ReservationApp.Dtos;
using ReservationApp.Services;

namespace ReservationApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly TokenService _tokenService;
    private readonly AppDbContext _db;

    public AuthController(UserManager<IdentityUser> userManager, TokenService tokenService, AppDbContext db)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _db = db;
    }

    [HttpPost("inscription")]
    public async Task<ActionResult<AuthReponseDto>> Inscription(InscriptionDto dto)
    {
        var role = "Client";
        var cleAdmin = dto.CleAdmin?.Trim();
        var veutEtreAdmin = !string.IsNullOrEmpty(cleAdmin);

        
        if (veutEtreAdmin)
        {
            var cleValide = await UtiliserCleAsync(cleAdmin!);
            if (!cleValide)
            {
                return Problem(
                    title: "Clé administrateur invalide",
                    detail: "Cette clé est invalide, expirée ou déjà utilisée.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
            role = "Admin";
        }

        var utilisateur = new IdentityUser { UserName = dto.Email, Email = dto.Email };
        var resultat = await _userManager.CreateAsync(utilisateur, dto.Password);

        if (!resultat.Succeeded)
        {
            
            if (veutEtreAdmin)
            {
                await LibererCleAsync(cleAdmin!);
            }

            foreach (var erreur in resultat.Errors)
            {
                ModelState.AddModelError(erreur.Code, erreur.Description);
            }
            return ValidationProblem(ModelState);
        }

        await _userManager.AddToRoleAsync(utilisateur, role);

        var roles = await _userManager.GetRolesAsync(utilisateur);
        return Ok(_tokenService.CreerToken(utilisateur, roles));
    }

    [HttpPost("connexion")]
    public async Task<ActionResult<AuthReponseDto>> Connexion(ConnexionDto dto)
    {
        var utilisateur = await _userManager.FindByEmailAsync(dto.Email);

        var motDePasseValide = false;
        if (utilisateur is not null)
        {
            motDePasseValide = await _userManager.CheckPasswordAsync(utilisateur, dto.Password);
        }

        
        if (utilisateur is null || !motDePasseValide)
        {
            return Problem(
                title: "Identifiants invalides",
                detail: "Email ou mot de passe incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var roles = await _userManager.GetRolesAsync(utilisateur);
        return Ok(_tokenService.CreerToken(utilisateur, roles));
    }

    
    private async Task<bool> UtiliserCleAsync(string cle)
    {
        var hash = CodesInvitation.Hasher(cle);
        var maintenant = DateTime.UtcNow;

        var lignes = await _db.Invitations
            .Where(i => i.CodeHash == hash && i.UtiliseLe == null && i.ExpireLe > maintenant)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.UtiliseLe, (DateTime?)maintenant));

        return lignes == 1;
    }

    private async Task LibererCleAsync(string cle)
    {
        var hash = CodesInvitation.Hasher(cle);

        await _db.Invitations
            .Where(i => i.CodeHash == hash)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.UtiliseLe, (DateTime?)null));
    }
}