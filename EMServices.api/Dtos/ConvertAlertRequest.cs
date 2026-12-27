using System.ComponentModel.DataAnnotations;

namespace EMServices.Api.Dtos;

public sealed record ConvertAlertRequest
{
    [Required]
    public DateOnly? DueDate { get; init; }

    [Range(0.25, 8)]
    public double EffortHours { get; init; }

    public string? AssigneeId { get; init; }

    public bool ConfirmOnLeave { get; init; }
}
