namespace ReservationApp.Dtos;

public class AuthReponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpireLe { get; set; }
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new List<string>();
}