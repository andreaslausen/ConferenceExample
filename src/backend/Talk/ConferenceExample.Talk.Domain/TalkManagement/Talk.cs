using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// A talk owned by one speaker, independent of any conference. It is created, edited and deleted
/// on its own, and can be submitted to any number of conferences; each submission freezes the
/// talk's content — and its co-speakers — at that moment.
///
/// The owner can add up to <see cref="MaxCoSpeakers"/> co-speakers. Which speakers may do so is an
/// authorization question for the application layer; the aggregate enforces only the rules about
/// the co-speaker list itself.
/// </summary>
public class Talk : AggregateRoot
{
    public const int MaxCoSpeakers = 3;

    private readonly List<TalkTag> _tags = [];
    private readonly List<SpeakerId> _coSpeakerIds = [];
    private readonly List<TalkSubmission> _submissions = [];

    public TalkId Id { get; private set; } = null!;
    public TalkTitle Title { get; private set; } = null!;
    public Abstract Abstract { get; private set; } = null!;
    public SpeakerId SpeakerId { get; private set; } = null!;
    public bool IsDeleted { get; private set; }
    public IReadOnlyList<SpeakerId> CoSpeakerIds => _coSpeakerIds;
    public IReadOnlyList<TalkTag> Tags => _tags;
    public IReadOnlyList<TalkSubmission> Submissions => _submissions;

    private Talk() { }

    public static Talk LoadFromHistory(IEnumerable<IDomainEvent> events)
    {
        var talk = new Talk();
        talk.ReplayEvents(events);
        return talk;
    }

    public static Talk Create(
        TalkId id,
        TalkTitle title,
        Abstract @abstract,
        IEnumerable<TalkTag> tags,
        SpeakerId speakerId
    )
    {
        ArgumentNullException.ThrowIfNull(tags);
        EnsureTitleIsNotBlank(title);

        var talk = new Talk();
        talk.RaiseEvent(
            new TalkCreatedEvent(
                id.Value,
                DateTimeOffset.UtcNow,
                title.Title,
                @abstract.Content,
                speakerId.Value,
                tags.Select(t => t.Tag).ToList()
            )
        );
        return talk;
    }

    public void EditTitle(TalkTitle title)
    {
        EnsureTitleIsNotBlank(title);
        EnsureNotDeleted();

        RaiseEvent(new TalkTitleEditedEvent(Id.Value, DateTimeOffset.UtcNow, title.Title));
    }

    // Checked here and not in the TalkTitle constructor: events replay through that constructor,
    // and a title stored before this rule existed must still load.
    private static void EnsureTitleIsNotBlank(TalkTitle title)
    {
        if (string.IsNullOrWhiteSpace(title.Title))
        {
            throw new ArgumentException("The title must not be empty.", nameof(title));
        }
    }

    public void EditAbstract(Abstract @abstract)
    {
        EnsureNotDeleted();

        RaiseEvent(new TalkAbstractEditedEvent(Id.Value, DateTimeOffset.UtcNow, @abstract.Content));
    }

    public void AddTag(TalkTag tag)
    {
        EnsureNotDeleted();

        RaiseEvent(new TalkTagAddedEvent(Id.Value, DateTimeOffset.UtcNow, tag.Tag));
    }

    public void RemoveTag(TalkTag tag)
    {
        EnsureNotDeleted();

        RaiseEvent(new TalkTagRemovedEvent(Id.Value, DateTimeOffset.UtcNow, tag.Tag));
    }

    public void AddCoSpeaker(SpeakerId coSpeakerId)
    {
        EnsureNotDeleted();

        if (coSpeakerId == SpeakerId)
        {
            throw new DomainException(
                $"Speaker '{coSpeakerId.Value}' owns talk '{Id.Value}' and cannot also be its co-speaker."
            );
        }

        if (_coSpeakerIds.Contains(coSpeakerId))
        {
            throw new DomainException(
                $"Speaker '{coSpeakerId.Value}' is already a co-speaker of talk '{Id.Value}'."
            );
        }

        if (_coSpeakerIds.Count >= MaxCoSpeakers)
        {
            throw new DomainException(
                $"Talk '{Id.Value}' already has the maximum of {MaxCoSpeakers} co-speakers."
            );
        }

        RaiseEvent(new CoSpeakerAddedEvent(Id.Value, DateTimeOffset.UtcNow, coSpeakerId.Value));
    }

    public void RemoveCoSpeaker(SpeakerId coSpeakerId)
    {
        EnsureNotDeleted();

        if (!_coSpeakerIds.Contains(coSpeakerId))
        {
            throw new DomainException(
                $"Speaker '{coSpeakerId.Value}' is not a co-speaker of talk '{Id.Value}'."
            );
        }

        RaiseEvent(new CoSpeakerRemovedEvent(Id.Value, DateTimeOffset.UtcNow, coSpeakerId.Value));
    }

