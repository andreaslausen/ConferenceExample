using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.MarkTalksSeen;

/// <summary>
/// The speaker has looked at their talks (the list, or one talk): what the conference decided or
/// scheduled up to now is no longer news. An id that is not one of the speaker's talks (unknown,
/// deleted, someone else's) is skipped without a word, so the answer reveals nothing about it.
/// </summary>
public class MarkTalksSeenCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    TimeProvider timeProvider
) : IMarkTalksSeenCommandHandler
{
    /// <summary>One page of "my talks" at most (<c>PageRequest.MaxPageSize</c>).</summary>
    public const int MaxTalks = 100;

    public async Task<Result> Handle(MarkTalksSeenCommand command)
    {
        if (command.TalkIds.Count > MaxTalks)
        {
            throw new ArgumentException(
                $"At most {MaxTalks} talks can be marked as seen at once.",
                nameof(command)
            );
        }

        var speakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (speakerIdResult.IsFailure)
        {
            return speakerIdResult.Error;
        }

        var speakerId = speakerIdResult.Value;
        var seenAt = timeProvider.GetUtcNow();

        foreach (var id in command.TalkIds.Distinct())
        {
            var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(id)));
            if (talkResult.IsFailure)
            {
                continue;
            }

            var talk = talkResult.Value;
            if (talk.IsDeleted || !talk.HasSpeaker(speakerId))
            {
                continue;
            }

            talk.MarkSeen(speakerId, seenAt);
            await talkRepository.Save(talk);
        }

        return Result.Success();
    }
}
