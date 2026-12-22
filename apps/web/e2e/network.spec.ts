import { test } from './framework/fixtures';

const pack = 'data-engineering';

test('a visitor plans routes and sees the cloud lines as coming later', async ({
  network,
  browserChecks,
  pageErrors,
}) => {
  await network.open(pack, 'ship-a-platform');
  await network.expectRoute('To Ship a platform: 31 stops');
  await network.expectPlannedLines(['AWS', 'Azure', 'Google Cloud']);
  await network.chooseStopWithKeyboard('Redshift');
  await network.expectRoute('Redshift is coming later.');
  await network.openStop(pack, 'aws-warehouse');
  await network.expectComingLater();
  for (const width of [320, 768, 1440]) {
    await browserChecks.setViewport(width, 900);
    await network.open(pack);
    await browserChecks.expectFitsViewport();
    if (width === 320) await network.expectListBeforeMap();
  }
  pageErrors.expectNone();
});

test('a learner tests out of three lines with one cross-check', async ({
  signIn,
  dashboard,
  network,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Noor');
  await dashboard.expectWelcome('Noor');
  await network.openStop(pack, 'a-load-you-can-rerun');
  await network.startCrossCheck();
  await network.chooseParts({
    'clean.py': 'float(row["amount"].replace(",", "."))',
    'load.sql': 'INSERT INTO orders',
    'nightly_job.py': 'run.data_date',
  });
  await network.run();
  await network.expectVerdict('SQL let you down');
  await network.chooseParts({ 'load.sql': 'MERGE INTO orders USING staged' });
  await network.run();
  await network.expectVerdict('Every part held');

  await network.open(pack, 'stop-a-bad-load');
  await network.expectRoute('To Stop a bad load: 3 stops, no changes');
  pageErrors.expectNone();
});

test('learners can turn pack designs off', async ({ appearance, network }) => {
  await network.open(pack);
  await network.expectSiteDesign(false);
  await appearance.open();
  await appearance.turnOffPackDesigns();
  await network.open(pack);
  await network.expectSiteDesign(true);
});
