import { describe, expect, it } from 'vitest';
import {
  activateSession,
  applyBootstrapState,
  closeSession,
  createInitialState,
  upsertSession,
} from './session-state';
import { matchesShortcut } from './shortcuts';

describe('session state', () => {
  it('hydrates from bootstrap payload', () => {
    const state = applyBootstrapState(createInitialState(), {
      defaultProfileId: 'pwsh',
      profiles: [{ id: 'pwsh', displayName: 'PowerShell 7', defaultTabTitle: 'pwsh' }],
      sessions: [{ sessionId: '1', profileId: 'pwsh', title: 'pwsh', isActive: true }],
    });

    expect(state.defaultProfileId).toBe('pwsh');
    expect(state.activeSessionId).toBe('1');
  });

  it('upserts and closes sessions', () => {
    let state = createInitialState();
    state = upsertSession(state, { sessionId: '1', profileId: 'pwsh', title: 'pwsh', isActive: true }, true);
    state = upsertSession(state, { sessionId: '2', profileId: 'cmd', title: 'cmd', isActive: false }, false);
    state = activateSession(state, '2');
    state = closeSession(state, '2');

    expect(state.sessions).toHaveLength(1);
    expect(state.activeSessionId).toBe('1');
  });
});

describe('shortcuts', () => {
  it('matches Ctrl+Shift+T', () => {
    const keyboardEvent = new KeyboardEvent('keydown', {
      ctrlKey: true,
      shiftKey: true,
      key: 't',
    });

    expect(matchesShortcut(keyboardEvent, 'Ctrl+Shift+T')).toBe(true);
  });
});
