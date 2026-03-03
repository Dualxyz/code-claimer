using Microsoft.Data.Sqlite;

namespace HttpClientWrapper.Tests.Workflow;

public sealed class CodeTrackerTests : IDisposable
{
    private readonly SqliteConnection _sharedConnection;
    private readonly CodeTracker _tracker;

    public CodeTrackerTests()
    {
        // Keep a shared connection open so the in-memory database persists
        // for the lifetime of the test. CodeTracker opens its own connection
        // to the same named in-memory database via the shared cache URI.
        _sharedConnection = new SqliteConnection("Data Source=file:testdb?mode=memory&cache=shared");
        _sharedConnection.Open();

        _tracker = new CodeTracker("file:testdb?mode=memory&cache=shared");
    }

    public void Dispose()
    {
        _tracker.Dispose();
        _sharedConnection.Dispose();
    }

    [Fact]
    public async Task IsClaimedAsync_UnknownCode_ReturnsFalse()
    {
        bool claimed = await _tracker.IsClaimedAsync("GameA", "CODE001");
        Assert.False(claimed);
    }

    [Fact]
    public async Task MarkClaimedAsync_ThenIsClaimed_ReturnsTrue()
    {
        await _tracker.MarkClaimedAsync("GameA", "CODE002");
        bool claimed = await _tracker.IsClaimedAsync("GameA", "CODE002");
        Assert.True(claimed);
    }

    [Fact]
    public async Task MarkClaimedAsync_Idempotent()
    {
        await _tracker.MarkClaimedAsync("GameA", "CODE003");
        Exception? ex = await Record.ExceptionAsync(() => _tracker.MarkClaimedAsync("GameA", "CODE003"));
        Assert.Null(ex);
    }

    [Fact]
    public async Task IsClaimedAsync_DifferentGame_ReturnsFalse()
    {
        await _tracker.MarkClaimedAsync("GameA", "CODE004");
        bool claimed = await _tracker.IsClaimedAsync("GameB", "CODE004");
        Assert.False(claimed);
    }

    [Fact]
    public async Task IsClaimedAsync_MultipleCodesTracked()
    {
        await _tracker.MarkClaimedAsync("GameA", "CODE005");
        await _tracker.MarkClaimedAsync("GameA", "CODE006");

        bool claimedFive = await _tracker.IsClaimedAsync("GameA", "CODE005");
        bool claimedSix = await _tracker.IsClaimedAsync("GameA", "CODE006");
        bool unclaimedSeven = await _tracker.IsClaimedAsync("GameA", "CODE007");

        Assert.True(claimedFive);
        Assert.True(claimedSix);
        Assert.False(unclaimedSeven);
    }
}
