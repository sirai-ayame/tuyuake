export function matchesShortcut(event: KeyboardEvent, shortcut: string): boolean {
  const parts = shortcut.toLowerCase().split('+');
  const key = parts.at(-1) ?? '';

  return (
    event.ctrlKey === parts.includes('ctrl') &&
    event.shiftKey === parts.includes('shift') &&
    event.altKey === parts.includes('alt') &&
    normalizeKey(event.key) === normalizeKey(key)
  );
}

function normalizeKey(value: string): string {
  return value.toLowerCase().replace('pagedown', 'page down').replace('pageup', 'page up');
}
