namespace CredoBackend.Models;

public class Observation
{
    public string Id { get; set; }
    public string? Status  { get; set; }
    public string? Code { get; set; }
    public string? CodeDescription  { get; set; }
    public DateTime? EffectiveDateTime { get; set; }
    public string? PatientId { get; set; }
}