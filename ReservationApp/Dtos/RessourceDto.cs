namespace ReservationApp.Dtos;

public class RessourceDto
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacite { get; set; }
}