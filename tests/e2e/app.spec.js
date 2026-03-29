const { test, expect } = require('@playwright/test');

async function openNav(page, label) {
  await page.getByText(label, { exact: true }).first().click();
}

test('loads dashboard and navigates across the major product screens', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByText('Athlete Dashboard')).toBeVisible();
  await expect(page.getByText('Shift Thursday to endurance to protect weekend long run.')).toBeVisible();

  await openNav(page, 'Calendar');
  await expect(page.getByText('Previous week', { exact: true })).toBeVisible();
  await expect(page.getByText('Next week', { exact: true })).toBeVisible();
  await page.getByText('MONTH', { exact: true }).first().click();
  await expect(page.getByText('Previous month', { exact: true })).toBeVisible();
  await expect(page.getByText('March 2026')).toBeVisible();
  await page.getByText('WEEK', { exact: true }).first().click();

  await openNav(page, 'Analytics');
  await expect(page.getByText('CTL / ATL / TSB')).toBeVisible();

  await openNav(page, 'Plan Review');
  await expect(page.getByText('WEEKLY PLAN REVIEW')).toBeVisible();

  await openNav(page, 'Chat');
  await expect(page.getByText('Structured analytics conversation')).toBeVisible();

  await openNav(page, 'Goals & Events');
  await expect(page.getByText('Goal stack')).toBeVisible();

  await openNav(page, 'Availability');
  await expect(page.getByText('Weekly training windows')).toBeVisible();

  await openNav(page, 'Connectors');
  await expect(page.getByText('Simulated Garmin publishing', { exact: true }).first()).toBeVisible();

  await openNav(page, 'Profile');
  await expect(page.getByText('Edit profile')).toBeVisible();
});

