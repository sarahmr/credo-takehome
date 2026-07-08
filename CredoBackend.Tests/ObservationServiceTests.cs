using CredoBackend.BackgroundJobs;
using CredoBackend.Services;

namespace CredoBackend.Tests;

public class ObservationServiceTests
{
    // MapToObservation doesn't touch the DbContext, so a null instance is safe here.
    private readonly ObservationService _sut = new(null!);

    [Fact]
    public void MapToObservation_WithCompleteData_MapsAllFields()
    {
        var resource = new ObservationResource
        {
            Id = "obs-1",
            Status = "final",
            Code = new ObservationCodeableConcept
            {
                Coding = [new ObservationCoding { Code = "8310-5", Display = "Body temperature" }],
                Text = "Body temperature"
            },
            Subject = new ObservationReference { Reference = "Patient/123" },
            EffectiveDateTime = "2024-03-01T10:00:00Z"
        };

        var observation = _sut.MapToObservation(resource);

        Assert.Equal("obs-1", observation.Id);
        Assert.Equal("final", observation.Status);
        Assert.Equal("8310-5", observation.Code);
        Assert.Equal("Body temperature", observation.CodeDescription);
        Assert.Equal("123", observation.PatientId);
        Assert.NotNull(observation.EffectiveDateTime);
    }

    [Fact]
    public void MapToObservation_WithNullEffectiveDateTime_LeavesFieldNull()
    {
        var resource = new ObservationResource { Id = "obs-1", EffectiveDateTime = null };

        var observation = _sut.MapToObservation(resource);

        Assert.Null(observation.EffectiveDateTime);
    }

    [Fact]
    public void MapToObservation_WithNoCoding_FallsBackToCodeableConceptText()
    {
        var resource = new ObservationResource
        {
            Id = "obs-1",
            Code = new ObservationCodeableConcept { Coding = null, Text = "Blood pressure" }
        };

        var observation = _sut.MapToObservation(resource);

        Assert.Null(observation.Code);
        Assert.Equal("Blood pressure", observation.CodeDescription);
    }

    [Fact]
    public void MapToObservation_WithNoCode_LeavesCodeFieldsNull()
    {
        var resource = new ObservationResource { Id = "obs-1", Code = null };

        var observation = _sut.MapToObservation(resource);

        Assert.Null(observation.Code);
        Assert.Null(observation.CodeDescription);
    }

    [Fact]
    public void MapToObservation_WithNoSubject_LeavesPatientIdNull()
    {
        var resource = new ObservationResource { Id = "obs-1", Subject = null };

        var observation = _sut.MapToObservation(resource);

        Assert.Null(observation.PatientId);
    }

    [Fact]
    public void MapToObservation_WithSubjectReference_ExtractsPatientIdFromLastSegment()
    {
        var resource = new ObservationResource
        {
            Id = "obs-1",
            Subject = new ObservationReference { Reference = "Patient/abc-456" }
        };

        var observation = _sut.MapToObservation(resource);

        Assert.Equal("abc-456", observation.PatientId);
    }
}
