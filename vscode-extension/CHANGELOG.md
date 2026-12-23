# Changelog

## Unreleased

- Bundle the canonical Expressif TextMate grammar for immediate lexical highlighting while retaining language-server semantic highlighting.

- Add **Format Document** to the Explorer context menu for `.expressif` and `.expr` files.
- Add **Expressif File** to VS Code's **New File...** picker.
- Open evaluation results as reusable read-only editor documents beside the Expressif script.
- Include public aggregations in function completion, hover, signature help, and diagnostics.
- Add persistent compact/pretty evaluation output settings with configurable pretty indentation.
- Highlight deprecated implicit tuple binding and offer safe migrations to `~function` or `function~`.
- Support completion, hover, semantic highlighting, and callable-aware actions for explicit tuple-binding shorthand.
- Validate tuple-binding targets and known tuple shapes, filter shorthand completion to eligible callables, and explain directional tuple mapping in hover and signature help.
- Prompt for `.expressif` or `.json` output and serialize evaluation results in the selected format.
- Add `Ctrl+Enter` for quick reruns with the last selected input and output format, and use
  `Ctrl+Shift+Enter` to choose new options.
- Add a Quick Pick for choosing the input source before evaluating an expression, including the active JSON/CSV editor while retaining the most recently active Expressif expression.
- Add a command to run the selected expression or active document, prompting for input only when required.
- Enable VS Code's line-comment and block-comment commands for Expressif files.

## 0.1.0

- Register `.expressif` files and launch the bundled Expressif language server over stdio.
