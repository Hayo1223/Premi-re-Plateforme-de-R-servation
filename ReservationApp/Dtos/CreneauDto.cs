namespace ReservationApp.Dtos;

public class CreneauDto
{
    public int Id { get; set; }
    public int RessourceId { get; set; }
    public string NomRessource { get; set; } = string.Empty;
    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
    public bool Disponible { get; set; }
}