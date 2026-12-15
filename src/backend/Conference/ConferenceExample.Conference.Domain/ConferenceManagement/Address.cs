namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public record Address(
    string? Street,
    string? City,
    string? State,
    string? PostalCode,
    string? Country
);
