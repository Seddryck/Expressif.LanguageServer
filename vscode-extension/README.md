# Expressif Language Support for VS Code

This extension is a thin client for `Expressif.LanguageServer`. It registers `.expressif` files and forwards editor activity to the server over the Language Server Protocol. Parsing and language-aware features remain in the server. The bundled TextMate grammar provides immediate lexical highlighting in both supported file types, and the server's semantic tokens refine the highlighting once available.

Create an untitled Expressif document by choosing **Expressif File** from VS Code's **New File...** picker, or create a file whose name ends in `.expressif` or `.expr`.

Right-click an `.expressif` or `.expr` file in the Explorer and choose **Format Document** to open and format it with the language server. In an open Expressif editor, VS Code's standard **Format Document** command uses the same formatter.

## Run an expression

Press `Ctrl+Shift+Enter` (`Cmd+Shift+Enter` on macOS), use the play button in the editor title, or run **Expressif: Run Expression** from the Command Palette. The command evaluates the current selection, or the whole document when nothing is selected. Before evaluation, choose whether to use no input, enter a literal, select a JSON or CSV file, use an open JSON/CSV editor or its current selection, or reuse the previous input. Then choose `.expressif` or `.json` for the result representation. To use the active JSON/CSV editor, select the expression once, focus the JSON/CSV editor, and invoke the command from the Command Palette; the extension remembers the most recently active Expressif editor. Results open in a read-only editor beside the Expressif script. Re-running the same script with the same output format refreshes that result editor.

## Tuple binding migrations

The language server highlights deprecated implicit callable binding in `adjacent`, `chunk-while`,
`map-over`, and `map-with`. When the resolved runtime binding proves the migration safe, use the
editor's Quick Fix action to convert the callable to explicit `~function` or `function~` syntax.
The diagnostic targets only the affected callable; the operator and callable themselves remain supported.

Press `Ctrl+Enter` (`Cmd+Enter` on macOS), or run **Expressif: Run Expression with Last Input and Output**, to evaluate with the most recently selected input and output format. If either selection has not yet been made in the current VS Code session, the extension prompts only for the missing choice.

Evaluation results use compact rendering by default. Open VS Code Settings (`Ctrl+,` or `Cmd+,`), search for `Expressif Output`, and choose **compact** or **pretty**. In pretty mode, set **Expressif › Output: Indent** to the number of spaces per indentation level. You can make the same change in `settings.json`:

```json
{
  "expressif.output.formatting": "pretty",
  "expressif.output.indent": 4
}
```

Change `pretty` to `compact` for single-line results; `expressif.output.indent` is ignored in compact mode. Changes apply to the next evaluation without reloading VS Code.

## Development

Prerequisites are Node.js, npm, the .NET 10 SDK, and VS Code.

```powershell
cd vscode-extension
npm install
npm run compile
```

Open the repository in VS Code and press **F5**. The extension development host uses the server path configured in `expressif.languageServer.path`. For an unpackaged development run, first publish the server with:

```powershell
node ./scripts/publish-server.mjs
```

Open a `.expressif` file in the development host to activate the extension. Server stderr and language-client traces are available in **View > Output > Expressif Language Server**. Set `expressifLanguageServer.trace.server` to `messages` or `verbose` for LSP tracing.

## Bundled TextMate grammar

The grammar is the canonical generated Expressif release asset
[`expressif-syntax-2.93.0-textmate.json`](https://github.com/Seddryck/Expressif/releases/download/v2.93.0/expressif-syntax-2.93.0-textmate.json)
from Expressif v2.93.0. Its source, version and SHA-256 are recorded in
`scripts/textmate-source.json`. The grammar uses the `source.expressif` scope
and is bundled byte-for-byte in `syntaxes/expressif.tmLanguage.json`. It
provides coloring before the language server starts or when it is unavailable.

When advancing the Expressif dependency to a release with a new grammar, use
the generated asset from that release:

1. Download the matching release asset with `gh release download --repo Seddryck/Expressif <tag> --pattern 'expressif-syntax-*-textmate.json'`.
2. Verify its SHA-256 against the asset digest from `gh release view <tag> --repo Seddryck/Expressif --json assets`.
3. Replace `syntaxes/expressif.tmLanguage.json` with that exact file and update the
   release, asset and SHA-256 in `scripts/textmate-source.json`.
4. Run `npm run test:grammar` and `npm run package`. Packaging also checks the
   grammar in the final VSIX.

Do not reformat the generated grammar; the validation checks the published bytes.

## Package and install

Run the following from this directory:

```powershell
npm install
npm run package
code --install-extension ./artifacts/expressif-language-support.vsix
```

Packaging publishes a self-contained server for the operating system and architecture on which the command runs, then embeds it in the VSIX. Build the VSIX on each target platform. A locally installed package therefore requires neither the .NET runtime nor a separate server installation.

To use a separately installed server, set `expressif.languageServer.path` to its absolute executable path and reload VS Code.
