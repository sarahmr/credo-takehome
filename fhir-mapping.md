# FHIR → Internal Schema Mapping (CredoBackend)

```mermaid
classDiagram
    %% ===== FHIR DTOs: Patient =====
    class PatientHttpResponse {
        +string ResourceType
        +string Id
        +string Type
        +List~PatientBundleLink~ Link
        +List~PatientBundleEntry~ Entry
    }
    class PatientBundleEntry {
        +string FullUrl
        +PatientResource Resource
    }
    class PatientResource {
        +string ResourceType
        +string Id
        +bool Active
        +List~PatientHumanName~ Name
        +List~PatientContactPoint~ Telecom
        +string Gender
        +string BirthDate
        +List~PatientAddress~ Address
    }
    class PatientHumanName {
        +string Use
        +string Family
        +List~string~ Given
    }
    class PatientContactPoint {
        +string System
        +string Value
        +string Use
    }
    class PatientAddress {
        +string Use
        +List~string~ Line
        +string City
        +string District
        +string State
        +string PostalCode
        +string Country
    }

    PatientHttpResponse "1" *-- "many" PatientBundleEntry
    PatientBundleEntry "1" *-- "1" PatientResource
    PatientResource "1" *-- "many" PatientHumanName
    PatientResource "1" *-- "many" PatientContactPoint
    PatientResource "1" *-- "many" PatientAddress

    %% ===== FHIR DTOs: Observation =====
    class ObservationHttpResponse {
        +string ResourceType
        +string Id
        +string Type
        +List~ObservationBundleLink~ Link
        +List~ObservationBundleEntry~ Entry
    }
    class ObservationBundleEntry {
        +string FullUrl
        +ObservationResource Resource
    }
    class ObservationResource {
        +string ResourceType
        +string Id
        +string Status
        +ObservationCodeableConcept Code
        +ObservationReference Subject
        +string EffectiveDateTime
    }
    class ObservationCodeableConcept {
        +List~ObservationCoding~ Coding
        +string Text
    }
    class ObservationCoding {
        +string System
        +string Code
        +string Display
    }
    class ObservationReference {
        +string Reference
    }

    ObservationHttpResponse "1" *-- "many" ObservationBundleEntry
    ObservationBundleEntry "1" *-- "1" ObservationResource
    ObservationResource "1" *-- "1" ObservationCodeableConcept
    ObservationResource "1" *-- "1" ObservationReference
    ObservationCodeableConcept "1" *-- "many" ObservationCoding

    %% ===== Mapper / Service layer =====
    class PatientService {
        +MapToPatient(PatientResource) Patient
        +GetAllPatients() List~Patient~
    }
    class ObservationService {
        +MapToObservation(ObservationResource) Observation
        +GetObservationsForPatient(string patientId) List~Observation~
    }

    PatientService ..> PatientResource : reads
    PatientService ..> Patient : «maps to»
    ObservationService ..> ObservationResource : reads
    ObservationService ..> Observation : «maps to»

    %% ===== Internal Domain / EF Core Entities =====
    class Patient {
        +string Id
        +string? FirstName
        +string? LastName
        +string? Gender
        +DateTime? DateOfBirth
        +string? Address
        +string? PhoneNumber
        +string? Email
    }
    class Observation {
        +string Id
        +string? Status
        +string? Code
        +string? CodeDescription
        +DateTime? EffectiveDateTime
        +string? PatientId
    }

    Patient "1" -- "many" Observation : PatientId (string FK,\nno EF navigation)

    %% ===== Persistence =====
    class CredoDbContext {
        +DbSet~Patient~ Patients
        +DbSet~Observation~ Observations
    }
    CredoDbContext o-- Patient
    CredoDbContext o-- Observation

    %% ===== Orchestration =====
    class MigrateDataJob {
        +ExecuteAsync()
    }
    MigrateDataJob ..> PatientHttpResponse : fetch + deserialize
    MigrateDataJob ..> ObservationHttpResponse : fetch + deserialize
    MigrateDataJob ..> PatientService : calls MapToPatient
    MigrateDataJob ..> ObservationService : calls MapToObservation
    MigrateDataJob ..> CredoDbContext : SaveChangesAsync

    class MigrationController {
        +Post() 
    }
    MigrationController ..> MigrateDataJob : triggers
```

## Field-level mapping reference

### Patient (FHIR `PatientResource`) → `Patient` entity
| FHIR field | Internal field | Notes |
|---|---|---|
| `Id` | `Id` | direct |
| `Name[0].Given[0]` | `FirstName` | first name entry, first given name |
| `Name[0].Family` | `LastName` | |
| `Gender` | `Gender` | direct |
| `BirthDate` | `DateOfBirth` | parsed via `Convert.ToDateTime` |
| `Address[0]` (Line + City + State + PostalCode + Country) | `Address` | flattened into one comma-joined string; first entry only |
| `Telecom[System="phone"].Value` | `PhoneNumber` | filtered |
| `Telecom[System="email"].Value` | `Email` | filtered |
| `Active`, `Name[].Use`, `Telecom[].Use`, `Address[].District` | — | dropped |

### Observation (FHIR `ObservationResource`) → `Observation` entity
| FHIR field | Internal field | Notes |
|---|---|---|
| `Id` | `Id` | direct |
| `Status` | `Status` | direct |
| `Code.Coding[0].Code` | `Code` | first coding entry |
| `Code.Coding[0].Display` (fallback `Code.Text`) | `CodeDescription` | |
| `EffectiveDateTime` | `EffectiveDateTime` | parsed via `Convert.ToDateTime` |
| `Subject.Reference` (e.g. `"Patient/123"`, last path segment) | `PatientId` | acts as FK to `Patient` |

## Architecture layers
```
HAPI FHIR server (http://hapi.fhir.org/baseR4/)
   -> HttpClient (MigrateDataJob)
   -> FHIR DTOs (BackgroundJobs/*HttpResponse, *Resource, *BundleEntry)
   -> Mappers (Services/PatientService.MapToPatient, Services/ObservationService.MapToObservation)
   -> Internal EF Core Entities (Models/Patient, Models/Observation)
   -> CredoDbContext (Sqlite) -> DbSet<Patient>, DbSet<Observation>
   -> Controllers (PatientController, MigrationController) expose internal entities via REST
```
