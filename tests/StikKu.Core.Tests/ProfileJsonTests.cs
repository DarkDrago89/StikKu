namespace StikKu.Core.Tests;

public class ProfileJsonTests
{
    [Fact]
    public void Serialize_UsesSpecShape()
    {
        var json = ProfileJson.Serialize(DefaultProfiles.Palworld());
        Assert.Contains("\"output\": \"Xbox360\"", json);
        Assert.Contains("\"Palworld-WinGDK-Shipping.exe\"", json);
        Assert.Contains("\"from\": \"South\"", json);
        Assert.Contains("\"type\": \"padButton\"", json);
        Assert.Contains("\"innerDeadzone\": 0.1", json);
    }

    [Fact]
    public void RoundTrip_AllDefaults()
    {
        foreach (var p in DefaultProfiles.All())
        {
            var back = ProfileJson.Deserialize(ProfileJson.Serialize(p));
            Assert.Equal(p.Name, back.Name);
            Assert.Equal(p.Output, back.Output);
            Assert.Equal(p.Sticks, back.Sticks);
            Assert.Equal(p.Apps, back.Apps);
            Assert.Equal(p.Bindings, back.Bindings);
        }
    }

    [Fact]
    public void Deserialize_TypeNotFirst_Works()
    {
        var p = ProfileJson.Deserialize(
            """{"name":"T","apps":[],"output":"KeyboardMouse","autoPassthrough":true,"sticks":{"left":{},"right":{}},"bindings":[{"from":"South","to":{"keys":"Space","type":"key"}}]}""");
        Assert.Equal(new KeyTarget("Space"), p.Bindings[0].To);
        Assert.Equal(StickSettings.Default, p.Sticks.Left); // properti kosong → nilai bawaan
    }

    [Fact]
    public void Deserialize_UnknownType_Throws() =>
        Assert.ThrowsAny<JsonException>(() => ProfileJson.Deserialize(
            """{"name":"T","apps":[],"output":"Off","autoPassthrough":true,"sticks":{"left":{},"right":{}},"bindings":[{"from":"South","to":{"type":"laser"}}]}"""));

    // File yang diedit tangan boleh tidak lengkap: bagian opsional diisi nilai bawaan.
    [Fact]
    public void Deserialize_MissingOptionalParts_UsesDefaults()
    {
        var p = ProfileJson.Deserialize("""{"name":"T","output":"Off"}""");
        Assert.Empty(p.Apps);
        Assert.Empty(p.Bindings);
        Assert.Equal(StickPair.Default, p.Sticks);
    }

    [Fact]
    public void Deserialize_MissingName_Throws() =>
        Assert.ThrowsAny<JsonException>(() => ProfileJson.Deserialize("""{"output":"Off"}"""));
}
