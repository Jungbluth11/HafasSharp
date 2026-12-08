namespace HafasSharp.Lib;

/// <summary>Helpers for extending parser delegates in provider profiles.</summary>
public static class ProfileHooks
{
    /// <summary>Runs a provider hook after the existing parser and passes it the parsed result.</summary>
    /// <typeparam name="TContext">The parser input type.</typeparam>
    /// <typeparam name="TResult">The result type shared by the parser and the hook.</typeparam>
    /// <param name="existingParser">The parser to invoke first.</param>
    /// <param name="providerParser">The hook that receives the context and the result of the first parser.</param>
    /// <returns>A delegate that returns the provider hook's result.</returns>
    public static Func<TContext, TResult> Compose<TContext, TResult>(
        Func<TContext, TResult> existingParser,
        Func<TContext, TResult, TResult> providerParser)
    {
        ArgumentNullException.ThrowIfNull(existingParser);
        ArgumentNullException.ThrowIfNull(providerParser);

        return context => providerParser(context, existingParser(context));
    }
}