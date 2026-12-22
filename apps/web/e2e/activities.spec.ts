import { test } from './framework/fixtures';

const pack = 'activity-sampler';

test('a learner answers inside lessons, and only reviews and mastery change', async ({
  signIn,
  dashboard,
  activities,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Noor');
  await dashboard.expectWelcome('Noor');

  await activities.openLesson(pack, 'test-the-edges');
  const lab = activities.question('A form accepts ages 18 to 65');
  await activities.addCases(lab, [
    ['17', 'Refused'],
    ['40', 'Refused'],
  ]);
  await activities.sure(lab, 'Certain');
  await activities.check(lab);
  await activities.expectFeedback(lab, 'The rule gives Accepted here');
  await activities.recall('Good');
  await activities.expectFitsAt([320, 768, 1440]);

  await activities.openLesson(pack, 'three-characters');
  const ten = activities.question('Write the character for “ten”');
  await activities.writeTenWithKeyboard(ten);
  await activities.check(ten);
  await activities.expectFeedback(ten, 'Correct');
  const person = activities.question('Write the character for “person”');
  await activities.draw(person, [
    [
      [140, 860],
      [330, 660],
      [470, 400],
      [500, 130],
    ],
    [
      [490, 390],
      [630, 650],
      [870, 860],
    ],
  ]);
  await activities.check(person);
  await activities.expectFeedback(person, 'Keep building');
  await activities.expectFitsAt([320, 768, 1440]);

  // Answers are kept with the lesson and never become sessions in the history.
  await activities.openLesson(pack, 'test-the-edges');
  await activities.expectFeedback(lab, 'The rule gives Accepted here');
  await activities.expectNoAttempts();
  pageErrors.expectNone();
});

test('a session compares confidence with results and offers a detour', async ({
  signIn,
  dashboard,
  course,
  assessment,
  activities,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Noor');
  await dashboard.expectWelcome('Noor');
  await course.open(pack, { tab: 'practice' });
  await course.beginSession();
  for (let number = 1; number <= 3; number++) {
    await assessment.expectQuestionNumber(number, 3);
    const lab = activities.question('Parcels up to 2 kg');
    if (await lab.isVisible()) {
      await activities.addCases(lab, [['5', 'Small']]);
      await activities.sure(lab, 'Certain');
      await activities.check(lab);
      await activities.expectFeedback(lab, 'The rule gives Medium here');
    }
    if (number < 3) await assessment.nextQuestion();
  }
  await assessment.submit();
  await assessment.expectResults(3);
  await activities.expectConfidenceRow('Certain', 1, 0);
  await activities.expectFitsAt([320, 1440]);
  await activities.takeDetour('Test the edges');
  pageErrors.expectNone();
});
