using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.MarkTalksSeen;

/// <summary>
/// The speaker has looked at their talks (the list, or one talk): what the conference decided or
/// scheduled up to now is no longer news. The state belongs to the speaker alone, so a talk id that
/// is not theirs only leaves a note nobody reads; it is not checked.
/// </summary>
public class MarkTalksSeenCommandHandler(
    ITalkSeenStore seenStore,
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

        var talkIds = command.TalkIds.Distinct().Select(id => new TalkId(new GuidV7(id))).ToList();

        await seenStore.MarkSeen(speakerIdResult.Value, talkIds, timeProvider.GetUtcNow());

        return Result.Success();
    }
}
