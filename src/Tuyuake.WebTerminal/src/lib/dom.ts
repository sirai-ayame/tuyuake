import type { ProfileDescriptor, SessionDescriptor } from './session-state';

export interface FrontendElements {
  profileSelect: HTMLSelectElement;
  tabStrip: HTMLElement;
  terminalHost: HTMLElement;
  statusLine: HTMLElement;
  errorBanner: HTMLElement;
}

export function requireElements(): FrontendElements {
  const profileSelect = document.querySelector<HTMLSelectElement>('#profile-select');
  const tabStrip = document.querySelector<HTMLElement>('#tab-strip');
  const terminalHost = document.querySelector<HTMLElement>('#terminal-host');
  const statusLine = document.querySelector<HTMLElement>('#status-line');
  const errorBanner = document.querySelector<HTMLElement>('#error-banner');

  if (!profileSelect || !tabStrip || !terminalHost || !statusLine || !errorBanner) {
    throw new Error('The terminal frontend could not find its root elements.');
  }

  return {
    profileSelect,
    tabStrip,
    terminalHost,
    statusLine,
    errorBanner,
  };
}

export function populateProfiles(
  select: HTMLSelectElement,
  profiles: ProfileDescriptor[],
): void {
  select.innerHTML = '';

  const placeholderOption = document.createElement('option');
  placeholderOption.value = '';
  placeholderOption.textContent = 'New tab';
  placeholderOption.selected = true;
  select.append(placeholderOption);

  profiles.forEach((profile) => {
    const option = document.createElement('option');
    option.value = profile.id;
    option.textContent = profile.displayName;
    select.append(option);
  });

  select.disabled = profiles.length === 0;
}

export function resetProfilePicker(select: HTMLSelectElement): void {
  select.value = '';
}

export function renderTabs(
  tabStrip: HTMLElement,
  sessions: SessionDescriptor[],
  activeSessionId: string | null,
  onActivate: (sessionId: string) => void,
): void {
  tabStrip.innerHTML = '';

  sessions.forEach((session) => {
    const tabButton = document.createElement('button');
    tabButton.className = `tab${session.sessionId === activeSessionId ? ' is-active' : ''}`;
    tabButton.type = 'button';
    tabButton.title = `${session.title} (${session.profileId})`;
    tabButton.setAttribute('aria-pressed', String(session.sessionId === activeSessionId));

    const title = document.createElement('span');
    title.className = 'tab__title';
    title.textContent = session.title;
    tabButton.append(title);

    tabButton.addEventListener('click', () => onActivate(session.sessionId));
    tabStrip.append(tabButton);
  });
}

export function showError(errorBanner: HTMLElement, statusLine: HTMLElement, message: string): void {
  errorBanner.textContent = message;
  errorBanner.classList.remove('is-hidden');
  statusLine.textContent = message;
}

export function clearError(errorBanner: HTMLElement): void {
  errorBanner.textContent = '';
  errorBanner.classList.add('is-hidden');
}
