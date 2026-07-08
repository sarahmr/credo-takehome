using Microsoft.EntityFrameworkCore;

namespace CredoBackend.Models;

public class CredoDbContext(DbContextOptions<CredoDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients { get; set; }
    public DbSet<Observation> Observations { get; set; }
}