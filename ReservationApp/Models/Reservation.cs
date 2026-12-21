namespace ReservationApp.Models;

public class Reservation
{
    public int Id { get; set; }

    public int CreneauId { get; set; }
    public Creneau? Creneau { get; set; }

    public string? UtilisateurId { get; set; }
    public string NomClient { get; set; } = string.Empty;
    public string EmailClient { get; set; } = string.Empty;

    public StatutReservation Statut { get; set; } = StatutReservation.Confirmee;
}