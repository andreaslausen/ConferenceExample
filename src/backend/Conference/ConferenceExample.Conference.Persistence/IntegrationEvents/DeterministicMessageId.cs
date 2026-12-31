using System.Security.Cryptography;
using System.Text;
using ConferenceExample.Conference.Domain.Extensions;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents;

/// <summary>
/// An id that is the same every time it is derived from the same parts, so that publishing a
/// message again (see <see cref="ConferenceExample.EventStore.IIntegrationEventPublisher"/>) does
/// nothing.
/// </summary>
internal static class DeterministicMessageId
{
    public static Guid From(params object[] parts)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(':', parts)));
        return Convert.ToHexString(hash.AsSpan(0, 16)).ToGuid();
    }
}
