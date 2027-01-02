'use strict';
// The token arrives after the # of the address. It is kept for this tab only, and removed from what the address bar shows.
const fragment = location.hash.slice(1);
if (/^[0-9a-f]{64}$/.test(fragment)) {
  sessionStorage.setItem('token', fragment);
  history.replaceState(null, '', '/');
}
const token = sessionStorage.getItem('token') ?? '';
const $ = id => document.getElementById(id);
const words = { Passed: 'Done', Missed: 'Not yet', Todo: 'To do', Skipped: 'Skipped', Waiting: 'Waiting' };
let lab = null;      // what the server last said about the open lab
let busy = false;
let watching = null; // stops the wait for a save when another lab is opened

async function ask(method, path, signal, body) {
  let answer;
  const headers = { 'X-Lab-Token': token };
  if (body) headers['Content-Type'] = 'application/json';
  try { answer = await fetch('/api/labs' + path, { method, signal, headers, body: body && JSON.stringify(body) }); }
  catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new Error('The lab kit does not answer. Run lab serve again, and open the new address.');
  }
  const result = await answer.json();
  if (!answer.ok) throw new Error(result.message);
  return result;
}

function make(tag, text, className) {
  const element = document.createElement(tag);
  if (text != null) element.textContent = text; // never as HTML: learners' programs print anything
  if (className) element.className = className;
  return element;
}

function state(row) {
  return row.done ? 'done' : row.started ? `${row.passed} of ${row.steps} steps` : `${row.minutes} min`;
}

async function list() {
  const rows = await ask('GET', '');
  const done = rows.filter(r => r.done).length;
  $('course-progress').textContent = `${done} of ${rows.length} labs done`;
  $('course-bar').max = rows.length;
  $('course-bar').value = done;
  // Changing the text of the links in place keeps the keyboard focus where it is.
  for (const [i, row] of rows.entries()) {
    let link = $('labs').children[i]?.firstChild;
    if (!link) {
      link = make('a');
      link.href = '#' + row.name;
      link.append(make('span', row.title + (row.refresher ? ' (refresher)' : '')), make('small'));
      const item = make('li');
      item.append(link);
      $('labs').append(item);
    }
    link.lastChild.textContent = state(row);
    if (row.name === lab?.lab.name) link.setAttribute('aria-current', 'page'); else link.removeAttribute('aria-current');
  }
  return rows;
}

function showLab() {
  const { lab: row, step, stepTitles } = lab;
  document.querySelector('main').hidden = false;
  document.title = `${row.title}: labs`;
  $('title').textContent = row.title;
  $('lab-progress').textContent = row.done ? 'This lab is done.' : `${row.passed} of ${row.steps} steps done, about ${row.minutes} minutes`;
  $('instruction').textContent = !row.started ? 'Ready to start?' : step ? `${lab.challenge ? 'Challenge' : `Step ${step} of ${row.steps}`}: ${stepTitles[step - 1]}` : 'Every step is done';
  $('text').textContent = !row.started ? `You get starter files in your own folder, and ${row.steps} steps.` : lab.instruction ?? 'Close the files and explain aloud what you built. Then choose the next lab.';
  $('file').hidden = !lab.file;
  $('file').querySelector('code').textContent = lab.file ?? '';
  $('start').hidden = row.started;
  $('check').hidden = $('reset').hidden = !row.started;
  $('skip').hidden = !row.started || !row.refresher;
  $('hint').hidden = !row.started || !step;
  $('hint').textContent = lab.hints.length < lab.hintTotal ? `Show hint ${lab.hints.length + 1} of ${lab.hintTotal}` : 'All hints are shown';
  $('hints').replaceChildren(...lab.hints.map(h => make('li', h)));
  showReasons();
}

const openReason = () => lab.reasons.find(r => r.answer == null);

function showReasons() {
  const open = openReason();
  const key = open ? `${lab.lab.name}/${open.step}` : '';
  $('why').hidden = !open;
  if ($('why').dataset.key !== key) { // a check in between must not delete a sentence that is being written
    $('why').dataset.key = key;
    $('why-text').value = '';
    $('why-question').textContent = open ? `Step ${open.step}. ${open.question}` : '';
  }
  $('reasons').replaceChildren(...lab.reasons.filter(r => r.answer != null).reverse().map(r => {
    const block = make('details');
    const list = make('dl');
    for (const [name, text] of [['You', r.answer], ['Model', r.model]]) list.append(make('dt', name), make('dd', text));
    block.append(make('summary', `Step ${r.step}. ${r.question}`), list);
    return block;
  }));
}

function showSteps(results) {
  $('steps').replaceChildren(...results.map(r => {
    const item = make('li', null, r.status.toLowerCase());
    item.append(make('span', words[r.status], 'state'), ` ${r.number}. ${r.title}`);
    if (['Passed', 'Waiting'].includes(r.status)) return item;
    const details = make('dl');
    const add = (name, text, tag = 'dd') => {
      if (text == null) return;
      const value = make('dd');
      value.append(tag === 'dd' ? text : make(tag, text));
      details.append(make('dt', name), value);
    };
    if (r.status === 'Skipped') add('Reason', r.actual);
    else if (r.status === 'Todo' && r.expected == null) add('Actual', r.actual ?? 'This step is still a TODO.');
    else { add('Expected', r.expected); add('Actual', r.actual); }
    if (r.status !== 'Skipped') {
      add('Look at', r.look);
      add('Compiler', r.compiler?.join('\n'), 'pre');
      add('Printed', r.output, 'pre');
    }
    item.append(details);
    return item;
  }));
}

