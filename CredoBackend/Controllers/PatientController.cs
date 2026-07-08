using CredoBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace CredoBackend.Controllers;

[ApiController]
public class PatientController(IPatientService patientService, IObservationService observationService) : ControllerBase
{
    [HttpGet("patients")]
    public async Task<IActionResult> GetAllPatients()
    {
        var patientList = await patientService.GetAllPatients();
        
        return Ok(patientList);
    }
    
    [HttpGet("patients/{patientId}/observations")]
    public async Task<IActionResult> GetObservationsForPatient(string patientId)
    {
        var patient = await patientService.GetPatientById(patientId);

        if (patient == null) 
        {
            return BadRequest();
        }
        
        var observations = await observationService.GetObservationsForPatient(patientId);

        return Ok(observations);
    }
}