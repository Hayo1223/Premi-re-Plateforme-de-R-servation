namespace ReservationApp.Models;

public class InvitationAdmin
{
    public int Id { get; set; }

    
    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreeLe { get; set; }
    public DateTime ExpireLe { get; set; }
    public DateTime? UtiliseLe { get; set; }

    public string? CreeParUtilisateurId { get; set; }
}