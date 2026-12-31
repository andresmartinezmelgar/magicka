import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';

const css=readFileSync(new URL('../web/style.css',import.meta.url),'utf8');
const selectorBody=(selector,source=css)=>{
  const escaped=selector.replace(/[.*+?^${}()|[\]\\]/g,'\\$&');
  return Array.from(source.matchAll(new RegExp(escaped+'\\s*\\{([^{}]*)\\}','g')),m=>m[1]).join(';');
};

test('la etiqueta accesible de una tabla ancha no se posiciona fuera de su propio scroll',()=>{
  const table=selectorBody('.table-scroll');
  assert.match(table,/position:relative/);
  assert.match(table,/max-width:100%/);
  assert.match(table,/overflow-x:auto/);
  const hidden=selectorBody('.sr-only');
  assert.match(hidden,/position:absolute/);
  assert.match(hidden,/inset:0 auto auto 0/);
  assert.match(hidden,/width:1px/);
  assert.match(hidden,/overflow:hidden/);
});

test('el modo móvil ocupa el viewport completo y contiene las tablas y cuadrículas',()=>{
  const mobile=css.split('/* Prevent content wider than the phone')[1];
  assert.ok(mobile);
  assert.match(mobile,/@media\(max-width:600px\)/);
  assert.match(selectorBody('html',mobile),/overflow-x:clip/);
  assert.match(selectorBody('.shell,.workspace,main,#content',mobile),/width:100%;min-width:0;max-width:100%/);
  assert.match(selectorBody('.grid-main,.grid-half,.session-grid',mobile),/grid-template-columns:minmax\(0,1fr\)/);
  assert.match(selectorBody('.sidebar nav',mobile),/overflow-x:auto/);
  assert.match(selectorBody('.select-wrap,.select-wrap select',mobile),/min-width:0;max-width:100%/);
});


test('una acción con texto conserva el rótulo, admite varias líneas y no supera su caja',()=>{
  const html=readFileSync(new URL('../web/index.html',import.meta.url),'utf8');
  assert.match(html,/<span class="button-label">Exportar CSV<\/span>/);
  assert.match(selectorBody('.button'),/white-space:normal/);
  assert.match(selectorBody('.button'),/overflow-wrap:anywhere/);
  assert.match(selectorBody('.button'),/max-width:100%/);
  assert.match(selectorBody('.button'),/height:auto/);
  assert.doesNotMatch(selectorBody('.page-heading>.button'),/font-size:0(?:;|$)/);
});
