using Expressif.Introspection;
using Expressif.Library.Composition;

namespace Expressif.LanguageServer.Core.Functions;

public sealed class ExpressifFunctionCatalog : IFunctionCatalog
{
    public IReadOnlyList<FunctionMetadata> Functions { get; } = CreateFunctions();

    private static IReadOnlyList<FunctionMetadata> CreateFunctions()
    {
        var functions = ExpressifIntrospection.Functions.Describe()
            .Where(function => function.IsPublic)
            .SelectMany(CreateFunctionMetadata);

        var predicates = ExpressifIntrospection.Predicates
            .Describe()
            .Where(predicate => predicate.IsPublic)
            .Select(predicate => new FunctionMetadata(
                predicate.Name,
                predicate.Aliases.Order(StringComparer.OrdinalIgnoreCase).ToArray(),
                predicate.Parameters.Select(parameter => CreateParameterMetadata(
                    predicate.ImplementationType,
                    parameter)).ToArray(),
                predicate.Summary,
                predicate.Scope,
                ImplementationType: predicate.ImplementationType,
                TupleBindingSignatures: predicate.Signatures
                    .Select(CreateTupleBindingSignatureMetadata)
                    .ToArray()))
            .ToArray();

        return functions
            .Concat(predicates)
            .OrderBy(function => function.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<FunctionMetadata> CreateFunctionMetadata(FunctionInfo function)
    {
        var aliases = function.Aliases
            .Except(function.DeprecatedAliases.Select(alias => alias.Name), StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var metadata = new FunctionMetadata(
            function.Name,
            aliases,
            function.Parameters.Select(parameter => CreateParameterMetadata(
                function.ImplementationType,
                parameter)).ToArray(),
            function.Summary,
            function.Scope,
            function.Deprecated,
            function.Replacement,
            function.Sunset,
            function.ReplacementIsEquivalent,
            function.ImplementationType,
            function.Signatures.Select(CreateTupleBindingSignatureMetadata).ToArray());
        yield return metadata;

        foreach (var alias in function.DeprecatedAliases)
            yield return metadata with
            {
                Name = alias.Name,
                Aliases = [],
                Deprecated = true,
                Replacement = alias.Replacement,
                Sunset = alias.Sunset,
                SafeDirectReplacement = alias.ReplacementIsEquivalent
            };
    }

    private static TupleBindingSignatureMetadata CreateTupleBindingSignatureMetadata(
        TupleBindingInfo signature) => new(
            signature.SupportsTupleBinding,
            signature.Variadic,
            signature.MinimumArguments,
            signature.MaximumArguments);

    private static FunctionParameterMetadata CreateParameterMetadata(
        Type implementationType,
        ParameterInfo parameter)
    {
        var optional = parameter.Optional || IsOmittedFromConstructorOverload(implementationType, parameter.Name);
        return new FunctionParameterMetadata(
            parameter.Name,
            optional,
            parameter.Summary,
            parameter.Variadic,
            optional ? 0 : parameter.MinimumCardinality);
    }

    private static bool IsOmittedFromConstructorOverload(Type implementationType, string parameterName)
    {
        var constructorParameterNames = implementationType
            .GetConstructors()
            .Select(constructor => constructor.GetParameters()
                .Select(parameter => parameter.Name)
                .ToHashSet(StringComparer.Ordinal))
            .ToArray();

        return constructorParameterNames.Any(names => names.Contains(parameterName)) &&
               constructorParameterNames.Any(names => !names.Contains(parameterName));
    }
}
