using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application.GetAllConferences;

/// <param name="Status">Only conferences in this status; all visible conferences when omitted.</param>
public record GetAllConferencesQuery(PageRequest PageRequest, ConferenceStatus? Status = null);