test('supports the seeded planning, chat, connector, and profile flows', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByText('Athlete Dashboard')).toBeVisible();
  await page.getByText('Recovery swim + mobility · Swim').first().click();
  await expect(page.getByText('WORKOUT DETAIL')).toBeVisible();
  await expect(page.getByText('Execution brief')).toBeVisible();

  await openNav(page, 'Calendar');
  await page.getByText('Move', { exact: true }).first().click();
  await expect(page.getByText(/Move mode:/)).toBeVisible();
  await page.getByText('TUE', { exact: true }).first().click();
  await expect(page.getByText(/Move mode:/)).toHaveCount(0);

  await openNav(page, 'Plan Review');
  const versionTitle = page.getByText(/Draft v\d+/, { exact: false }).first();
  const beforeVersionText = await versionTitle.textContent();
  const beforeVersion = Number((beforeVersionText || '').match(/v(\d+)/)?.[1] || '0');
  await page.getByText('Regenerate', { exact: true }).click();
  await expect.poll(async () => {
    const currentText = await versionTitle.textContent();
    return Number((currentText || '').match(/v(\d+)/)?.[1] || '0');
  }).toBeGreaterThan(beforeVersion);
  await page.getByText('Approve plan', { exact: true }).click();
  await expect(page.getByText('Approved', { exact: true }).first()).toBeVisible();

  await openNav(page, 'Chat');
  await page.getByLabel('Ask the data').fill('How is my readiness today?');
  await page.getByText('Send message', { exact: true }).click();
  await expect(page.getByText(/Readiness is \d+ today\./).first()).toBeVisible();

  await openNav(page, 'Goals & Events');
  const goalTitle = `Sub-3 Marathon ${Date.now()}`;
  const eventTitle = `Berlin Tune-Up ${Date.now()}`;
  await page.getByText('Add goal', { exact: true }).first().click();
  await page.getByLabel('Title').fill(goalTitle);
  await page.getByLabel('Goal type').fill('Performance');
  await page.getByLabel('Status').fill('Active');
  await page.getByLabel('Summary').fill('Lift sustainable run volume through summer.');
  await page.getByText('Add goal', { exact: true }).last().click();
  await expect(page.getByText(new RegExp(`${goalTitle} · Performance`)).first()).toBeVisible();

  await page.getByText(new RegExp(`${goalTitle} · Performance`)).first().click();
  await page.getByLabel('Summary').fill('Lift sustainable run volume through late summer.');
  await page.getByText('Save', { exact: true }).click();
  await expect.poll(async () => {
    return await page.evaluate(async (title) => {
      const response = await fetch('http://localhost:8080/api/goals-events');
      const data = await response.json();
      return data.goals.find((goal) => goal.title === title)?.summary ?? '';
    }, goalTitle);
  }).toContain('late summer');

  await page.getByText(new RegExp(`${goalTitle} · Performance`)).first().click();
  await page.getByText('Delete', { exact: true }).click();
  await expect.poll(async () => {
    return await page.evaluate(async (title) => {
      const response = await fetch('http://localhost:8080/api/goals-events');
      const data = await response.json();
      return data.goals.filter((goal) => goal.title === title).length;
    }, goalTitle);
  }).toBe(0);

  await page.getByText('Events', { exact: true }).click();
  await page.getByText('Add event', { exact: true }).first().click();
  await page.getByLabel('Title').fill(eventTitle);
  await page.getByLabel('Event type').fill('Race');
  await page.getByLabel('Event date').fill('2026-09-06');
  await page.getByLabel('Priority').fill('B');
  await page.getByLabel('Location').fill('Hamburg');
  await page.getByText('Add event', { exact: true }).last().click();
  await expect(page.getByText(new RegExp(`${eventTitle} · B`)).first()).toBeVisible();

  await page.getByText(new RegExp(`${eventTitle} · B`)).first().click();
  await page.getByLabel('Location').fill('Hamburg City');
  await page.getByText('Save', { exact: true }).click();
  await expect.poll(async () => {
    return await page.evaluate(async (title) => {
      const response = await fetch('http://localhost:8080/api/goals-events');
      const data = await response.json();
      return data.events.find((eventItem) => eventItem.title === title)?.location ?? '';
    }, eventTitle);
  }).toContain('Hamburg City');

  await page.getByText(new RegExp(`${eventTitle} · B`)).first().click();
  await page.getByText('Delete', { exact: true }).click();
  await expect.poll(async () => {
    return await page.evaluate(async (title) => {
      const response = await fetch('http://localhost:8080/api/goals-events');
      const data = await response.json();
      return data.events.filter((eventItem) => eventItem.title === title).length;
    }, eventTitle);
  }).toBe(0);

  await openNav(page, 'Availability');
  const beforeTuesdayMinutes = await page.evaluate(async () => {
    const response = await fetch('http://localhost:8080/api/availability');
    const data = await response.json();
    return data.availability.find((entry) => entry.dayOfWeek === 'Tuesday')?.availableMinutes ?? 0;
  });
  await page.getByText('Add 15 min Tuesday', { exact: true }).click();
  await expect(page.getByText('Tuesday · 06:00-08:00')).toBeVisible();
  await expect.poll(async () => {
    return await page.evaluate(async () => {
      const response = await fetch('http://localhost:8080/api/availability');
      const data = await response.json();
      return data.availability.find((entry) => entry.dayOfWeek === 'Tuesday')?.availableMinutes ?? 0;
    });
  }).toBeGreaterThan(beforeTuesdayMinutes);

  await openNav(page, 'Connectors');
  await page.getByText('Retry latest job', { exact: true }).click();
  await expect(page.getByText(/Retry succeeded through deterministic publish simulation\./)).toBeVisible();

  await openNav(page, 'Profile');
  const displayName = page.getByLabel('Display name');
  await displayName.fill('Alex Thompson E2E');
  await page.getByText('Save profile', { exact: true }).click();
  await expect(displayName).toHaveValue('Alex Thompson E2E');
});

test('shows a controlled error state when the dashboard request fails', async ({ page }) => {
  await page.route('http://localhost:8080/api/dashboard', async (route) => {
    await route.abort();
  });

  await page.goto('/');

  await expect(page.getByText('Dashboard failed to load')).toBeVisible();
  await expect(page.getByText('Failed to fetch')).toBeVisible();
});

