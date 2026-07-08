using CredoBackend.BackgroundJobs;
using Microsoft.AspNetCore.Mvc;

namespace CredoBackend.Controllers;

[ApiController]
[Route("[controller]")]
public class MigrationController(IMigrateDataJob migrateDataJob) : ControllerBase
{

    [HttpPost]
    public async Task<IActionResult> MigratePatientAndObservationData()
    {
        var results = await migrateDataJob.ExecuteAsync();
        var errorString = "";
        if (results.Errors != null)
        {
            errorString = string.Join(", ", results.Errors);
        }
        
        var resultString =
            $"Migration successfully synced {results.SuccessfulPatients} patient records and {results.SuccessfulObservations} observation records. " +
            $"{results.FailedPatients} patient records and {results.FailedObservations} observation records failed. Here are the errors: {errorString}";
        return Ok(resultString);
    }
}

public record MigrationResult(int SuccessfulPatients, int SuccessfulObservations, int FailedPatients, int FailedObservations, List<string>? Errors);
