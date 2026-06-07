import { createBridge } from './lib/bridge';
import { clearError, populateProfiles, renderTabs, requireElements, resetProfilePicker, showError } from './lib/dom';
import type { AppearanceState, KeybindingState } from './lib/frontend-types';
import {
  activateSession,
  applyBootstrapState,
  closeSession,
  createInitialState,
  type ProfileDescriptor,
  type SessionDescriptor,
  upsertSession,
} from './lib/session-state';
import { matchesShortcut } from './lib/shortcuts';
import {
  applyAppearanceToSession,
  createSessionContext,
  disposeSessionContext as disposeTerminalSessionContext,
  resizeSessionContext,
  showSessionContext,
  writeSessionOutput,
  type SessionContext,
} from './lib/terminal-session';
import './styles/main.css';

const bridge = createBridge();
const elements = requireElements();

let state = createInitialState();
let appearance: AppearanceState = {
  theme: 'system',
  fontFamily: 'Cascadia Mono',
  fontSize: 14,
  opacity: 0.96,
  useWebGlRenderer: true,
};
let keybindings: KeybindingState = {
  newTab: 'Ctrl+Shift+T',
  closeTab: 'Ctrl+Shift+W',
  nextTab: 'Ctrl+PageDown',
  previousTab: 'Ctrl+PageUp',
};

const sessionContexts = new Map<string, SessionContext>();

window.addEventListener('error', (event) => {
  console.error('Unhandled frontend error', event.error ?? event.message);
  showError(elements.errorBanner, elements.statusLine, 'Frontend crashed while rendering the terminal.');
});

window.addEventListener('unhandledrejection', (event) => {
  console.error('Unhandled frontend rejection', event.reason);
  showError(elements.errorBanner, elements.statusLine, 'Frontend crashed while processing a terminal task.');
});

const resizeObserver = new ResizeObserver(() => {
  const activeSessionId = state.activeSessionId;
  if (!activeSessionId) {
    return;
  }

  const sessionContext = sessionContexts.get(activeSessionId);
  if (!sessionContext) {
    return;
  }

  const size = resizeSessionContext(sessionContext);
  bridge.postMessage({
    type: 'resizeSession',
    sessionId: activeSessionId,
    cols: size.cols,
    rows: size.rows,
  });
});

resizeObserver.observe(elements.terminalHost);

bridge.onMessage((payload) => {
  const message = payload as Record<string, unknown>;
  const type = String(message.type ?? '');

  try {
    switch (type) {
      case 'bootstrapState':
        handleBootstrapState(message);
        break;
      case 'settingsUpdated':
        handleSettingsUpdated(message);
        break;
      case 'sessionCreated':
        handleSessionCreated(message);
        break;
      case 'sessionOutput':
        handleSessionOutput(message);
        break;
      case 'sessionExited':
        handleSessionExited(message);
        break;
      case 'sessionActivated':
        handleSessionActivated(message);
        break;
      case 'sessionClosed':
        handleSessionClosed(message);
        break;
      case 'hostError':
        showError(elements.errorBanner, elements.statusLine, String(message.message ?? 'Unknown host error.'));
        break;
      case 'confirmOpenLink': {
        const url = String(message.url ?? '');
        const confirmed = window.confirm(`Open this link?\n${url}`);
        bridge.postMessage({
          type: 'openLinkConfirmationResult',
          url,
          confirmed,
        });
        break;
      }
    }
  } catch (error) {
    console.error(`Failed to handle host message ${type}`, error);
    const detail = error instanceof Error ? error.message : String(error);
    showError(elements.errorBanner, elements.statusLine, `Frontend failed while handling ${type}: ${detail}`);
  }
});

elements.profileSelect.addEventListener('change', () => {
  const profileId = elements.profileSelect.value;
  if (!profileId) {
    return;
  }

  elements.statusLine.textContent = `Starting ${profileId}...`;
  requestSession(profileId);
  resetProfilePicker(elements.profileSelect);
});

document.addEventListener('keydown', (event) => {
  if (matchesShortcut(event, keybindings.newTab)) {
    event.preventDefault();
    requestSession(getRequestedProfileId());
    return;
  }

  if (matchesShortcut(event, keybindings.closeTab) && state.activeSessionId) {
    event.preventDefault();
    bridge.postMessage({
      type: 'closeSession',
      sessionId: state.activeSessionId,
    });
    return;
  }

  if (matchesShortcut(event, keybindings.nextTab)) {
    event.preventDefault();
    cycleTab(1);
    return;
  }

  if (matchesShortcut(event, keybindings.previousTab)) {
    event.preventDefault();
    cycleTab(-1);
  }
});

bridge.postMessage({ type: 'frontendReady' });
elements.statusLine.textContent = 'Waiting for session...';