function summary(result, skipAhead) {
  const passed = result.steps.filter(s => s.status === 'Passed').length;
  const skipped = result.steps.filter(s => s.status === 'Skipped').length;
  const current = result.steps.find(s => ['Missed', 'Todo'].includes(s.status));
  let text = `${passed} of ${result.steps.length} steps done. `;
  if (skipped) text += `${skipped} skipped and not counted as done. `;
  if (openReason()) text += `Say why: ${openReason().question} `;
  if (current) text += `Next: step ${current.number}, ${current.title}. ` + (current.expected ? `Expected ${current.expected}. Actual: ${current.actual}` : '');
  else if (!skipped) text += skipAhead ? 'The final steps pass, so this refresher is done.' : 'Lab done.';
  return text.trim();
}

// Runs one action at a time. Buttons stay focusable meanwhile, so a keyboard user does not lose the place.
async function act(action) {
  if (busy) return;
  busy = true;
  for (const b of document.querySelectorAll('main button')) b.setAttribute('aria-disabled', 'true');
  $('problem').textContent = '';
  try { await action(); await list(); }
  catch (error) { $('problem').textContent = error.message; $('status').textContent = ''; }
  finally {
    busy = false;
    for (const b of document.querySelectorAll('main button')) b.removeAttribute('aria-disabled');
  }
}

async function check(skipAhead = false) {
  const name = lab.lab.name;
  await act(async () => {
    $('status').textContent = 'Checking…';
    const answer = await ask('POST', `/${name}/check${skipAhead ? '?skipAhead=true' : ''}`);
    if (lab.lab.name !== name) return;
    lab = answer.lab;
    showLab();
    showSteps(answer.result.steps);
    $('status').textContent = summary(answer.result, skipAhead);
  });
}

async function watch(name, seen) {
  watching?.abort();
  const mine = watching = new AbortController();
  while (!mine.signal.aborted) {
    try {
      const { saved } = await ask('GET', `/${name}/saved` + (seen ? `?seen=${seen}` : ''), mine.signal);
      if (saved === seen || mine.signal.aborted) continue;
      const first = seen == null;
      seen = saved;
      while (busy) await new Promise(r => setTimeout(r, 100));
      if (!first && !mine.signal.aborted) await check();
    } catch (error) {
      if (mine.signal.aborted) return;
      $('problem').textContent = error.message;
      await new Promise(r => setTimeout(r, 5000));
    }
  }
}

async function open(name, focus) {
  watching?.abort();
  await act(async () => {
    lab = await ask('GET', '/' + name);
    showLab();
    showSteps(lab.stepTitles.map((title, i) => ({ number: i + 1, title, status: 'Waiting' })));
    $('status').textContent = lab.lab.started ? 'Save a file, or choose Check my code.' : '';
    if (focus) $('title').focus();
  });
  if (lab?.lab.name === name && lab.lab.started) watch(name);
}

$('start').addEventListener('click', async () => {
  const name = lab.lab.name;
  await act(async () => { lab = await ask('POST', `/${name}/start`); showLab(); $('status').textContent = 'The starter files are ready.'; $('instruction').focus(); });
  if (lab.lab.started) watch(name);
});
$('check').addEventListener('click', () => check());
$('skip').addEventListener('click', () => check(true));
$('hint').addEventListener('click', () => act(async () => {
  lab = await ask('POST', `/${lab.lab.name}/hint`);
  showLab();
  $('status').textContent = `Hint ${lab.hints.length} of ${lab.hintTotal}: ${lab.hints.at(-1)}`;
}));
$('why-save').addEventListener('click', () => act(async () => {
  const { step } = openReason();
  const text = $('why-text').value.trim();
  if (!text) { $('status').textContent = 'Write a sentence first.'; $('why-text').focus(); return; }
  lab = await ask('POST', `/${lab.lab.name}/reason`, undefined, { step, text });
  showLab();
  const saved = lab.reasons.find(r => r.step === step);
  [...$('reasons').children].forEach(d => { d.open = d.firstChild.textContent.startsWith(`Step ${step}.`); });
  $('status').textContent = `Saved. Model sentence: ${saved.model}`;
  $('status').focus();
}));
$('reset').addEventListener('click', () => { if (!busy) $('confirm').showModal(); });
$('cancel').addEventListener('click', () => $('confirm').close());
$('reset-now').addEventListener('click', async () => {
  $('confirm').close();
  const name = lab.lab.name;
  watching?.abort();
  await act(async () => {
    lab = await ask('POST', `/${name}/reset`);
    showLab();
    showSteps(lab.stepTitles.map((title, i) => ({ number: i + 1, title, status: 'Waiting' })));
    $('status').textContent = 'The lab is reset. Your earlier files are kept.';
    $('instruction').focus();
  });
  watch(name);
});
addEventListener('hashchange', () => { const name = location.hash.slice(1); if (/^[a-z0-9-]+$/.test(name) && name !== 'instruction') open(name, true); });

(async () => {
  try {
    const rows = await list();
    const wanted = rows.find(r => r.name === location.hash.slice(1)) ?? rows.find(r => r.started && !r.done) ?? rows.find(r => !r.done) ?? rows[0];
    await open(wanted.name, false);
  } catch (error) { $('problem').textContent = error.message; }
})();