    /// <summary>Whether the speaker is on this talk, as its owner or as a co-speaker.</summary>
    public bool HasSpeaker(SpeakerId speakerId) =>
        speakerId == SpeakerId || _coSpeakerIds.Contains(speakerId);

    /// <summary>
    /// A speaker of this talk has looked at it, so what the conferences answered up to
    /// <paramref name="seenAt"/> is no longer news to them. It changes nothing about the talk itself;
    /// each speaker's latest look is kept by a projection.
    /// </summary>
    public void MarkSeen(SpeakerId speakerId, DateTimeOffset seenAt)
    {
        EnsureNotDeleted();

        if (!HasSpeaker(speakerId))
        {
            throw new DomainException(
                $"Speaker '{speakerId.Value}' is not a speaker of talk '{Id.Value}'."
            );
        }

        RaiseEvent(new TalkSeenBySpeakerEvent(Id.Value, seenAt, speakerId.Value));
    }

    /// <summary>
    /// Deleting a talk withdraws it from the speaker's own list only. Conferences keep the
    /// submissions they already registered, because those are snapshots they own — a published
    /// program must not fall apart because a speaker tidied up their talk list.
    /// </summary>
    public void Delete()
    {
        EnsureNotDeleted();

        RaiseEvent(new TalkDeletedEvent(Id.Value, DateTimeOffset.UtcNow));
    }

    public void SubmitToConference(ConferenceId conferenceId, TalkTypeId talkTypeId)
    {
        EnsureNotDeleted();

        if (_submissions.Any(s => s.ConferenceId == conferenceId))
        {
            throw new DomainException(
                $"Talk '{Id.Value}' has already been submitted to conference '{conferenceId.Value}'."
            );
        }

        RaiseEvent(
            new TalkSubmittedToConferenceEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                conferenceId.Value,
                talkTypeId.Value,
                SpeakerId.Value,
                Title.Title,
                Abstract.Content,
                _tags.Select(t => t.Tag).ToList(),
                _coSpeakerIds.Select(s => s.Value.Value).ToList()
            )
        );
    }

    /// <summary>
    /// Takes the submission to a conference back. Whether the conference's decision allows it (an
    /// accepted talk stays) is the conference's side of the story and is checked by the application
    /// layer against the submission read model; the aggregate only knows that there is a submission
    /// to take back. Afterwards the talk can be submitted to that conference again.
    /// </summary>
    public void WithdrawFromConference(ConferenceId conferenceId)
    {
        EnsureNotDeleted();

        if (_submissions.All(s => s.ConferenceId != conferenceId))
        {
            throw new DomainException(
                $"Talk '{Id.Value}' has not been submitted to conference '{conferenceId.Value}'."
            );
        }

        RaiseEvent(
            new TalkWithdrawnFromConferenceEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                conferenceId.Value
            )
        );
    }

    protected override void ApplyEvent(IDomainEvent @event)
    {
        switch (@event)
        {
            case TalkCreatedEvent e:
                Id = new TalkId(new GuidV7(e.AggregateId));
                Title = new TalkTitle(e.Title);
                Abstract = new Abstract(e.Abstract);
                SpeakerId = new SpeakerId(new GuidV7(e.SpeakerId));
                _tags.AddRange(e.Tags.Select(t => new TalkTag(t)));
                break;
            case TalkTitleEditedEvent e:
                Title = new TalkTitle(e.Title);
                break;
            case TalkAbstractEditedEvent e:
                Abstract = new Abstract(e.Abstract);
                break;
            case TalkTagAddedEvent e:
                _tags.Add(new TalkTag(e.Tag));
                break;
            case TalkTagRemovedEvent e:
                _tags.RemoveAll(t => t.Tag == e.Tag);
                break;
            case CoSpeakerAddedEvent e:
                _coSpeakerIds.Add(new SpeakerId(new GuidV7(e.CoSpeakerId)));
                break;
            case CoSpeakerRemovedEvent e:
                _coSpeakerIds.Remove(new SpeakerId(new GuidV7(e.CoSpeakerId)));
                break;
            case TalkDeletedEvent:
                IsDeleted = true;
                break;
            case TalkSubmittedToConferenceEvent e:
                _submissions.Add(
                    new TalkSubmission(
                        new ConferenceId(new GuidV7(e.ConferenceId)),
                        new TalkTypeId(new GuidV7(e.TalkTypeId)),
                        e.OccurredAt,
                        new TalkTitle(e.Title),
                        new Abstract(e.Abstract),
                        e.Tags.Select(t => new TalkTag(t)).ToList()
                    )
                );
                break;
            case TalkWithdrawnFromConferenceEvent e:
                _submissions.RemoveAll(s => s.ConferenceId.Value == (GuidV7)e.ConferenceId);
                break;
        }
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new DomainException($"Talk '{Id.Value}' has been deleted and cannot be changed.");
        }
    }
}
