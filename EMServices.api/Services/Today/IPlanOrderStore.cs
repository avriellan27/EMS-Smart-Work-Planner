namespace EMServices.Api.Services.Today;

public interface IPlanOrderStore
{
    IReadOnlyList<int>? Get(string officerId, DateOnly date);

    void Set(string officerId, DateOnly date, IReadOnlyList<int> taskIds);

    void Clear(string officerId, DateOnly date);
}