using EMServices.Api.Services.Today;

namespace EMServices.tests.Today;

public sealed class InMemoryPlanOrderStoreTests
{
    private static readonly DateOnly Day = new(2026, 12, 18);
    private static readonly DateOnly NextDay = new(2026, 12, 19);

    private readonly InMemoryPlanOrderStore _store = new();

    [Fact]
    public void Get_AfterSet_ReturnsTheStoredOrder()
    {
        _store.Set("ashton", Day, [3, 1, 2]);

        var order = _store.Get("ashton", Day);

        Assert.NotNull(order);
        Assert.Equal([3, 1, 2], order);
    }

    [Fact]
    public void Get_WhenNothingStored_ReturnsNull()
    {
        Assert.Null(_store.Get("ashton", Day));
    }

    [Fact]
    public void Clear_RemovesTheStoredOrder()
    {
        _store.Set("ashton", Day, [1, 2]);

        _store.Clear("ashton", Day);

        Assert.Null(_store.Get("ashton", Day));
    }

    [Fact]
    public void Set_KeepsSeparateOrdersPerOfficer()
    {
        _store.Set("ashton", Day, [1, 2]);
        _store.Set("faith", Day, [2, 1]);

        Assert.Equal([1, 2], _store.Get("ashton", Day));
        Assert.Equal([2, 1], _store.Get("faith", Day));
    }

    [Fact]
    public void Set_KeepsSeparateOrdersPerDate()
    {
        _store.Set("ashton", Day, [1, 2]);
        _store.Set("ashton", NextDay, [2, 1]);

        Assert.Equal([1, 2], _store.Get("ashton", Day));
        Assert.Equal([2, 1], _store.Get("ashton", NextDay));
    }

    [Fact]
    public void Set_StoresACopy_SoChangingTheOriginalListDoesNotChangeTheStoredOrder()
    {
        var original = new List<int> { 1, 2 };
        _store.Set("ashton", Day, original);

        original.Reverse();

        Assert.Equal([1, 2], _store.Get("ashton", Day));
    }
}