import { test } from './framework/fixtures';

const pack = 'microsoft-foundry';

const tools = [
  'Function tools',
  'MCP servers',
  'Ask before acting',
  'One toolbox',
  'Guardrails',
  'Pay each refund once',
  'Use an API you have',
];

test('the Foundry course opens on a map of blocks that works with the keyboard', async ({
  courseMap,
  pageErrors,
}) => {
  await courseMap.open(pack);
  await courseMap.expectStudyTime('About 316 hours for the whole course');
  await courseMap.expectCount('0 of 90 topics done');
  await courseMap.expectParts([
    'Foundations',
    'An agent that acts',
    'Make it trustworthy',
    'Papers, voice and long jobs',
    'Tuning and a whole company',
    'Python and web apps',
    'Finish with your own product',
  ]);
  await courseMap.followNext('Resource and projects');
  await courseMap.expectBlock('Agents elsewhere', 'optional');
  await courseMap.toggleOptionalWithKeyboard();
  await courseMap.expectNoBlock('Agents elsewhere');
  await courseMap.expectCount('0 of 86 topics done');
  // A late block opens like any other. What comes before it is only advice.
  await courseMap.openDetailsWithKeyboard(
    'Ask before acting',
    'Best after: MCP servers and Guardrails',
  );
  await courseMap.followFromDetails('See all of “Tools and approval”');
  await courseMap.expectSubject('Tools and approval', tools);
  await courseMap.openCardWithKeyboard('Ask before acting');
  await courseMap.goBack();
  await courseMap.expectSubject('Tools and approval', tools);
  pageErrors.expectNone();
});

test('the course map and its subjects fit every width', async ({
  courseMap,
  browserChecks,
  pageErrors,
}) => {
  // Each page is loaded once and then resized, so the test stays below the request limit.
  await courseMap.open(pack);
  for (const width of [320, 390, 768, 1024, 1440]) {
    await browserChecks.setViewport(width, 900);
    await browserChecks.expectFitsViewport();
    await courseMap.expectLines(width === 1440);
  }
  for (const topic of [
    'a-first-call',
    'better-pieces',
    'a-test-set',
    'tune-a-model',
    'a-voice-desk',
    'what-it-costs',
    'stream-to-a-page',
    'open-the-counter',
  ]) {
    await courseMap.openSubject(pack, topic);
    for (const width of [1440, 1024, 768, 390, 320]) {
      await browserChecks.setViewport(width, 900);
      await browserChecks.expectFitsViewport();
    }
  }
  await courseMap.chooseOnPhone('Agents', 'Tools and approval');
  pageErrors.expectNone();
});

test('drawings of a course design never cover the navigation or widen the page', async ({
  courseMap,
  shell,
  browserChecks,
}) => {
  await courseMap.oversizeDrawings(pack);
  await browserChecks.setViewport(1440, 900);
  await courseMap.open(pack);
  await shell.expectNavigationUncovered();
  await browserChecks.expectFitsViewport();
  await courseMap.openSubject(pack, 'tune-a-model');
  await shell.expectNavigationUncovered();
  await browserChecks.expectFitsViewport();
});

for (const style of ['modern', 'classic'] as const)
  test(`the Foundry course keeps nothing of the look of the site (${style})`, async ({
    signIn,
    dashboard,
    appearance,
    course,
    courseMap,
    steps,
    network,
    assessment,
    frame,
    pageErrors,
  }) => {
    test.slow();
    await signIn.open();
    await signIn.register('Nora');
    await dashboard.expectWelcome('Nora');
    if (style === 'classic') {
      await appearance.open();
      await appearance.choose('Classic');
    }
    await courseMap.open(pack);
    await frame.expectNoSiteLook('course map');
    for (const section of ['Lessons', 'Flashcards', 'Practice & exams', 'References']) {
      await frame.openSection(section);
      await frame.expectNoSiteLook(section);
    }
    await courseMap.openSubject(pack, 'ask-before-acting');
    await frame.expectNoSiteLook('subject');
    await steps.open(pack, 'ask-before-acting');
    await frame.expectNoSiteLook('topic');
    await network.startCrossCheck();
    await frame.expectNoSiteLook('cross-check');
    for (const part of ['guide', 'walk', 'build', 'lab']) {
      await steps.open(pack, 'ask-before-acting', `ask-before-acting-${part}`);
      await frame.expectNoSiteLook(part);
    }
    for (const mode of ['learn', 'mock'] as const) {
      await course.open(pack, { tab: 'practice', mode, blueprint: 'python-apps' });
      await course.beginSession();
      await assessment.expectReady();
      if (mode === 'mock') await frame.expectQuiet();
      await frame.expectNoSiteLook(mode);
      await assessment.answerCurrentQuestion();
      await frame.expectNoSiteLook(mode + ' with an answer');
      await assessment.submit();
      await assessment.openFirstExplanation();
      await frame.expectNoSiteLook(mode + ' results');
    }
    pageErrors.expectNone();
  });

test('the bar of the Foundry course works with the keyboard, on a phone and for visitors', async ({
  courseMap,
  steps,
  frame,
  browserChecks,
  pageErrors,
}) => {
  await courseMap.open(pack);
  await frame.expectNoSiteLook('course map');
  for (const section of ['Lessons', 'Flashcards', 'Practice & exams']) {
    await frame.openSection(section);
    await frame.expectNoSiteLook(section);
  }
  await browserChecks.setViewport(390, 844);
  await frame.useMenuWithKeyboard(['Course map', 'References', 'Appearance', 'Sign in']);
  await frame.chooseFromMenu('Flashcards');
  for (const width of [320, 390, 640, 768, 1024, 1180, 1280, 1440]) {
    await browserChecks.setViewport(width, 844);
    await browserChecks.expectFitsViewport();
  }
  await steps.open(pack, 'ask-before-acting');
  await frame.expectShown();
  await frame.leave();
  await frame.expectGone();
  pageErrors.expectNone();
});

