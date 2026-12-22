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
/// The owner can invite up to <see cref="MaxCoSpeakers"/> co-speakers (pending invitations count). A
/// speaker becomes a co-speaker only by accepting the invitation; until then they are not part of
/// the talk, so a submission never names them. Which speakers may do what is an authorization
/// question for the application layer; the aggregate enforces only the rules about the
/// invitations and the co-speaker list itself.
/// </summary>
public class Talk : AggregateRoot
{
    public const int MaxCoSpeakers = 3;

    private readonly List<TalkTag> _tags = [];
    private readonly List<SpeakerId> _coSpeakerIds = [];
    private readonly List<SpeakerId> _invitedSpeakerIds = [];
    private readonly List<TalkSubmission> _submissions = [];

    public TalkId Id { get; private set; } = null!;
    public TalkTitle Title { get; private set; } = null!;
    public Abstract Abstract { get; private set; } = null!;
    public SpeakerId SpeakerId { get; private set; } = null!;
    public bool IsDeleted { get; private set; }
    public IReadOnlyList<SpeakerId> CoSpeakerIds => _coSpeakerIds;

    /// <summary>Speakers who were invited as co-speaker and have not answered yet.</summary>
    public IReadOnlyList<SpeakerId> InvitedSpeakerIds => _invitedSpeakerIds;

    /// <summary>Optional language, level and notes for the organizer.</summary>
    public TalkDetails Details { get; private set; } = TalkDetails.None;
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
        SpeakerId speakerId,
        TalkDetails? details = null
    )
    {
        details ??= TalkDetails.None;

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
                tags.Select(t => t.Tag).ToList(),
                details.Language?.ToString(),
                details.Level?.ToString(),
                details.Notes?.Value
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

    /// <summary>Replaces language, level and notes for the organizer as a whole.</summary>
    public void EditDetails(TalkDetails details)
    {
        EnsureNotDeleted();

        RaiseEvent(
            new TalkDetailsEditedEvent(
                Id.Value,
                DateTimeOffset.UtcNow,
                details.Language?.ToString(),
                details.Level?.ToString(),
                details.Notes?.Value
            )
        );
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

    /// <summary>
    /// Invites another speaker to be a co-speaker. The speaker is not a co-speaker before they
    /// accept (<see cref="AcceptCoSpeakerInvitation"/>). Pending invitations count towards
    /// <see cref="MaxCoSpeakers"/>.
    /// </summary>
    public void InviteCoSpeaker(SpeakerId coSpeakerId)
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

        if (_invitedSpeakerIds.Contains(coSpeakerId))
        {
            throw new DomainException(
                $"Speaker '{coSpeakerId.Value}' has already been invited to talk '{Id.Value}'."
            );
        }

        if (_coSpeakerIds.Count + _invitedSpeakerIds.Count >= MaxCoSpeakers)
        {
            throw new DomainException(
                $"Talk '{Id.Value}' already has the maximum of {MaxCoSpeakers} co-speakers and invitations."
            );
        }

        RaiseEvent(new CoSpeakerInvitedEvent(Id.Value, DateTimeOffset.UtcNow, coSpeakerId.Value));
    }

    /// <summary>
    /// The invited speaker agrees: they become a co-speaker. This is the same <c>CoSpeakerAddedEvent</c>
    /// that co-speakers were added with before invitations existed, so older talks read the same.
    /// </summary>
    public void AcceptCoSpeakerInvitation(SpeakerId coSpeakerId)
    {
        EnsureNotDeleted();
        EnsureInvited(coSpeakerId);

        RaiseEvent(new CoSpeakerAddedEvent(Id.Value, DateTimeOffset.UtcNow, coSpeakerId.Value));
    }

    /// <summary>The invited speaker refuses; the invitation is gone and the place is free again.</summary>
    public void DeclineCoSpeakerInvitation(SpeakerId coSpeakerId)
    {
        EnsureNotDeleted();
        EnsureInvited(coSpeakerId);

        RaiseEvent(
            new CoSpeakerInvitationDeclinedEvent(Id.Value, DateTimeOffset.UtcNow, coSpeakerId.Value)
        );
    }

    /// <summary>
    /// Takes a co-speaker off the talk, or withdraws an invitation that has not been answered yet.
    /// </summary>
    public void RemoveCoSpeaker(SpeakerId coSpeakerId)
    {
        EnsureNotDeleted();

        if (_invitedSpeakerIds.Contains(coSpeakerId))
        {
            RaiseEvent(
                new CoSpeakerInvitationWithdrawnEvent(
                    Id.Value,
                    DateTimeOffset.UtcNow,
                    coSpeakerId.Value
                )
            );
            return;
        }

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

    private void EnsureInvited(SpeakerId coSpeakerId)
    {
        if (!_invitedSpeakerIds.Contains(coSpeakerId))
        {
            throw new DomainException(
                $"Speaker '{coSpeakerId.Value}' has not been invited to talk '{Id.Value}'."
            );
        }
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
                _coSpeakerIds.Select(s => s.Value.Value).ToList(),
                Details.Language?.ToString(),
                Details.Level?.ToString(),
                Details.Notes?.Value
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
                Details = TalkDetails.FromOptional(e.Language, e.Level, e.OrganizerNotes);
                break;
            case TalkDetailsEditedEvent e:
                Details = TalkDetails.FromOptional(e.Language, e.Level, e.OrganizerNotes);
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
            case CoSpeakerInvitedEvent e:
                _invitedSpeakerIds.Add(new SpeakerId(new GuidV7(e.CoSpeakerId)));
                break;
            case CoSpeakerInvitationDeclinedEvent e:
                _invitedSpeakerIds.Remove(new SpeakerId(new GuidV7(e.CoSpeakerId)));
                break;
            case CoSpeakerInvitationWithdrawnEvent e:
                _invitedSpeakerIds.Remove(new SpeakerId(new GuidV7(e.CoSpeakerId)));
                break;
            case CoSpeakerAddedEvent e:
                // Also the answer to an invitation; events from before invitations existed have none.
                _invitedSpeakerIds.Remove(new SpeakerId(new GuidV7(e.CoSpeakerId)));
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
