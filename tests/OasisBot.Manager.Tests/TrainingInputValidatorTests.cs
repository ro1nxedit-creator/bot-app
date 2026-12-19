using System.IO;
using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class TrainingInputValidatorTests
{
    [Theory]
    [InlineData("none", "none", false)]
    [InlineData("avoid", "AVOID", false)]
    [InlineData("none", "avoid", true)]
    [InlineData(null, "avoid", false)]
    [InlineData("none", null, false)]
    public void Avoidance_only_saves_real_changes(string current, string selected, bool expected)
    {
        Assert.Equal(expected, TrainingInputValidator.IsNewAvoidanceSelection(current, selected));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("-12.5", true)]
    [InlineData("192.25", true)]
    [InlineData("NaN", false)]
    [InlineData("Infinity", false)]
    [InlineData("", false)]
    public void Coordinates_accept_only_finite_numbers(string text, bool expected)
    {
        Assert.Equal(expected, TrainingInputValidator.TryParseCoordinate(text, out var value));
        if (expected)
            Assert.True(float.IsFinite(value));
    }

    [Theory]
    [InlineData("radius", 5, true)]
    [InlineData("radius", 100, true)]
    [InlineData("radius", 4, false)]
    [InlineData("radius", 101, false)]
    [InlineData("minBerserkMonsterAmount", 2, true)]
    [InlineData("minBerserkMonsterAmount", 10, true)]
    [InlineData("minBerserkMonsterAmount", 11, false)]
    [InlineData("unknown", 5, false)]
    public void Training_numbers_match_original_ranges(string name, int value, bool valid)
    {
        Assert.Equal(valid, TrainingInputValidator.ValidateNumber(name, value) == null);
    }

    [Fact]
    public void Area_validation_checks_region_and_radius()
    {
        Assert.Null(TrainingInputValidator.ValidateArea(10, 20, 32768, 50));
        Assert.NotNull(TrainingInputValidator.ValidateArea(10, 20, 65536, 50));
        Assert.NotNull(TrainingInputValidator.ValidateArea(float.NaN, 20, 1, 50));
        Assert.NotNull(TrainingInputValidator.ValidateArea(10, 20, 1, 101));
    }

    [Fact]
    public void Walkback_path_requires_existing_rbs_file()
    {
        var path = Path.Combine(Path.GetTempPath(), "oasisbot-training-test-" + System.Guid.NewGuid().ToString("N") + ".rbs");
        try
        {
            Assert.NotNull(TrainingInputValidator.ValidatePath(path));
            File.WriteAllText(path, "");
            Assert.Null(TrainingInputValidator.ValidatePath(path));
            Assert.NotNull(TrainingInputValidator.ValidatePath(Path.ChangeExtension(path, ".txt")));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Area_name_is_required_and_limited()
    {
        Assert.NotNull(TrainingInputValidator.ValidateAreaName(" "));
        Assert.Null(TrainingInputValidator.ValidateAreaName("Jangan"));
        Assert.NotNull(TrainingInputValidator.ValidateAreaName(new string('x', 101)));
    }
}
