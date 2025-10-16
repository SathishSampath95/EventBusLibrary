using System.Diagnostics;

namespace EventBusLibraryTests;

public class BaseTest : IDisposable
{
    private readonly Activity unitTestActivity;

    protected BaseTest()
    {
        unitTestActivity = new Activity("UnitTest").Start();
    }

    public void Dispose()
    {
        unitTestActivity.Stop();
        GC.SuppressFinalize(this);
    }
}