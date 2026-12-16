using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application.GetAllConferences;

/// <param name="Status">Only conferences in this status; all visible conferences when omitted.</param>
/// <param name="AcceptingSubmissions">
/// Only conferences a talk can be submitted to right now: call for speakers open and submission
/// deadline not yet passed.
/// </param>
public record GetAllConferencesQuery(
    PageRequest PageRequest,
    ConferenceStatus? Status = null,
    bool AcceptingSubmissions = false
);
