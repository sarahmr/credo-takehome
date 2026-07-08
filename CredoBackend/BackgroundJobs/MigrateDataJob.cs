using System.Collections.Concurrent;
using System.Text.Json;
using CredoBackend.Controllers;
using CredoBackend.Models;
using CredoBackend.Services;

namespace CredoBackend.BackgroundJobs;

public interface IMigrateDataJob
{
    Task<MigrationResult> ExecuteAsync();
}

public class MigrateDataJob(
    HttpClient httpClient,
    CredoDbContext dbContext,
    IPatientService patientService,
    IObservationService observationService, 
    ILogger<IMigrateDataJob> logger) : IMigrateDataJob
{
    public async Task<MigrationResult> ExecuteAsync()
    {
        return await GetPatientsAndObservationsAsync();
    }

    private async Task<MigrationResult> GetPatientsAndObservationsAsync()
    {
        var patientErrors = new List<string>();
        var mappedPatients = new List<Patient>();
        var allObservations = new ConcurrentBag<Observation>();
        var observationErrors = new ConcurrentBag<string>();
        var batchSize = 10;
        
        // intentional limit for this prototype
        var loopLimit = 5;
        var loopCounter = 0;
        
        var initialUrl = httpClient.BaseAddress + $"Patient?_count={batchSize}";
        var nextLink = "";
        while (loopCounter < loopLimit)
        {
            var currentUrl = loopCounter == 0 ? initialUrl : nextLink;
            logger.LogInformation("Fetching {batchSize} patients at {url}", batchSize, currentUrl);
            var patients = new List<Patient>();
            try
            {
                var response = await httpClient.GetAsync( currentUrl);
                if (!response.IsSuccessStatusCode)
                {
                    patientErrors.Add($"Non-successful HTTP {response.StatusCode} when fetching patients.");
                    logger.LogInformation("Error fetching patients at {url}", currentUrl);
                    
                    // in this prototype, will exit, but in a productionalized version I would
                    // retry (with limitations or exponential back off depending on failure reason)
                    // I'm exiting here because if the request was unsuccessful I don't have the link to the next page of results
                    break;
                }

                var json = await response.Content.ReadAsStringAsync();
                var deserializedPatientHttpResponse = JsonSerializer.Deserialize<PatientHttpResponse>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                foreach (var patientBundleEntry in deserializedPatientHttpResponse.Entry)
                {
                    try
                    {
                        patients.Add(patientService.MapToPatient(patientBundleEntry.Resource));
                    }
                    catch (Exception ex)
                    {
                        logger.LogInformation("Error mapping patient data for {patientBundleEntry.Resource.Id}", patientBundleEntry.Resource.Id);
                        patientErrors.Add($"Unexpected error when mapping patient {patientBundleEntry.Resource.Id}: {ex.Message}");
                    }
                }
                
                mappedPatients.AddRange(patients);

                nextLink = deserializedPatientHttpResponse.Link?.FirstOrDefault(link => link.Relation == "next")?.Url;
                logger.LogInformation("Successfully fetched and mapped {batchSize} patients at {url}", batchSize, currentUrl);
            }
            catch (Exception ex)
            {
                patientErrors.Add($"Unexpected error when fetching patients at {(currentUrl)}: {ex.Message}");

                // no patients were mapped this iteration, and nextLink was never updated,
                // so there's no next page to advance to - stop pagination rather than
                // retrying the same failed request up to loopLimit times
                break;
            }
            
            // to avoid server-side throttling and connection pool exhaustion,
            // limit the amount of concurrent calls with the MaxDegreeOfParallelism
            await Parallel.ForEachAsync(patients, new ParallelOptions { MaxDegreeOfParallelism = 5 },
                async (patient, ct) =>
                {
                    var observations = await GetObservationAsync(patient.Id);

                    if (observations.Error != null)
                    {
                        observationErrors.Add(observations.Error);
                        return;
                    }

                    foreach (var observation in observations.Observations)
                    {
                        allObservations.Add(observation);
                    }
                });
            
            var incomingPatientIds = mappedPatients.Select(p => p.Id).ToList();
            var existingPatientIds = dbContext.Patients
                .Where(p => incomingPatientIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToHashSet();
            var newPatients = mappedPatients.Where(p => !existingPatientIds.Contains(p.Id)).ToList();
            dbContext.Patients.AddRange(newPatients);

            var incomingObservationIds = allObservations.Select(o => o.Id).ToList();
            var existingObservationIds = dbContext.Observations
                .Where(o => incomingObservationIds.Contains(o.Id))
                .Select(o => o.Id)
                .ToHashSet();
            var newObservations = allObservations.Where(o => !existingObservationIds.Contains(o.Id)).ToList();
            dbContext.Observations.AddRange(newObservations);
            
            loopCounter++;
            if (nextLink == null)
            {
                // loop is over early
                break;
            }
        }

        await dbContext.SaveChangesAsync();

        var allErrors = new List<string>();
        allErrors.AddRange(patientErrors);
        allErrors.AddRange(observationErrors);
        return new MigrationResult(mappedPatients.Count, allObservations.Count, patientErrors.Count,
            observationErrors.Count, allErrors);
    }
    
    private async Task<ObservationFetchResult> GetObservationAsync(string patientId)
    {
        logger.LogInformation("Fetching observations for patient {patientId}", patientId);

        try
        {
            var response = await httpClient.GetAsync(httpClient.BaseAddress + $"Observation?patient={patientId}");

            if (!response.IsSuccessStatusCode)
            {
                logger.LogInformation($"Error fetching observations for patient {patientId} with HTTP {response.StatusCode} ");
                return new ObservationFetchResult(patientId, new List<Observation>(),
                    $"Non-successful HTTP {response.StatusCode} when fetching observations for patient {patientId}.");
            }

            var json = await response.Content.ReadAsStringAsync();
            var deserializedObservationHttpResponse =
                JsonSerializer.Deserialize<ObservationHttpResponse>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var mappedObservations = deserializedObservationHttpResponse?.Entry?.Select(bundleEntry =>
                observationService.MapToObservation(bundleEntry.Resource)).ToList() ?? new List<Observation>();
            
            logger.LogInformation("Successfully fetched and mapped observations for patient {patientId}", patientId);
            return new ObservationFetchResult(patientId, mappedObservations, null);
        }
        catch (Exception ex)
        {
            logger.LogInformation("Error while processing observations for patient {patientId}", patientId);
            return new ObservationFetchResult(patientId, new List<Observation>(),
                $"Unexpected error for patient {patientId}: {ex.Message}");
        }
    }
}

public record ObservationFetchResult(string PatientId, List<Observation> Observations, string? Error);