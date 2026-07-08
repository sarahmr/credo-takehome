using System.Text.Json.Serialization;

namespace CredoBackend.BackgroundJobs;

// Models the FHIR R4 "searchset" Bundle returned by the HAPI FHIR server
// Only the fields relevant to our Patient model are declared;
// unknown JSON properties are ignored by System.Text.Json.
public class PatientHttpResponse
{
    [JsonPropertyName("resourceType")]
    public string? ResourceType { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("link")]
    public List<PatientBundleLink>? Link { get; set; }

    [JsonPropertyName("entry")]
    public List<PatientBundleEntry>? Entry { get; set; }
}

public class PatientBundleLink
{
    [JsonPropertyName("relation")]
    public string? Relation { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

public class PatientBundleEntry
{
    [JsonPropertyName("fullUrl")]
    public string? FullUrl { get; set; }

    [JsonPropertyName("resource")]
    public PatientResource? Resource { get; set; }
}

public class PatientResource
{
    [JsonPropertyName("resourceType")]
    public string? ResourceType { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("active")]
    public bool? Active { get; set; }

    [JsonPropertyName("name")]
    public List<PatientHumanName>? Name { get; set; }

    [JsonPropertyName("telecom")]
    public List<PatientContactPoint>? Telecom { get; set; }

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("birthDate")]
    public string? BirthDate { get; set; }

    [JsonPropertyName("address")]
    public List<PatientAddress>? Address { get; set; }
}

public class PatientHumanName
{
    [JsonPropertyName("use")]
    public string? Use { get; set; }

    [JsonPropertyName("family")]
    public string? Family { get; set; }

    [JsonPropertyName("given")]
    public List<string>? Given { get; set; }
}

public class PatientContactPoint
{
    [JsonPropertyName("system")]
    public string? System { get; set; }

    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("use")]
    public string? Use { get; set; }
}

public class PatientAddress
{
    [JsonPropertyName("use")]
    public string? Use { get; set; }

    [JsonPropertyName("line")]
    public List<string>? Line { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("district")]
    public string? District { get; set; }

    [JsonPropertyName("state")]
    public string? State { get; set; }

    [JsonPropertyName("postalCode")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }
}
