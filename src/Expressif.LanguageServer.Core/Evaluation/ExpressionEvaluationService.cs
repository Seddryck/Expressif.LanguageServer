using Expressif.Hosting;
using Expressif.Serialization;
using Expressif.Values.Formatting;

namespace Expressif.LanguageServer.Core.Evaluation;

public sealed class ExpressionEvaluationService : IExpressionEvaluationService
{
    public ExpressionEvaluationResult Evaluate(
        string expression,
        string? input = null,
        EvaluationInputFormat inputFormat = EvaluationInputFormat.Literal,
        EvaluationOutputFormat outputFormat = EvaluationOutputFormat.Expressif,
        EvaluationOutputOptions? outputOptions = null)
        => EvaluateCore(
            expression,
            input is null ? null : () => EvaluationInputParser.Parse(input, inputFormat),
            outputFormat,
            outputOptions);

    public ExpressionEvaluationResult EvaluateMany(
        string expression,
        IReadOnlyList<string> inputs,
        EvaluationInputFormat inputFormat,
        EvaluationOutputFormat outputFormat = EvaluationOutputFormat.Expressif,
        EvaluationOutputOptions? outputOptions = null)
        => EvaluateCore(
            expression,
            () => EvaluationInputParser.ParseMany(inputs, inputFormat),
            outputFormat,
            outputOptions);

    private static ExpressionEvaluationResult EvaluateCore(
        string expression,
        Func<object?>? readInput,
        EvaluationOutputFormat outputFormat,
        EvaluationOutputOptions? outputOptions)
    {
        if (string.IsNullOrWhiteSpace(expression))
            return ExpressionEvaluationResult.Failure("The expression is empty.");

        try
        {
            outputOptions ??= new EvaluationOutputOptions();
            if (readInput is null)
            {
                var closedResult = ExpressifEnvironment.Default.CreateClosedExpression(expression).Evaluate(null);
                return ExpressionEvaluationResult.Success(Serialize(closedResult, outputFormat, outputOptions));
            }

            var value = readInput();
            var result = ExpressifEnvironment.Default.CreateExpression(expression).Evaluate(value);
            return ExpressionEvaluationResult.Success(Serialize(result, outputFormat, outputOptions));
        }
        catch (ExpressionRequiresInputException)
        {
            return ExpressionEvaluationResult.InputRequired();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return ExpressionEvaluationResult.Failure(exception.Message);
        }
    }

    private static string Serialize(
        object? value,
        EvaluationOutputFormat outputFormat,
        EvaluationOutputOptions outputOptions)
    {
        var serializationFormat = outputFormat switch
        {
            EvaluationOutputFormat.Expressif => ValueSerializationFormat.Raw,
            EvaluationOutputFormat.Json => ValueSerializationFormat.Json,
            _ => throw new ArgumentOutOfRangeException(nameof(outputFormat), outputFormat, "Unknown evaluation output format."),
        };
        var valueFormat = outputOptions.Formatting switch
        {
            EvaluationOutputFormatting.Compact => ValueFormat.Compact,
            EvaluationOutputFormatting.Pretty => ValueFormat.Pretty,
            _ => throw new ArgumentOutOfRangeException(nameof(outputOptions), outputOptions, "Unknown evaluation output formatting."),
        };
        var indent = outputOptions.Formatting == EvaluationOutputFormatting.Pretty
            ? new string(' ', outputOptions.Indent)
            : string.Empty;
        return ValueSerializers.Resolve(serializationFormat).Serialize(value, valueFormat, indent);
    }
}
