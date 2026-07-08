using CredoBackend.BackgroundJobs;
using CredoBackend.Models;

namespace CredoBackend.Services;

public interface IObservationService
{
    Observation MapToObservation(ObservationResource httpResponseObservation);
    Task<List<Observation>> GetObservationsForPatient(string patientId);
}

public class ObservationService(CredoDbContext dbContext) : IObservationService
{
    public Observation MapToObservation(ObservationResource httpResponseObservation)
    {
        var coding = httpResponseObservation.Code?.Coding?.FirstOrDefault();

        return new Observation
        {
            Id = httpResponseObservation.Id,
            Status = httpResponseObservation.Status,
            Code = coding?.Code,
            CodeDescription = coding?.Display ?? httpResponseObservation.Code?.Text,
            EffectiveDateTime = httpResponseObservation.EffectiveDateTime != null ? Convert.ToDateTime(httpResponseObservation.EffectiveDateTime) : null,
            PatientId = httpResponseObservation.Subject?.Reference?.Split('/').LastOrDefault()
        };
    }

    public async Task<List<Observation>> GetObservationsForPatient(string patientId)
    {
        var observations = dbContext.Observations.Where(observation => observation.PatientId == patientId).ToList();
        return observations;
    }
}
