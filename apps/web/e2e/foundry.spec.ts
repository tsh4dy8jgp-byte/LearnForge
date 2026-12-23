import { test } from './framework/fixtures';

const pack = 'microsoft-foundry';

test('the Foundry map fits the page and leads to the last stop', async ({
  network,
  browserChecks,
  pageErrors,
}) => {
  await network.open(pack, 'ship-the-desk');
  await network.expectRoute('To Ship the desk: 35 stops');
  await network.open(pack, 'open-the-harbour');
  await network.expectRoute('To Open the harbour:');
  await network.open(pack, 'open-the-counter');
  await network.expectRoute('To Open the counter: 19 stops');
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

test('a learner repairs the Foundry cross-checks', async ({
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
