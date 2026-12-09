import { test } from './framework/fixtures';
import type { QuestionFormat } from './framework/types/question-format';

const reasoning = { id: 'reasoning-foundations', title: 'Reasoning foundations' };
const evidence = { id: 'evidence-lab', title: 'Evidence lab' };

test('course deep links bind query parameters and keep page titles and navigation focus', async ({
  course,
  shell,
  appearance,
}) => {
  await course.open(reasoning.id, { tab: 'practice', mode: 'mock', blueprint: 'full' });
  await course.expectTabSelected('Practice & exams');
  await course.expectPracticeOptions('full', 'mock');
  await course.expectTitle('Learning path · LearnForge');

  await shell.navigate('appearance');
  await appearance.expectTitle('Appearance · LearnForge');
  await shell.expectMainFocused();
});

test('a learner registers, reads, uses every question format, resumes and reviews', async ({
  signIn,
  dashboard,
  library,
  course,
  assessment,
  shell,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Alex');
  await dashboard.expectWelcome('Alex');
  await dashboard.exploreCourses();
  await library.openCourse(reasoning.title);

  await course.completeLesson();
  await course.expectLessonCompleted();
  await course.selectTab('Content map');
  await course.expectContentMap();
  await course.selectTab('Practice & exams');
  await course.selectFeedbackMode('learn');
  await course.beginSession();
  await assessment.expectReady();

  const formats: QuestionFormat[] = [];
  const questionCount = 5;
  for (let number = 1; number <= questionCount; number++) {
    if (number > 1) {
      await assessment.nextQuestion();
      await assessment.expectQuestionNumber(number, questionCount);
    }
    formats.push(await assessment.answerCurrentQuestion());
    await assessment.checkAnswer();
    await assessment.expectFeedback();
  }
  assessment.expectQuestionFormats(formats, [
    'Single choice',
    'Select multiple',
    'Sequence',
    'Dropdown blanks',
    'Drag & match',
  ]);

  await assessment.reload();
  await assessment.expectFeedback();
  await assessment.submit();
  await assessment.expectResults(questionCount);
  await assessment.openFirstExplanation();
  await assessment.expectFirstExplanationVisible();
  await assessment.openAttemptHistory();
  await assessment.expectLearningSessionInHistory();
  await shell.navigate('overview');
  await dashboard.expectMyCourses();
  await dashboard.expectCourse(reasoning.title);
  await dashboard.expectCourseProgress(reasoning.title);
  pageErrors.expectNone();
});

test('public course views fit a narrow screen and never include answer keys', async ({
  browserChecks,
  courseApi,
  course,
}) => {
  await browserChecks.setViewport(390, 844);
  await courseApi.expectPublicCatalogOmitsQuestions(reasoning.id);
  await course.open(reasoning.id);
  await course.expectOpen(reasoning.title);
  await browserChecks.expectFitsViewport();
  await browserChecks.screenshot('course-mobile.png');
});

test('learners add, archive and restore courses and switch tabs with the keyboard', async ({
  signIn,
  dashboard,
  course,
  shell,
}) => {
  await signIn.open();
  await signIn.register('Kai');
  await dashboard.expectWelcome('Kai');
  await dashboard.expectNoCourses();

  await course.open(evidence.id);
  await course.addToMyCourses();
  await course.expectArchiveAvailable();
  await shell.navigate('overview');
  await dashboard.expectCourse(evidence.title);

  await course.open(evidence.id);
  await course.archive();
  await course.expectRestoreAvailable();
  await shell.navigate('overview');
  await dashboard.expectNoCourses();

  await course.open(evidence.id);
  await course.advanceTabWithKeyboard('Lessons');
  await course.expectTabSelected('Content map');
  await course.expectContentMap();

  await course.restore();
  await course.expectArchiveAvailable();
  await shell.navigate('overview');
  await dashboard.expectCourse(evidence.title);
});
