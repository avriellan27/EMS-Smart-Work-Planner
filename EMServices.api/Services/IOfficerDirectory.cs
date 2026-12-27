using EMServices.Api.Dtos;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

public interface IOfficerDirectory
{
    OfficerProfile? Find(string officerId);
    IReadOnlyList<OfficerBoardItemDto> BuildBoard(IReadOnlyList<PlanTask> tasks, DateOnly today);
}
