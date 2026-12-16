namespace ConferenceExample.Conference.Domain;

/// <summary>
/// Common shape of every handler: one input (command, query or event) and exactly one
/// <c>Handle</c> method. Each handler still gets its own <c>I{Name}Handler</c> interface that
/// extends this one, so it can be injected and subscribed without ambiguity.
/// </summary>
public interface IHandler<in TInput, TOutput>
{
    Task<TOutput> Handle(TInput input);
}

/// <summary>
/// A handler without a result, e.g. an event handler that updates a projection.
/// </summary>
public interface IHandler<in TInput>
{
    Task Handle(TInput input);
}
