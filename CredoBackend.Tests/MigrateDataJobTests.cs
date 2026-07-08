using System.Net;
using System.Text.Json;
using CredoBackend.BackgroundJobs;
using CredoBackend.Models;
using CredoBackend.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CredoBackend.Tests;

public class MigrateDataJobTests
{
    private static CredoDbContext NewDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<CredoDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new CredoDbContext(options);
    }

    private static string PatientBundleJson(IEnumerable<PatientResource> patients, string? nextUrl = null)
    {
        var bundle = new PatientHttpResponse
        {
            Entry = patients.Select(p => new PatientBundleEntry { Resource = p }).ToList(),
            Link = nextUrl == null
                ? []
                : [new PatientBundleLink { Relation = "next", Url = nextUrl }]
        };
        return JsonSerializer.Serialize(bundle);
    }

    private static string ObservationBundleJson(IEnumerable<ObservationResource> observations)
    {
        var bundle = new ObservationHttpResponse
        {
            Entry = observations.Select(o => new ObservationBundleEntry { Resource = o }).ToList()
        };
        return JsonSerializer.Serialize(bundle);
    }

    private static PatientResource CreatePatient(string id) => new()
    {
        Id = id,
        Name = [new PatientHumanName { Given = ["Test"], Family = $"Patient{id}" }]
    };

    private static ObservationResource CreateObservation(string id, string patientId) => new()
    {
        Id = id,
        Status = "final",
        Subject = new ObservationReference { Reference = $"Patient/{patientId}" }
    };

    private static MigrateDataJob BuildJob(
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        CredoDbContext dbContext)
    {
        var httpClient = new HttpClient(new FakeHttpMessageHandler(responder))
        {
            BaseAddress = new Uri("http://fake-fhir/")
        };
        return new MigrateDataJob(
            httpClient,
            dbContext,
            new PatientService(dbContext),
            new ObservationService(dbContext),
            NullLogger<IMigrateDataJob>.Instance);
    }

    [Fact]
    public async Task ExecuteAsync_WithSinglePageAndNoNextLink_SavesPatientsAndObservationsAndStops()
    {
        using var dbContext = NewDbContext(nameof(ExecuteAsync_WithSinglePageAndNoNextLink_SavesPatientsAndObservationsAndStops));

        var job = BuildJob(request =>
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("Patient?"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([CreatePatient("1"), CreatePatient("2")]));
            }

            if (url.Contains("Observation?patient=1"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    ObservationBundleJson([CreateObservation("obs-1", "1")]));
            }

            if (url.Contains("Observation?patient=2"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    ObservationBundleJson([CreateObservation("obs-2", "2")]));
            }

            throw new Exception($"Unexpected request: {url}");
        }, dbContext);

        var result = await job.ExecuteAsync();

        Assert.Equal(2, result.SuccessfulPatients);
        Assert.Equal(2, result.SuccessfulObservations);
        Assert.Equal(0, result.FailedPatients);
        Assert.Equal(0, result.FailedObservations);
        Assert.Equal(2, dbContext.Patients.Count());
        Assert.Equal(2, dbContext.Observations.Count());
    }

    [Fact]
    public async Task ExecuteAsync_WithNextLink_FollowsPaginationAcrossPages()
    {
        using var dbContext = NewDbContext(nameof(ExecuteAsync_WithNextLink_FollowsPaginationAcrossPages));

        var job = BuildJob(request =>
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("Patient?_count"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([CreatePatient("1")], nextUrl: "http://fake-fhir/Patient?page=2"));
            }

            if (url.Contains("Patient?page=2"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([CreatePatient("2")])); // no next link -> pagination ends here
            }

            if (url.Contains("Observation?patient="))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, ObservationBundleJson([]));
            }

            throw new Exception($"Unexpected request: {url}");
        }, dbContext);

        var result = await job.ExecuteAsync();

        Assert.Equal(2, result.SuccessfulPatients);
        Assert.Equal(2, dbContext.Patients.Count());
        Assert.Contains(dbContext.Patients, p => p.Id == "1");
        Assert.Contains(dbContext.Patients, p => p.Id == "2");
    }

    [Fact]
    public async Task ExecuteAsync_WhenPatientPageFetchFails_RecordsErrorAndStopsWithoutThrowing()
    {
        using var dbContext = NewDbContext(nameof(ExecuteAsync_WhenPatientPageFetchFails_RecordsErrorAndStopsWithoutThrowing));

        var job = BuildJob(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError), dbContext);

        var result = await job.ExecuteAsync();

        Assert.Equal(0, result.SuccessfulPatients);
        Assert.NotNull(result.Errors);
        Assert.Contains(result.Errors!, e => e.Contains("500") || e.Contains("InternalServerError"));
        Assert.Empty(dbContext.Patients);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOneObservationFetchFails_StillSavesOtherPatientsObservations()
    {
        using var dbContext = NewDbContext(nameof(ExecuteAsync_WhenOneObservationFetchFails_StillSavesOtherPatientsObservations));

        var job = BuildJob(request =>
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("Patient?"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([CreatePatient("1"), CreatePatient("2")]));
            }

            if (url.Contains("Observation?patient=1"))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (url.Contains("Observation?patient=2"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    ObservationBundleJson([CreateObservation("obs-2", "2")]));
            }

            throw new Exception($"Unexpected request: {url}");
        }, dbContext);

        var result = await job.ExecuteAsync();

        Assert.Equal(2, result.SuccessfulPatients);
        Assert.Equal(1, result.SuccessfulObservations);
        Assert.Equal(1, result.FailedObservations);
        Assert.Single(dbContext.Observations);
        Assert.Equal("obs-2", dbContext.Observations.Single().Id);
    }

    [Fact]
    public async Task ExecuteAsync_WhenOnePatientFailsToMap_StillSavesOtherPatientsOnThatPage()
    {
        using var dbContext = NewDbContext(nameof(ExecuteAsync_WhenOnePatientFailsToMap_StillSavesOtherPatientsOnThatPage));

        // A patient with no BirthDate at all is fine (mapping handles null),
        // but a patient resource with a null Id will fail during MapToPatient's Patient.Id assignment
        // only if PatientService throws - to force a real mapping failure we give it name data
        // that is well-formed but rely on a genuinely malformed resource: null Id violates the
        // non-nullable Patient.Id contract enforced elsewhere, so instead we simulate a bad BirthDate string.
        var badPatient = new PatientResource { Id = "bad", BirthDate = "not-a-real-date" };
        var goodPatient = CreatePatient("good");

        var job = BuildJob(request =>
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("Patient?"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([badPatient, goodPatient]));
            }

            if (url.Contains("Observation?patient="))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, ObservationBundleJson([]));
            }

            throw new Exception($"Unexpected request: {url}");
        }, dbContext);

        var result = await job.ExecuteAsync();

        Assert.Equal(1, result.SuccessfulPatients);
        Assert.Equal(1, result.FailedPatients);
        Assert.Single(dbContext.Patients);
        Assert.Equal("good", dbContext.Patients.Single().Id);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRunTwiceAgainstSameDatabase_DoesNotThrowOnAlreadySavedPatients()
    {
        var dbName = nameof(ExecuteAsync_WhenRunTwiceAgainstSameDatabase_DoesNotThrowOnAlreadySavedPatients);

        Func<HttpRequestMessage, HttpResponseMessage> responder = request =>
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("Patient?"))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK,
                    PatientBundleJson([CreatePatient("1"), CreatePatient("2")]));
            }

            if (url.Contains("Observation?patient="))
            {
                return FakeHttpMessageHandler.JsonResponse(HttpStatusCode.OK, ObservationBundleJson([]));
            }

            throw new Exception($"Unexpected request: {url}");
        };

        using (var firstRunDb = NewDbContext(dbName))
        {
            var firstJob = BuildJob(responder, firstRunDb);
            await firstJob.ExecuteAsync();
        }

        using var secondRunDb = NewDbContext(dbName);
        var secondJob = BuildJob(responder, secondRunDb);

        var exception = await Record.ExceptionAsync(() => secondJob.ExecuteAsync());

        Assert.Null(exception);
        Assert.Equal(2, secondRunDb.Patients.Count()); // no duplicates inserted on rerun
    }
}
