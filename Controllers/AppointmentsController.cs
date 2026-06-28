using APBD6.DTOs;
using APBD6.Services;
using Microsoft.AspNetCore.Mvc;

namespace APBD6.Controllers;

[ApiController]
[Route("api/appointments")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _service;

    public AppointmentsController(IAppointmentService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<AppointmentListDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyCollection<AppointmentListDto>>> GetAppointments(
        [FromQuery] string? status,
        [FromQuery] string? patientLastName,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetAppointmentsAsync(status, patientLastName, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{idAppointment:int}", Name = nameof(GetAppointment))]
    [ProducesResponseType(typeof(AppointmentDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDetailsDto>> GetAppointment(
        int idAppointment,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetAppointmentAsync(idAppointment, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppointmentDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDetailsDto>> CreateAppointment(
        CreateAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateAppointmentAsync(request, cancellationToken);
        if (result.Status == ServiceResultStatus.Created && result.Value is not null)
        {
            return CreatedAtAction(
                nameof(GetAppointment),
                new { idAppointment = result.Value.IdAppointment },
                result.Value);
        }

        return ToActionResult(result);
    }

    [HttpPut("{idAppointment:int}")]
    [ProducesResponseType(typeof(AppointmentDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDetailsDto>> UpdateAppointment(
        int idAppointment,
        UpdateAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateAppointmentAsync(idAppointment, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("{idAppointment:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAppointment(int idAppointment, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAppointmentAsync(idAppointment, cancellationToken);
        return result.Status == ServiceResultStatus.Ok
            ? NoContent()
            : ToErrorResult(result.Status, result.Error);
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result)
    {
        return result.Status switch
        {
            ServiceResultStatus.Ok when result.Value is not null => Ok(result.Value),
            ServiceResultStatus.BadRequest => ToErrorResult(result.Status, result.Error),
            ServiceResultStatus.NotFound => ToErrorResult(result.Status, result.Error),
            ServiceResultStatus.Conflict => ToErrorResult(result.Status, result.Error),
            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                new ErrorResponseDto { Message = "Unexpected appointment service result." })
        };
    }

    private ObjectResult ToErrorResult(ServiceResultStatus status, string? message)
    {
        var response = new ErrorResponseDto { Message = message ?? "Request could not be processed." };

        return status switch
        {
            ServiceResultStatus.BadRequest => BadRequest(response),
            ServiceResultStatus.NotFound => NotFound(response),
            ServiceResultStatus.Conflict => Conflict(response),
            _ => StatusCode(StatusCodes.Status500InternalServerError, response)
        };
    }
}
