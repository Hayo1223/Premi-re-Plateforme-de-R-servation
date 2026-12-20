using Microsoft.AspNetCore.Mvc.Testing;

namespace ReservationApp.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _fichierBase;

    public ApiFactory()
    {
        
        _fichierBase = Path.Combine(Path.GetTempPath(), "reservation-test-" + Guid.NewGuid() + ".db");

        
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "Data Source=" + _fichierBase + ";Pooling=False");
        Environment.SetEnvironmentVariable("Jwt__Key", "cle-de-test-tres-longue-au-moins-32-caracteres!!");
        Environment.SetEnvironmentVariable("Admin__Email", "admin@test.com");
        Environment.SetEnvironmentVariable("Admin__Password", "Admin#12345");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_fichierBase); } catch (IOException) { }
    }
}