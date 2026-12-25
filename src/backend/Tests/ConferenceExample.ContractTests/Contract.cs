namespace ConferenceExample.ContractTests;

/// <summary>One context's declaration of an integration event.</summary>
internal sealed record Contract(string Context, Type Type, string EventType);