test.describe('mobile', () => {
  test.use({ viewport: { width: 390, height: 844 }, isMobile: true });

  test('renders the mobile calendar as an agenda in week view and picker in month view', async ({ page }) => {
    await page.goto('/');

    await page.getByRole('tab', { name: 'Calendar' }).click();
    await expect(page.getByText('Previous week', { exact: true })).toBeVisible();
    await expect(page.getByText('Week agenda', { exact: true })).toBeVisible();
    await expect(page.getByText('Month picker', { exact: true })).toHaveCount(0);
    await expect(page.getByLabel('Toggle filters')).toBeVisible();
    await expect(page.getByText('Sport', { exact: true })).toHaveCount(0);

    await page.getByLabel('Toggle filters').click();
    await expect(page.getByText('Sport', { exact: true })).toBeVisible();
    await expect(page.getByText('Status', { exact: true })).toBeVisible();
    await expect(page.getByText('Density', { exact: true })).toBeVisible();

    await expect(page.getByLabel('Day 2026-03-23')).toBeVisible();
    await expect(page.getByLabel('Day 2026-03-29')).toBeVisible();

    await page.getByText('MONTH', { exact: true }).first().click();
    await expect(page.getByText('Previous month', { exact: true })).toBeVisible();
    await expect(page.getByText('Month picker', { exact: true })).toBeVisible();
    await expect(page.getByText('Selected day', { exact: true })).toBeVisible();
    await expect(page.getByLabel('Select 2026-03-24')).toBeVisible();

    await page.getByLabel('Select 2026-03-24').click();
    await expect(page.getByLabel('Day 2026-03-24')).toBeVisible();
  });

  test('renders the compact mobile shell and supports navigation', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByRole('tab', { name: 'Home' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Calendar' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Chat' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Plan' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'More' })).toBeVisible();
    await expect(page.getByRole('tab')).toHaveCount(5);

    await expect(page.getByText('Dashboard', { exact: true }).first()).toBeVisible();

    await page.getByRole('tab', { name: 'More' }).click();
    await expect(page.getByText('More', { exact: true }).first()).toBeVisible();
    await expect(page.getByText('Analytics', { exact: true }).first()).toBeVisible();
    await expect(page.getByText('Goals & Events', { exact: true })).toBeVisible();
    await expect(page.getByText('Availability', { exact: true })).toBeVisible();
    await expect(page.getByText('Connectors', { exact: true })).toBeVisible();
    await expect(page.getByText('Profile', { exact: true })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'More', selected: true })).toBeVisible();

    await page.getByText('Analytics', { exact: true }).first().click();
    await expect(page.getByText('CTL / ATL / TSB')).toBeVisible();
    await expect(page.getByRole('tab', { name: 'More', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'Home' }).click();
    await expect(page.getByRole('tab', { name: 'Home', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'Chat' }).click();
    await expect(page.getByText('Structured analytics conversation')).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Chat', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'Plan' }).click();
    await expect(page.getByText('WEEKLY PLAN REVIEW')).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Plan', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'Home' }).click();
    await expect(page.getByRole('tab', { name: 'Home', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'More' }).click();
    await page.getByText('Connectors', { exact: true }).first().click();
    await expect(page.getByText('Simulated Garmin publishing', { exact: true }).first()).toBeVisible();
    await expect(page.getByRole('tab', { name: 'More', selected: true })).toBeVisible();

    await page.getByRole('tab', { name: 'Home' }).click();
    await expect(page.getByRole('tab', { name: 'Home', selected: true })).toBeVisible();

    await page.getByText('Recovery swim + mobility · Swim').first().click();
    await expect(page.getByText('Workout Detail', { exact: true })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Calendar', selected: true })).toBeVisible();
    await page.getByText('Back', { exact: true }).click();
    await expect(page.getByText('Calendar', { exact: true }).first()).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Calendar', selected: true })).toBeVisible();
  });

  test('shows the More destinations without exposing them as primary tabs', async ({ page }) => {
    await page.goto('/');

    await page.getByRole('tab', { name: 'More' }).click();
    await expect(page.getByText('More tools', { exact: true })).toBeVisible();
    await expect(page.getByText('Analytics', { exact: true }).first()).toBeVisible();
    await expect(page.getByText('Connectors', { exact: true }).first()).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Analytics' })).toHaveCount(0);
    await expect(page.getByRole('tab', { name: 'Connectors' })).toHaveCount(0);
  });
});
