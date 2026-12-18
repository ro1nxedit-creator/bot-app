using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ProfileServiceTests
{
    [Fact]
    public void ReadBridgePort_accepts_matching_profile_and_pid()
    {
        WithProfileFile("{\"profile\":\"Main\",\"pid\":1234,\"port\":5555}", root =>
            Assert.Equal(5555, ProfileService.ReadBridgePort(root, "Main", 1234)));
    }

    [Fact]
    public void ReadBridgePort_rejects_stale_pid()
    {
        WithProfileFile("{\"profile\":\"Main\",\"pid\":1234,\"port\":5555}", root =>
            Assert.Equal(0, ProfileService.ReadBridgePort(root, "Main", 9999)));
    }

    [Fact]
    public void ReadBridgePort_rejects_wrong_profile()
    {
        WithProfileFile("{\"profile\":\"Other\",\"pid\":1234,\"port\":5555}", root =>
            Assert.Equal(0, ProfileService.ReadBridgePort(root, "Main", 1234)));
    }

    [Fact]
    public void ReadBridgePort_rejects_invalid_port()
    {
        WithProfileFile("{\"profile\":\"Main\",\"pid\":1234,\"port\":70000}", root =>
            Assert.Equal(0, ProfileService.ReadBridgePort(root, "Main", 1234)));
    }

    private static void WithProfileFile(string json, Action<string> assertion)
    {
        var root = Path.Combine(Path.GetTempPath(), "OasisBot.Manager.Tests", Guid.NewGuid().ToString("N"));
        var profileDir = Path.Combine(root, "User", "Main");
        Directory.CreateDirectory(profileDir);
        File.WriteAllText(Path.Combine(profileDir, "bridge.json"), json);
        try
        {
            assertion(root);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
