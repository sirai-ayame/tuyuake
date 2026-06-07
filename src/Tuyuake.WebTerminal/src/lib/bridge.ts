export interface HostBridge {
  onMessage(handler: (payload: unknown) => void): void;
  postMessage(payload: unknown): void;
}

declare global {
  interface Window {
    chrome?: {
      webview?: {
        addEventListener(
          event: 'message',
          handler: (event: { data: unknown }) => void,
        ): void;
        postMessage(payload: unknown): void;
      };
    };
  }
}

export function createBridge(): HostBridge {
  const webview = window.chrome?.webview;

  if (!webview) {
    return {
      onMessage: () => {},
      postMessage: (payload) => console.info('bridge unavailable', payload),
    };
  }

  return {
    onMessage: (handler) => {
      webview.addEventListener('message', (event) => {
        const payload = typeof event.data === 'string'
          ? tryParseJson(event.data)
          : event.data;
        handler(payload);
      });
    },
    postMessage: (payload) => {
      webview.postMessage(payload);
    },
  };
}

function tryParseJson(payload: string): unknown {
  try {
    return JSON.parse(payload);
  } catch {
    return payload;
  }
}
