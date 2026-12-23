import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import yauzl from 'yauzl';

const extensionDirectory = fileURLToPath(new URL('../', import.meta.url));
const provenance = JSON.parse(readFileSync(new URL('./textmate-source.json', import.meta.url), 'utf8'));
export const grammarPath = 'syntaxes/expressif.tmLanguage.json';
const grammarScope = 'source.expressif';
const archiveManifestPath = 'extension/package.json';
const archiveGrammarPath = 'extension/' + grammarPath;

export function validateManifestAndGrammar(manifest, grammarBytes) {
  const language = manifest.contributes?.languages?.find(entry => entry.id === 'expressif');
  assert.ok(language, 'The Expressif language is missing from the manifest.');
  assert.ok(language.extensions.includes('.expr') && language.extensions.includes('.expressif'),
    'Both Expressif file associations must remain registered.');

  const grammar = manifest.contributes?.grammars?.find(entry => entry.language === 'expressif');
  assert.ok(grammar, 'The Expressif TextMate grammar contribution is missing.');
  assert.equal(grammar.scopeName, grammarScope, 'The manifest grammar scope is incorrect.');
  assert.equal(grammar.path, './' + grammarPath, 'The manifest grammar path is incorrect.');
  assert.ok(manifest.files?.includes(grammarPath), 'The files allowlist omits the grammar.');
  assert.ok(Buffer.isBuffer(grammarBytes), 'The grammar file is missing.');

  const parsed = JSON.parse(grammarBytes.toString('utf8'));
  assert.equal(parsed.scopeName, grammarScope, 'The grammar scope is incorrect.');

  const digest = createHash('sha256').update(grammarBytes).digest('hex');
  assert.equal(digest, provenance.sha256,
    'The grammar must be byte-for-byte identical to the documented Expressif release asset.');
}

export function validateArchivedGrammar(entries) {
  const manifest = entries.get(archiveManifestPath);
  assert.ok(manifest, 'The VSIX package manifest is missing.');
  const grammar = entries.get(archiveGrammarPath);
  assert.ok(grammar, 'The VSIX does not contain the Expressif TextMate grammar.');
  validateManifestAndGrammar(JSON.parse(manifest.toString('utf8')), grammar);
}

function readArchiveEntries(file) {
  return new Promise((resolve, reject) => {
    yauzl.open(file, { lazyEntries: true }, (error, zip) => {
      if (error) {
        reject(error);
        return;
      }

      const entries = new Map();
      const wanted = new Set([archiveManifestPath, archiveGrammarPath]);
      function fail(error) {
        zip.close();
        reject(error);
      }

      zip.on('error', fail);
      zip.on('end', () => resolve(entries));
      zip.on('entry', entry => {
        if (!wanted.has(entry.fileName)) {
          zip.readEntry();
          return;
        }
        if (entries.has(entry.fileName)) {
          fail(new Error("Duplicate VSIX entry: " + entry.fileName));
          return;
        }
        zip.openReadStream(entry, (error, stream) => {
          if (error) {
            fail(error);
            return;
          }
          const chunks = [];
          stream.on('error', fail);
          stream.on('data', chunk => chunks.push(chunk));
          stream.on('end', () => {
            entries.set(entry.fileName, Buffer.concat(chunks));
            zip.readEntry();
          });
        });
      });
      zip.readEntry();
    });
  });
}

async function main() {
  const args = process.argv.slice(2);
  assert.ok(args.length === 0 || (args.length === 2 && args[0] === '--vsix'),
    'Usage: node validate-grammar.mjs [--vsix <package.vsix>]');

  const manifest = JSON.parse(readFileSync(path.join(extensionDirectory, 'package.json'), 'utf8'));
  const grammar = readFileSync(path.join(extensionDirectory, grammarPath));
  validateManifestAndGrammar(manifest, grammar);

  if (args.length) {
    validateArchivedGrammar(await readArchiveEntries(path.resolve(args[1])));
    console.log("Verified bundled Expressif grammar in " + args[1]);
  } else {
    console.log("Verified canonical TextMate grammar from Expressif " + provenance.release);
  }
}

if (process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url) {
  await main();
}
