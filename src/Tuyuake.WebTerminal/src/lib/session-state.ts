export interface ProfileDescriptor {
  id: string;
  displayName: string;
  defaultTabTitle: string;
  icon?: string | null;
}

export interface SessionDescriptor {
  sessionId: string;
  profileId: string;
  title: string;
  isActive: boolean;
  exitCode?: number;
}

export interface AppState {
  defaultProfileId: string | null;
  profiles: ProfileDescriptor[];
  sessions: SessionDescriptor[];
  activeSessionId: string | null;
}

export function createInitialState(): AppState {
  return {
    defaultProfileId: null,
    profiles: [],
    sessions: [],
    activeSessionId: null,
  };
}

export function applyBootstrapState(
  state: AppState,
  payload: { defaultProfileId: string; profiles: ProfileDescriptor[]; sessions: SessionDescriptor[] },
): AppState {
  const activeSession = payload.sessions.find((session) => session.isActive)?.sessionId ?? null;
  return {
    defaultProfileId: payload.defaultProfileId,
    profiles: payload.profiles,
    sessions: payload.sessions,
    activeSessionId: activeSession,
  };
}

export function upsertSession(
  state: AppState,
  session: SessionDescriptor,
  setActive: boolean,
): AppState {
  const sessions = state.sessions.filter((entry) => entry.sessionId !== session.sessionId);
  sessions.push(session);
  return {
    ...state,
    sessions,
    activeSessionId: setActive ? session.sessionId : state.activeSessionId,
  };
}

export function activateSession(state: AppState, sessionId: string): AppState {
  return {
    ...state,
    activeSessionId: sessionId,
    sessions: state.sessions.map((session) => ({
      ...session,
      isActive: session.sessionId === sessionId,
    })),
  };
}

export function closeSession(state: AppState, sessionId: string): AppState {
  const sessions = state.sessions.filter((session) => session.sessionId !== sessionId);
  return {
    ...state,
    sessions,
    activeSessionId: state.activeSessionId === sessionId ? sessions.at(-1)?.sessionId ?? null : state.activeSessionId,
  };
}
