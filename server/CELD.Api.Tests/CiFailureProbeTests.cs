
using Xunit;

public class CiFailureProbeTests
{
    [Fact]
    public void Ci_should_detect_an_intentional_failure()
    {
        Assert.True(false, "Intentional failure to verify CI detection.");
    }
}
