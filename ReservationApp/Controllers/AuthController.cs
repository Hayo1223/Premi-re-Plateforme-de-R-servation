using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ReservationApp.Dtos;
using ReservationApp.Services;

namespace ReservationApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly TokenService _tokenService;

    public AuthController(UserManager<IdentityUser> userManager, TokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    [HttpPost("inscription")]
    public async Task<ActionResult<AuthReponseDto>> Inscription(InscriptionDto dto)
    {
        var utilisateur = new IdentityUser { UserName = dto.Email, Email = dto.Email };

        var resultat = await _userManager.CreateAsync(utilisateur, dto.Password);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors)
            {
                ModelState.AddModelError(erreur.Code, erreur.Description);
            }
            return ValidationProblem(ModelState);
        }

        await _userManager.AddToRoleAsync(utilisateur, "Client");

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
}