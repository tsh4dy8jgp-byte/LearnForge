import { test } from './framework/fixtures';

test('a learner browses the marketplace, filters listings and rates an installed pack', async ({
  signIn,
  dashboard,
  shell,
  marketplace,
  course,
  browserChecks,
  pageErrors,
}) => {
  await signIn.open();
  await signIn.register('Robin');
  await dashboard.expectWelcome('Robin');

  await shell.navigate('marketplace');
  await marketplace.expectOpen();
  await marketplace.expectListingCount(3);
  await marketplace.expectListingText('Recall foundations', 'Installed');
  await marketplace.expectListingText('Study habits that last', 'Preview');
  await marketplace.expectListingText('Web foundations', '$9');

  await marketplace.filterPrice('Free');
  await marketplace.expectListingCount(2);
  await marketplace.togglePreviews();
  await marketplace.expectListingCount(1);
  await marketplace.filterPrice('Any price');
  await marketplace.togglePreviews();
  await marketplace.search('web');
  await marketplace.expectListingCount(1);
  await marketplace.selectListing('Web foundations');
  await marketplace.expectPurchaseUnavailable();
  await marketplace.expectNoInstallAction();

  await shell.navigate('marketplace');
  await marketplace.selectListing('Study habits that last');
  await marketplace.expectPreview('Study habits that last');
  await marketplace.expectNoPublisherActions();

  await marketplace.openPack('recall-foundations');
  await marketplace.rate(4);
  await marketplace.expectRating(4);
  await marketplace.expectRatingConfirmation(4);
  await marketplace.reload();
  await marketplace.expectRating(4);
  await marketplace.openInLibrary();
  await course.expectOpenForPack('recall-foundations');

  await browserChecks.setViewport(320, 800);
  await marketplace.open();
  await marketplace.expectListingsVisible();
  await browserChecks.expectFitsViewport();
  await marketplace.openPack('study-habits');
  await marketplace.expectListingDetailsVisible();
  await browserChecks.expectFitsViewport();
  pageErrors.expectNone();
});
