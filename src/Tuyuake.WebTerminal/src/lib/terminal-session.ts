import { FitAddon } from '@xterm/addon-fit';
import { Unicode11Addon } from '@xterm/addon-unicode11';
import { WebLinksAddon } from '@xterm/addon-web-links';
import { WebglAddon } from '@xterm/addon-webgl';
import { Terminal } from '@xterm/xterm';
import type { HostBridge } from './bridge';
import type { AppearanceState } from './frontend-types';
import type { SessionDescriptor } from './session-state';

export interface SessionContext {
  terminal: Terminal;
  fitAddon: FitAddon;
  container: HTMLDivElement;
  profileId: string;
  title: string;
  isOpened: boolean;
}

export interface SessionSize {
  cols: number;
  rows: number;
}

export function createSessionContext(
  session: SessionDescriptor,
  appearance: AppearanceState,
  bridge: HostBridge,
  reportStatus: (message: string) => void,
): SessionContext {
  const container = document.createElement('div');
  container.className = 'terminal-pane';

  const terminal = new Terminal({
    allowTransparency: true,
    allowProposedApi: true,
    fontFamily: appearance.fontFamily,
    fontSize: appearance.fontSize,
    theme: createTerminalTheme(),
  });

  const fitAddon = new FitAddon();
  terminal.loadAddon(fitAddon);

  const unicodeAddon = new Unicode11Addon();
  terminal.loadAddon(unicodeAddon);
  terminal.unicode.activeVersion = '11';

  terminal.loadAddon(
    new WebLinksAddon((_, uri) => {
      bridge.postMessage({
        type: 'requestOpenLink',
        url: uri,
      });
    }),
  );

  if (appearance.useWebGlRenderer) {
    try {
      terminal.loadAddon(new WebglAddon());
    } catch {
      reportStatus('WebGL renderer unavailable. Falling back to the default renderer.');
    }
  }

  terminal.onData((data) => {
    bridge.postMessage({
      type: 'writeInput',
      sessionId: session.sessionId,
      data,
    });
  });

  return {
    terminal,
    fitAddon,
    container,
    profileId: session.profileId,
    title: session.title,
    isOpened: false,
  };
}

export function showSessionContext(sessionContext: SessionContext, terminalHost: HTMLElement): SessionSize {
  terminalHost.innerHTML = '';
  terminalHost.append(sessionContext.container);

  if (!sessionContext.isOpened) {
    sessionContext.terminal.open(sessionContext.container);
    sessionContext.isOpened = true;
  }

  sessionContext.fitAddon.fit();
  return {
    cols: sessionContext.terminal.cols,
    rows: sessionContext.terminal.rows,
  };
}

export function resizeSessionContext(sessionContext: SessionContext): SessionSize {
  sessionContext.fitAddon.fit();
  return {
    cols: sessionContext.terminal.cols,
    rows: sessionContext.terminal.rows,
  };
}

export function writeSessionOutput(sessionContext: SessionContext, data: string): void {
  sessionContext.terminal.write(data);
}

export function disposeSessionContext(sessionContext: SessionContext): void {
  sessionContext.terminal.dispose();
}

export function applyAppearanceToSession(
  sessionContext: SessionContext,
  appearance: AppearanceState,
): void {
  sessionContext.terminal.options.fontFamily = appearance.fontFamily;
  sessionContext.terminal.options.fontSize = appearance.fontSize;
  sessionContext.terminal.options.theme = createTerminalTheme();
}

function createTerminalTheme() {
  return {
    background: '#05080d',
    foreground: '#e5e7eb',
    cursor: '#93c5fd',
    selectionBackground: 'rgba(148, 163, 184, 0.28)',
  };
}
