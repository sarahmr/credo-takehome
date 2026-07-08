using CredoBackend.BackgroundJobs;
using CredoBackend.Services;

namespace CredoBackend.Tests;

public class PatientServiceTests
{
    // MapToPatient doesn't touch the DbContext, so a null instance is safe here.
    private readonly PatientService _sut = new(null!);

    [Fact]
    public void MapToPatient_WithCompleteData_MapsAllFields()
    {
        var resource = new PatientResource
        {
            Id = "123",
            Gender = "female",
            BirthDate = "1990-05-17",
            Name = [new PatientHumanName { Family = "Smith", Given = ["Jane"] }],
            Telecom =
            [
                new PatientContactPoint { System = "phone", Value = "555-1234" },
                new PatientContactPoint { System = "email", Value = "jane@example.com" }
            ],
            Address =
            [
                new PatientAddress
                {
                    Line = ["123 Main St"],
                    City = "Springfield",
                    State = "IL",
                    PostalCode = "62704",
                    Country = "USA"
                }
            ]
        };

        var patient = _sut.MapToPatient(resource);

        Assert.Equal("123", patient.Id);
        Assert.Equal("Jane", patient.FirstName);
        Assert.Equal("Smith", patient.LastName);
        Assert.Equal("female", patient.Gender);
        Assert.Equal(new DateTime(1990, 5, 17), patient.DateOfBirth);
        Assert.Equal("123 Main St, Springfield, IL, 62704, USA", patient.Address);
        Assert.Equal("555-1234", patient.PhoneNumber);
        Assert.Equal("jane@example.com", patient.Email);
    }

    [Fact]
    public void MapToPatient_WithNullBirthDate_LeavesDateOfBirthNull()
    {
        var resource = new PatientResource { Id = "123", BirthDate = null };

        var patient = _sut.MapToPatient(resource);

        Assert.Null(patient.DateOfBirth);
    }

    [Fact]
    public void MapToPatient_WithNoNameEntries_LeavesNamesNull()
    {
        var resource = new PatientResource { Id = "123", Name = null };

        var patient = _sut.MapToPatient(resource);

        Assert.Null(patient.FirstName);
        Assert.Null(patient.LastName);
    }

    [Fact]
    public void MapToPatient_WithNamePresentButEmptyGivenList_DoesNotThrowAndLeavesFirstNameNull()
    {
        var resource = new PatientResource
        {
            Id = "123",
            Name = [new PatientHumanName { Family = "Smith", Given = [] }]
        };

        var patient = _sut.MapToPatient(resource);

        Assert.Null(patient.FirstName);
        Assert.Equal("Smith", patient.LastName);
    }

    [Fact]
    public void MapToPatient_WithNoTelecom_LeavesPhoneAndEmailNull()
    {
        var resource = new PatientResource { Id = "123", Telecom = null };

        var patient = _sut.MapToPatient(resource);

        Assert.Null(patient.PhoneNumber);
        Assert.Null(patient.Email);
    }

    [Fact]
    public void MapToPatient_WithNoAddress_LeavesAddressNull()
    {
        var resource = new PatientResource { Id = "123", Address = null };

        var patient = _sut.MapToPatient(resource);

        Assert.Null(patient.Address);
    }

    [Fact]
    public void MapToPatient_WithPartialAddress_JoinsOnlyPresentParts()
    {
        var resource = new PatientResource
        {
            Id = "123",
            Address = [new PatientAddress { City = "Springfield", Country = "USA" }]
        };

        var patient = _sut.MapToPatient(resource);

        Assert.Equal("Springfield, USA", patient.Address);
    }
}