function handleBootstrapState(message: Record<string, unknown>): void {
  state = applyBootstrapState(state, {
    defaultProfileId: String(message.defaultProfileId),
    profiles: message.profiles as ProfileDescriptor[],
    sessions: message.sessions as SessionDescriptor[],
  });
  appearance = message.appearance as AppearanceState;
  keybindings = message.keybindings as KeybindingState;

  clearError(elements.errorBanner);
  applyAppearance();
  state.sessions.forEach((session) => ensureSessionContext(session));
  populateProfiles(elements.profileSelect, state.profiles);
  renderSessionTabs();

  if (state.sessions.length === 0 && state.defaultProfileId) {
    elements.statusLine.textContent = `Starting ${state.defaultProfileId}...`;
    requestSession(state.defaultProfileId);
    return;
  }

  if (state.sessions.length === 0 && state.profiles.length > 0) {
    const fallbackProfileId = state.profiles[0].id;
    elements.statusLine.textContent = `Starting ${fallbackProfileId}...`;
    requestSession(fallbackProfileId);
    return;
  }

  if (state.sessions.length === 0) {
    elements.statusLine.textContent = 'No terminal profiles are configured.';
    return;
  }

  if (state.activeSessionId) {
    showSession(state.activeSessionId);
  }
}

function handleSettingsUpdated(message: Record<string, unknown>): void {
  appearance = message.appearance as AppearanceState;
  keybindings = message.keybindings as KeybindingState;
  applyAppearance();
}

function handleSessionCreated(message: Record<string, unknown>): void {
  const session = {
    sessionId: String(message.sessionId),
    profileId: String(message.profileId),
    title: String(message.title),
    isActive: Boolean(message.isActive),
  };

  state = upsertSession(state, session, true);
  ensureSessionContext(session);
  clearError(elements.errorBanner);
  renderSessionTabs();
  showSession(session.sessionId);
  elements.statusLine.textContent = `Session ready: ${session.title}`;
}

function handleSessionOutput(message: Record<string, unknown>): void {
  const sessionId = String(message.sessionId);
  const sessionContext = sessionContexts.get(sessionId);
  if (sessionContext) {
    writeSessionOutput(sessionContext, String(message.data ?? ''));
  }
}

function handleSessionExited(message: Record<string, unknown>): void {
  const sessionId = String(message.sessionId);
  const exitCode = Number(message.exitCode ?? 0);
  const sessionContext = sessionContexts.get(sessionId);
  sessionContext?.terminal.writeln(`\r\n[process exited: ${exitCode}]`);
  elements.statusLine.textContent = `Session exited with code ${exitCode}.`;
}

function handleSessionActivated(message: Record<string, unknown>): void {
  const sessionId = String(message.sessionId);
  state = activateSession(state, sessionId);
  renderSessionTabs();
  showSession(sessionId);
}

function handleSessionClosed(message: Record<string, unknown>): void {
  const sessionId = String(message.sessionId);
  disposeSession(sessionId);
  state = closeSession(state, sessionId);
  renderSessionTabs();

  if (state.activeSessionId) {
    showSession(state.activeSessionId);
    return;
  }

  elements.terminalHost.innerHTML = '';
  elements.statusLine.textContent = 'No active sessions.';
}

function requestSession(profileId: string): void {
  bridge.postMessage({
    type: 'createSession',
    profileId,
  });
}

function getRequestedProfileId(): string {
  return getActiveProfileId() || state.defaultProfileId || state.profiles[0]?.id || 'pwsh';
}

function renderSessionTabs(): void {
  renderTabs(elements.tabStrip, state.sessions, state.activeSessionId, (sessionId) => {
    bridge.postMessage({
      type: 'activateSession',
      sessionId,
    });
  });
}

function ensureSessionContext(session: SessionDescriptor): SessionContext {
  const existing = sessionContexts.get(session.sessionId);
  if (existing) {
    return existing;
  }

  const context = createSessionContext(session, appearance, bridge, (message) => {
    elements.statusLine.textContent = message;
  });
  sessionContexts.set(session.sessionId, context);
  return context;
}

function showSession(sessionId: string): void {
  const session = state.sessions.find((entry) => entry.sessionId === sessionId);
  if (!session) {
    return;
  }

  const sessionContext = ensureSessionContext(session);
  if (!sessionContext) {
    return;
  }

  state = activateSession(state, sessionId);
  renderSessionTabs();

  const size = showSessionContext(sessionContext, elements.terminalHost);
  bridge.postMessage({
    type: 'resizeSession',
    sessionId,
    cols: size.cols,
    rows: size.rows,
  });
}

function disposeSession(sessionId: string): void {
  const sessionContext = sessionContexts.get(sessionId);
  if (!sessionContext) {
    return;
  }

  disposeTerminalSessionContext(sessionContext);
  sessionContexts.delete(sessionId);
}

function cycleTab(direction: 1 | -1): void {
  if (state.sessions.length === 0) {
    return;
  }

  const activeIndex = state.sessions.findIndex((session) => session.sessionId === state.activeSessionId);
  const nextIndex = activeIndex < 0
    ? 0
    : (activeIndex + direction + state.sessions.length) % state.sessions.length;
  const nextSession = state.sessions[nextIndex];

  bridge.postMessage({
    type: 'activateSession',
    sessionId: nextSession.sessionId,
  });
}

function applyAppearance(): void {
  document.documentElement.style.setProperty('--terminal-opacity', `${appearance.opacity}`);

  sessionContexts.forEach((sessionContext) => {
    applyAppearanceToSession(sessionContext, appearance);
  });
}

function getActiveProfileId(): string | null {
  if (!state.activeSessionId) {
    return null;
  }

  const activeSession = state.sessions.find((session) => session.sessionId === state.activeSessionId);
  return activeSession?.profileId ?? null;
}
