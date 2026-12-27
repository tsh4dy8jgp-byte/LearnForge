import { test as base } from '@playwright/test';
import { ActivitiesPage } from './pages/activities-page';
import { AppearancePage } from './pages/appearance-page';
import { AssessmentPage } from './pages/assessment-page';
import { CoursePage } from './pages/course-page';
import { DashboardPage } from './pages/dashboard-page';
import { FlashcardsPage } from './pages/flashcards-page';
import { LibraryPage } from './pages/library-page';
import { MarketplacePage } from './pages/marketplace-page';
import { NetworkPage } from './pages/network-page';
import { SignInPage } from './pages/sign-in-page';
import { StepLessonPage } from './pages/step-lesson-page';
import { CourseMapPage } from './pages/course-map-page';
import { AppShell } from './support/app-shell';
import { BrowserChecks } from './support/browser-checks';
import { CourseApi } from './support/course-api';
import { CourseFrame } from './support/course-frame';
import { PageErrors } from './support/page-errors';

type LearnForgeFixtures = {
  signIn: SignInPage;
  dashboard: DashboardPage;
  library: LibraryPage;
  course: CoursePage;
  assessment: AssessmentPage;
  flashcards: FlashcardsPage;
  appearance: AppearancePage;
  marketplace: MarketplacePage;
  network: NetworkPage;
  activities: ActivitiesPage;
  steps: StepLessonPage;
  courseMap: CourseMapPage;
  frame: CourseFrame;
  shell: AppShell;
  browserChecks: BrowserChecks;
  courseApi: CourseApi;
  pageErrors: PageErrors;
};

export const test = base.extend<LearnForgeFixtures>({
  signIn: async ({ page }, use) => use(new SignInPage(page)),
  dashboard: async ({ page }, use) => use(new DashboardPage(page)),
  library: async ({ page }, use) => use(new LibraryPage(page)),
  course: async ({ page }, use) => use(new CoursePage(page)),
  assessment: async ({ page }, use) => use(new AssessmentPage(page)),
  flashcards: async ({ page }, use) => use(new FlashcardsPage(page)),
  appearance: async ({ page }, use) => use(new AppearancePage(page)),
  marketplace: async ({ page }, use) => use(new MarketplacePage(page)),
  network: async ({ page }, use) => use(new NetworkPage(page)),
  activities: async ({ page }, use) => use(new ActivitiesPage(page)),
  steps: async ({ page }, use) => use(new StepLessonPage(page)),
  courseMap: async ({ page }, use) => use(new CourseMapPage(page)),
  frame: async ({ page }, use) => use(new CourseFrame(page)),
  shell: async ({ page }, use) => use(new AppShell(page)),
  browserChecks: async ({ page }, use) => use(new BrowserChecks(page)),
  courseApi: async ({ page }, use) => use(new CourseApi(page.request)),
  pageErrors: async ({ page }, use) => {
    const errors = new PageErrors();
    page.on('pageerror', errors.record);
    try {
      await use(errors);
    } finally {
      page.off('pageerror', errors.record);
    }
  },
});
