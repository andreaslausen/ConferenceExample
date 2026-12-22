using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement.Events;
using ConferenceExample.Speaker.Domain.ValueObjects;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

public class Speaker : AggregateRoot
{
    public SpeakerId Id { get; private set; } = null!;

    /// <summary>The account this profile belongs to. Set at creation and never changed.</summary>
    public UserId UserId { get; private set; } = null!;
    public Name Name { get; private set; } = null!;
    public SpeakerBiography Biography { get; private set; } = null!;

    /// <summary>Optional; profiles created before this existed have none.</summary>
    public SpeakerCompany? Company { get; private set; }

    public SpeakerLinks Links { get; private set; } = SpeakerLinks.None;

    private Speaker() { }

    public static Speaker LoadFromHistory(IEnumerable<IDomainEvent> events)
    {
        var speaker = new Speaker();
        speaker.ReplayEvents(events);
        return speaker;
    }

    public static Speaker Create(
        SpeakerId id,
        UserId userId,
        Name name,
        SpeakerBiography biography,
        SpeakerCompany? company = null,
        SpeakerLinks? links = null
    )
    {
        links ??= SpeakerLinks.None;

        var speaker = new Speaker();
        speaker.RaiseEvent(
            new SpeakerProfileCreatedEvent(
                id.Value,
                DateTimeOffset.UtcNow,
                userId.Value,
                name.FirstName,
                name.LastName,
                biography.Content,
                company?.Value,
                links.Website?.Value,
                links.Additional.Select(l => l.Value).ToList()
            )
        );
        return speaker;
    }

    /// <summary>
    /// Replaces the profile as a whole: a company or links that are not given are taken away.
    /// </summary>
    public void UpdateProfile(
        Name name,
        SpeakerBiography biography,
        SpeakerCompany? company = null,
        SpeakerLinks? links = null
    )
    {
        links ??= SpeakerLinks.None;

        RaiseEvent(
            new SpeakerProfileUpdatedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                name.FirstName,
                name.LastName,
                biography.Content,
                company?.Value,
                links.Website?.Value,
                links.Additional.Select(l => l.Value).ToList()
            )
        );
    }

    protected override void ApplyEvent(IDomainEvent @event)
    {
        switch (@event)
        {
            case SpeakerProfileCreatedEvent e:
                Id = new SpeakerId(new GuidV7(e.AggregateId));
                UserId = new UserId(new GuidV7(e.UserId));
                Name = new Name(e.FirstName, e.LastName);
                Biography = new SpeakerBiography(e.Biography);
                ApplyContactDetails(e.Company, e.Website, e.Links);
                break;
            case SpeakerProfileUpdatedEvent e:
                Name = new Name(e.FirstName, e.LastName);
                Biography = new SpeakerBiography(e.Biography);
                ApplyContactDetails(e.Company, e.Website, e.Links);
                break;
        }
    }

    // Events from before company and links existed carry neither; they read as "none".
    private void ApplyContactDetails(string? company, string? website, List<string>? links)
    {
        Company = SpeakerCompany.FromOptional(company);
        Links = SpeakerLinks.FromOptional(website, links);
    }
}
