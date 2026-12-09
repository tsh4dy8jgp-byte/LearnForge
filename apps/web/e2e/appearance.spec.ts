import { test } from './framework/fixtures';

const layouts = [
  { id: 'sidebar', name: 'Workspace', preview: 'brand' },
  { id: 'header', name: 'Campus', preview: 'ocean' },
  { id: 'focus', name: 'Focus', preview: 'midnight' },
];
const schemes = {
  brand: 'Site brand',
  ocean: 'Ocean',
  plum: 'Plum',
  terracotta: 'Terracotta',
  midnight: 'Midnight',
};

for (const layout of layouts) {
  for (const width of [320, 768, 1440]) {
    test(`${layout.name} supports every palette at ${width}px`, async ({
      appearance,
      browserChecks,
      shell,
      library,
      course,
      signIn,
    }) => {
      await browserChecks.setViewport(width, 1000);
      await appearance.open();
      await appearance.choose(layout.name);
      await appearance.expectLayout(layout.id);

      for (const [scheme, name] of Object.entries(schemes)) {
        await appearance.choose(name);
        await appearance.expectPalette(scheme);
        await browserChecks.expectFitsViewport();
        await appearance.expectPaletteContrast(scheme, 4.5);
        if (width === 1440 && scheme === layout.preview) {
          await browserChecks.scrollToTop();
          await browserChecks.screenshot(`appearance-${layout.id}.png`);
        }
      }

      await shell.navigate('library');
      await library.expectCoursesVisible();
      await browserChecks.expectFitsViewport();
      await course.open('reasoning-foundations');
      await course.expectLessonVisible();
      await browserChecks.expectFitsViewport();
      await shell.expectSignInAvailable();
      await shell.signIn();
      await signIn.expectReady();
      await browserChecks.expectFitsViewport();
      if (width === 320) await browserChecks.screenshot(`sign-in-${layout.id}-mobile.png`);
    });
  }
}

test('keyboard choices survive reload and reset follows the configured site defaults', async ({
  appearance,
}) => {
  await appearance.overrideSiteDefaults({
    layout: 'header',
    colorScheme: 'plum',
    primaryColor: '#6b3d72',
  });
  await appearance.open();
  await appearance.expectChoice('Campus');
  await appearance.expectChoice('Plum');

  await appearance.advanceChoiceWithKeyboard('Campus');
  await appearance.expectChoice('Focus');
  await appearance.choose('Midnight');
  await appearance.reload();
  await appearance.expectChoice('Focus');
  await appearance.expectChoice('Midnight');

  await appearance.resetToSiteDefaults();
  await appearance.expectChoice('Campus');
  await appearance.expectChoice('Plum');
  await appearance.expectNoStoredPreference();
  await appearance.choose('Site brand');
  await appearance.expectPrimaryColor('#6b3d72');
  await appearance.choose('Ocean');
  await appearance.expectPrimaryColor('#1e5d86');
});

test('Modern is the default style and Classic stays available after a reload', async ({
  appearance,
  browserChecks,
}) => {
  await appearance.open();
  await appearance.expectStyle('modern');
  await appearance.expectChoice('Modern');
  const modernRail = await appearance.railBackground();

  await appearance.choose('Classic');
  await appearance.expectStyle('classic');
  await appearance.reload();
  await appearance.expectChoice('Classic');
  await appearance.expectRailBackgroundChanged(modernRail);
  await browserChecks.expectFitsViewport();

  await appearance.resetToSiteDefaults();
  await appearance.expectStyle('modern');
});

test('a learner uses dark Focus, saves an answer, and resumes in Campus without losing progress', async ({
  appearance,
  assessment,
  browserChecks,
  course,
  dashboard,
  shell,
  signIn,
  pageErrors,
}) => {
  await appearance.open();
  await appearance.choose('Focus');
  await appearance.choose('Midnight');
  await shell.signIn();
  await signIn.register('Appearance learner');
  await dashboard.expectWelcome('Appearance learner');
  await browserChecks.expectFitsViewport();

  await course.open('reasoning-foundations');
  await course.selectTab('Practice & exams');
  await course.selectFeedbackMode('learn');
  await course.beginSession();
  await assessment.expectReady();
  const saved = await assessment.saveFirstSingleChoice(5);

  await shell.navigate('appearance');
  await appearance.choose('Campus');
  await appearance.choose('Terracotta');
  await assessment.resumeAt(saved);
  await assessment.expectSavedSingleChoice(saved);
  await appearance.expectLayout('header');
  await appearance.expectPalette('terracotta');

  await browserChecks.setViewport(390, 844);
  await browserChecks.expectFitsViewport();
  await assessment.checkAnswer();
  await assessment.expectFeedback();
  await shell.expectSignedIn();
  pageErrors.expectNone();
});
