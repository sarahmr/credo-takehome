using System.Text.Json.Serialization;

namespace CredoBackend.BackgroundJobs;

// Models the FHIR R4 "searchset" Bundle returned by the HAPI FHIR server
// Only the fields relevant to our Observation model are declared;
// unknown JSON properties are ignored by System.Text.Json.
public class ObservationHttpResponse
{
    [JsonPropertyName("resourceType")]
    public string? ResourceType { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("link")]
    public List<ObservationBundleLink>? Link { get; set; }

    [JsonPropertyName("entry")]
    public List<ObservationBundleEntry>? Entry { get; set; }
}

public class ObservationBundleLink
{
    [JsonPropertyName("relation")]
    public string? Relation { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }
}

public class ObservationBundleEntry
{
    [JsonPropertyName("fullUrl")]
    public string? FullUrl { get; set; }

    [JsonPropertyName("resource")]
    public ObservationResource? Resource { get; set; }
}

public class ObservationResource
{
    [JsonPropertyName("resourceType")]
    public string? ResourceType { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("code")]
    public ObservationCodeableConcept? Code { get; set; }

    [JsonPropertyName("subject")]
    public ObservationReference? Subject { get; set; }

    [JsonPropertyName("effectiveDateTime")]
    public string? EffectiveDateTime { get; set; }
}

public class ObservationCodeableConcept
{
    [JsonPropertyName("coding")]
    public List<ObservationCoding>? Coding { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

public class ObservationCoding
{
    [JsonPropertyName("system")]
    public string? System { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("display")]
    public string? Display { get; set; }
}

public class ObservationReference
{
    [JsonPropertyName("reference")]
    public string? Reference { get; set; }
}
