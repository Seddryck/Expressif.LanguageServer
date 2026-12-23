import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { grammarPath, validateArchivedGrammar, validateManifestAndGrammar } from './validate-grammar.mjs';

const manifest = JSON.parse(readFileSync(new URL('../package.json', import.meta.url), 'utf8'));
const grammar = readFileSync(new URL('../' + grammarPath, import.meta.url));

test('canonical release grammar is registered and included in the allowlist', () => {
  validateManifestAndGrammar(manifest, grammar);
});

test('rejects missing and malformed grammars', () => {
  assert.throws(() => validateManifestAndGrammar(manifest, undefined), /grammar file is missing/);
  assert.throws(() => validateManifestAndGrammar(manifest, Buffer.from('{')), SyntaxError);
});

test('rejects an incorrect grammar scope or altered canonical bytes', () => {
  assert.throws(() => validateManifestAndGrammar(manifest, Buffer.from('{"scopeName":"source.wrong"}')),
    /grammar scope is incorrect/);
  assert.throws(() => validateManifestAndGrammar(manifest, Buffer.concat([grammar, Buffer.from(' ')])),
    /byte-for-byte identical/);
});

test('requires a valid manifest contribution and explicit package inclusion', () => {
  const wrongScope = structuredClone(manifest);
  wrongScope.contributes.grammars[0].scopeName = 'source.wrong';
  assert.throws(() => validateManifestAndGrammar(wrongScope, grammar), /manifest grammar scope/);

  const wrongPath = structuredClone(manifest);
  wrongPath.contributes.grammars[0].path = './missing.json';
  assert.throws(() => validateManifestAndGrammar(wrongPath, grammar), /manifest grammar path/);

  const omitted = structuredClone(manifest);
  omitted.files = omitted.files.filter(file => file !== grammarPath);
  assert.throws(() => validateManifestAndGrammar(omitted, grammar), /allowlist omits/);
});

test('requires the grammar and matching manifest in the packaged VSIX', () => {
  const entries = new Map([['extension/package.json', Buffer.from(JSON.stringify(manifest))]]);
  assert.throws(() => validateArchivedGrammar(entries), /VSIX does not contain/);
  entries.set('extension/' + grammarPath, grammar);
  validateArchivedGrammar(entries);
});
