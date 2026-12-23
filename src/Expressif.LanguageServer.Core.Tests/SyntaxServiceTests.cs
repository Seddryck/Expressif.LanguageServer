using Expressif.LanguageServer.Core.Syntax;
using Expressif.Syntax;
using NUnit.Framework;

namespace Expressif.LanguageServer.Core.Tests;

[TestFixture]
public sealed class SyntaxServiceTests
{
    private readonly SyntaxService service = new();

    [Test]
    public void Parse_ValidExpression_ReturnsSyntaxTree()
    {
        var result = service.Parse(".name | upper");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.SyntaxTree, Is.Not.Null);
            Assert.That(result.SyntaxDocument, Is.Not.Null);
            Assert.That(result.Errors, Is.Empty);
        });
    }

    [Test]
    public void Parse_Comments_ReturnsLosslessSyntaxDocument()
    {
        const string text = "// source\n.name /* projected field */ | upper";

        var result = service.Parse(text);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.SyntaxDocument!.Text, Is.EqualTo(text));
            Assert.That(result.SyntaxDocument.Comments.Select(comment => comment.Text),
                Is.EqualTo(new[] { "// source", "/* projected field */" }));
        });
    }

    [Test]
    public void Parse_UnknownFunctionName_ReturnsNoSyntaxErrors()
    {
        var result = service.Parse("this-function-does-not-exist(1)");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Errors, Is.Empty);
        });
    }

    [Test]
    public void Parse_GroupingMapPipeline_ReturnsAuthoredSyntaxTreeAndOffsets()
    {
        const string text = "@items\n|#> sort";

        var result = service.Parse(text);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.SyntaxTree!.Span.Length, Is.EqualTo(text.Length));
            Assert.That(result.SyntaxDocument!.Text, Is.EqualTo(text));
            Assert.That(((ClosedExpressionSyntax)result.SyntaxTree).Pipeline.Single(),
                Is.TypeOf<GroupingMapShorthandSyntax>());
            Assert.That(result.Errors, Is.Empty);
        });
    }

    [TestCase("")]
    [TestCase("// |#> comment only")]
    [TestCase("%define normalize = trim;")]
    public void Parse_DocumentWithoutEntry_DoesNotRequireAnExpression(string text)
    {
        var result = service.Parse(text);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.SyntaxTree, Is.Null);
            Assert.That(result.SyntaxDocument!.Text, Is.EqualTo(text));
        });
    }

    [Test]
    public void Parse_MalformedGroupingMap_PreservesAuthoredErrorsAndText()
    {
        const string text = "suffix(\"|#>\") |#>";
        var result = service.Parse(text);
        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.SyntaxDocument, Is.Null);
            Assert.That(result.Errors, Is.Not.Empty);
        });
    }

    [Test]
    public void Parse_InvalidExpression_ReturnsSyntaxErrors()
    {
        var result = service.Parse("upper(");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.SyntaxTree, Is.Null);
            Assert.That(result.Errors, Is.Not.Empty);
        });
    }
}