test('the site stays around the Foundry course when pack designs are off', async ({
  appearance,
  course,
  frame,
}) => {
  await appearance.open();
  await appearance.turnOffPackDesigns();
  await course.open(pack, { tab: 'practice' });
  await course.expectTabSelected('Practice & exams');
  await frame.expectGone();
});

test('a learner repairs the Foundry cross-checks', async ({
  signIn,
  dashboard,
  network,
  courseMap,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Ines');
  await dashboard.expectWelcome('Ines');
  await network.openStop(pack, 'ask-before-acting');
  await network.startCrossCheck();
  await network.chooseParts({
    'agent.py': '{"always": {"tool_names": ["pay_refund"]}}',
    'payment.py': 'if True:',
    'amount rule': 'a check inside pay_refund',
  });
  await network.run();
  await network.expectVerdict('payment.py let you down');
  await network.chooseParts({ 'payment.py': 'if key not in paid:' });
  await network.run();
  await network.expectVerdict('Every part held');
  // Passing also counts for the topics before it.
  await courseMap.openSubject(pack, 'ask-before-acting');
  await courseMap.expectSubjectDone('4 of 6 done');

  await network.openStop(pack, 'a-gate-before-release');
  await network.startCrossCheck();
  await network.chooseParts({
    'gate.py': 'all(rate(g) >= limit[g] for g in limit)',
    'deploy.yml': 'the version from the build step',
    'end of gate.py': 'raise SystemExit(1)',
  });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.openStop(pack, 'answers-with-rights');
  await network.startCrossCheck();
  await network.chooseParts({
    'search.py': 'user or PUBLIC',
    'cache.py': '(question, user.id)',
    'tracing.env': 'record_content = false',
  });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.openStop(pack, 'fields-you-can-trust');
  await network.startCrossCheck();
  await network.chooseParts({
    'limits.py': 'field.confidence >= 0.90',
    'rules.py': 'sum(form.items) == form.total',
    'webhook.py': 'event.file_id not in done:',
  });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.openStop(pack, 'what-it-costs');
  await network.startCrossCheck();
  await network.chooseParts({
    'compare.py': '"Developer"',
    'gateway.xml': 'counter-key="@(context.Subscription.Id)"',
    budget: 'block the test project',
  });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.openStop(pack, 'guard-the-app');
  await network.startCrossCheck();
  await network.chooseParts({
    'limits.py': 'user.id',
    'talks.py': 'talks[user.id, talk_id]',
    'errors.py': 'raise HTTPException(503, headers={"Retry-After": "60"})',
  });
  await network.run();
  await network.expectVerdict('Every part held');
  pageErrors.expectNone();
});

test('a learner goes through a stop step by step with the keyboard', async ({
  signIn,
  dashboard,
  steps,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Mina');
  await dashboard.expectWelcome('Mina');
  await steps.open(pack, 'ask-before-acting');
  await steps.expectPart('Run the code', 'Not started');

  await steps.open(pack, 'ask-before-acting', 'ask-before-acting-walk');
  await steps.expectStep('Start with an empty list', 'paid = {}');
  await steps.expectOneBand();
  for (let i = 0; i < 8; i++) await steps.press('Next step');
  await steps.expectStep('What happens now?', 'if key not in paid:');
  await steps.expectOneBand();
  await steps.press('Pay 40');
  await steps.expectText('Not quite.');
  await steps.press('The same, without the check');
  await steps.expectNoText('Not quite.');

  await steps.open(pack, 'ask-before-acting', 'ask-before-acting-build');
  await steps.expectNoAnswersIn(pack, 'ask-before-acting-build', ['Which refund is it?']);
  // The first order differs between learners, so begin with one that is certainly wrong.
  await steps.putInOrder(['return f"already paid {paid[key]}"']);
  await steps.press('Run it');
  await steps.expectText('Not right yet. Look at the yellow line.');
  await steps.expectOneBand();
  await steps.putInOrder([
    'key = (booking, reason)',
    'if key not in paid:',
    'paid[key] = amount',
    'return f"paid {amount}"',
    'return f"already paid {paid[key]}"',
  ]);
  await steps.press('Run it');
  await steps.expectText('Every line is in its place');

  await steps.open(pack, 'ask-before-acting');
  await steps.expectPart('Run the code', 'You are at step');
  pageErrors.expectNone();
});

test('long reads can be shortened, shown without code, and fit a phone', async ({
  steps,
  browserChecks,
  pageErrors,
}) => {
  await steps.open(pack, 'guardrails');
  await steps.expectTitle('Guardrails');
  await steps.press('Only the main points');
  await steps.expectRows(5);
  await steps.open(pack, 'read-a-trace');
  await steps.expectCode(true);
  await steps.press('Without code');
  await steps.expectCode(false);
  for (const width of [320, 390, 768, 1024]) {
    await browserChecks.setViewport(width, 844);
    for (const [stop, part] of [
      ['ask-before-acting'],
      ['ask-before-acting', 'ask-before-acting-guide'],
      ['ask-before-acting', 'ask-before-acting-flow'],
      ['ask-before-acting', 'ask-before-acting-walk'],
      ['ask-before-acting', 'ask-before-acting-build'],
      ['guardrails'],
      ['function-tools'],
      ['read-a-trace'],
    ]) {
      await steps.open(pack, stop, part);
      await browserChecks.expectFitsViewport();
    }
  }
  pageErrors.expectNone();
});
