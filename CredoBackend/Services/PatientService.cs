using CredoBackend.BackgroundJobs;
using CredoBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace CredoBackend.Services;

public interface IPatientService
{
    Patient MapToPatient(PatientResource httpResponsePatient);
    Task<List<Patient>> GetAllPatients();
    Task<Patient?> GetPatientById(string patientId);
}

public class PatientService(CredoDbContext dbContext) : IPatientService
{
    public Patient MapToPatient(PatientResource httpResponsePatient)
    {
        var phoneNumber = httpResponsePatient.Telecom?.Where(telecom => telecom.System == "phone").FirstOrDefault();
        var email = httpResponsePatient.Telecom?.Where(telecom => telecom.System == "email").FirstOrDefault();
        var address = httpResponsePatient.Address?.FirstOrDefault();
        var addressParts = new[]
        {
            address?.Line != null ? string.Join(" ", address.Line) : null,
            address?.City,
            address?.State,
            address?.PostalCode,
            address?.Country
        }.Where(part => !string.IsNullOrWhiteSpace(part));
        var formattedAddress = string.Join(", ", addressParts);

        return new Patient
        {
            Id = httpResponsePatient.Id,
            FirstName = httpResponsePatient.Name?.FirstOrDefault()?.Given?.FirstOrDefault(),
            LastName = httpResponsePatient.Name?.FirstOrDefault()?.Family,
            Gender = httpResponsePatient.Gender,
            DateOfBirth = httpResponsePatient.BirthDate != null ? Convert.ToDateTime(httpResponsePatient.BirthDate) : null,
            Address = string.IsNullOrWhiteSpace(formattedAddress) ? null : formattedAddress,
            PhoneNumber = phoneNumber?.Value,
            Email = email?.Value
        };
    }

    public async Task<List<Patient>> GetAllPatients()
    {
        var patients = await dbContext.Patients.Include(patient => patient.Observations).ToListAsync();
        
        return patients;
    }

    public async Task<Patient?> GetPatientById(string patientId)
    {
        return await dbContext.Patients.FindAsync(patientId);
    }
}