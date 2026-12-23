import { test } from './framework/fixtures';

const pack = 'microsoft-foundry';

test('the Foundry map fits the page and leads to the last stop', async ({
  network,
  browserChecks,
  pageErrors,
}) => {
  await network.open(pack, 'ship-the-desk');
  await network.expectRoute('To Ship the desk: 41 stops');
  await network.chooseStopWithKeyboard('Foundry IQ');
  await network.expectRoute('To Foundry IQ:');
  for (const width of [320, 768, 1440]) {
    await browserChecks.setViewport(width, 900);
    await network.open(pack);
    await browserChecks.expectFitsViewport();
    if (width === 320) await network.expectListBeforeMap();
  }
  pageErrors.expectNone();
});

test('a learner repairs all four Foundry cross-checks', async ({
  signIn,
  dashboard,
  network,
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

  await network.openStop(pack, 'a-gate-before-release');
  await network.startCrossCheck();
  await network.chooseParts({
    'gate.py': 'all(rate(g) >= limit[g] for g in limit)',
    'deploy.yml': 'the version from the build step',
    'end of gate.py': 'raise SystemExit(1)',
  });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.openStop(pack, 'change-the-model');
  await network.startCrossCheck();
  await network.chooseParts({
    'models.bicep': "'NoAutoUpgrade'",
    'compare.py': 'all(new.rate(g) >= old.rate(g) for g in old.groups)',
    'release.py': 'activate(agent_version_with("desk-next"))',
  });
  await network.run();
  await network.expectVerdict('Models let you down');
  await network.chooseParts({ 'models.bicep': "'OnceCurrentVersionExpired'" });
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
  pageErrors.expectNone();
});
