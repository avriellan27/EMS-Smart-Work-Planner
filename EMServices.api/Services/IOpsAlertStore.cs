using EMServices.Api.Models;
using EMServices.Api.Models.Entities;

namespace EMServices.Api.Services;

public interface IOpsAlertStore
{
    IReadOnlyList<OpsAlert> GetAll();
    OpsAlert? Find(int id);
    OpsAlert Add(OpsAlert alert);
    void Replace(OpsAlert alert);
}
