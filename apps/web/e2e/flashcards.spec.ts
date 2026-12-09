import { test } from './framework/fixtures';

const packId = 'recall-foundations';

test('flashcards review resumes, exports, and keeps recall separate from mastery', async ({
  signIn,
  dashboard,
  course,
  flashcards,
  courseApi,
  browserChecks,
}) => {
  await signIn.open();
  await signIn.register('Recall Learner');
  await dashboard.expectWelcome('Recall Learner');

  await course.open(packId, { tab: 'flashcards' });
  await course.expectTabSelected('Flashcards');
  await flashcards.startReview();
  await flashcards.revealWithKeyboard();
  await flashcards.expectAnswerFocused();

  await flashcards.reloadAndResumeReview();
  await flashcards.expectRatingAvailable('Good');
  await flashcards.rateRecall('Good');
  await flashcards.expectCardPosition(2, 9);
  await courseApi.expectRecallWithoutMastery(packId, 1);

  await flashcards.finishReview();
  await flashcards.expectReviewFinished();
  await flashcards.downloadAndExpectFile('Anki');
  await flashcards.downloadAndExpectFile('PDF');
  await browserChecks.setViewport(390, 844);
  await browserChecks.expectFitsViewport();
  await browserChecks.screenshot('flashcards-mobile.png');
});

test('public flashcard references remain readable and text backup downloads', async ({
  course,
  flashcards,
}) => {
  await course.open(packId, { tab: 'flashcards' });
  await flashcards.expandFirstReference();
  await flashcards.expectFirstReferenceText('Recall the answer from memory.');
  await flashcards.downloadAndExpectFile('text backup');
});
