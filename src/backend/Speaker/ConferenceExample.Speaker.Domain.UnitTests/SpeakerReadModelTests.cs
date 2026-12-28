using ConferenceExample.Speaker.Domain.SpeakerManagement;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class SpeakerReadModelTests
{
    [Fact]
    public void Constructor_InitializesProperties()
    {
        var id = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        var readModel = new SpeakerReadModel(id, userId, "Jane", "Doe", "Speaker bio");

        Assert.Equal(id, readModel.Id);
        Assert.Equal(userId, readModel.UserId);
        Assert.Equal("Jane", readModel.FirstName);
        Assert.Equal("Doe", readModel.LastName);
        Assert.Equal("Speaker bio", readModel.Biography);
    }

    [Fact]
    public void Equality_SameValues_ReturnsTrue()
    {
        var id = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        Assert.Equal(
            new SpeakerReadModel(id, userId, "Jane", "Doe", "Speaker bio"),
            new SpeakerReadModel(id, userId, "Jane", "Doe", "Speaker bio")
        );
    }

    [Fact]
    public void Constructor_InitializesOptionalProperties()
    {
        var readModel = new SpeakerReadModel(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Jane",
            "Doe",
            "Speaker bio",
            "Company",
            "https://example.org",
            ["https://example.org/jane"]
        );

        Assert.Equal("Company", readModel.Company);
        Assert.Equal("https://example.org", readModel.Website);
        Assert.Equal(["https://example.org/jane"], readModel.Links!);
    }

    [Fact]
    public void SearchResult_Constructor_InitializesProperties()
    {
        var id = Guid.CreateVersion7();

        var result = new SpeakerSearchResult(id, "Jane", "Doe");

        Assert.Equal(id, result.Id);
        Assert.Equal("Jane", result.FirstName);
        Assert.Equal("Doe", result.LastName);
    }
}
