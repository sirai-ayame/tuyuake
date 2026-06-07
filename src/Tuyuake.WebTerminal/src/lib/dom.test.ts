import { describe, expect, it, vi } from 'vitest';
import { populateProfiles, renderTabs } from './dom';

describe('dom helpers', () => {
  it('renders compact tabs with an active state', () => {
    document.body.innerHTML = '<div id="tabs"></div>';
    const tabStrip = document.querySelector<HTMLElement>('#tabs');
    const onActivate = vi.fn();

    if (!tabStrip) {
      throw new Error('tab strip missing');
    }

    renderTabs(
      tabStrip,
      [
        { sessionId: '1', profileId: 'pwsh', title: 'pwsh', isActive: true },
        { sessionId: '2', profileId: 'cmd', title: 'cmd', isActive: false },
      ],
      '1',
      onActivate,
    );

    const tabs = [...tabStrip.querySelectorAll<HTMLButtonElement>('button.tab')];
    expect(tabs).toHaveLength(2);
    expect(tabs[0].classList.contains('is-active')).toBe(true);
    expect(tabs[0].querySelector('.tab__title')?.textContent).toBe('pwsh');

    tabs[1].click();
    expect(onActivate).toHaveBeenCalledWith('2');
  });

  it('renders profiles and selects the default one', () => {
    document.body.innerHTML = '<select id="profiles"></select>';
    const profileSelect = document.querySelector<HTMLSelectElement>('#profiles');

    if (!profileSelect) {
      throw new Error('profile select missing');
    }

    populateProfiles(
      profileSelect,
      [
        { id: 'pwsh', displayName: 'PowerShell 7', defaultTabTitle: 'pwsh' },
        { id: 'cmd', displayName: 'Command Prompt', defaultTabTitle: 'cmd' },
      ],
    );

    expect(profileSelect.options).toHaveLength(3);
    expect(profileSelect.value).toBe('');
    expect(profileSelect.options[0].text).toBe('New tab');
  });
});
