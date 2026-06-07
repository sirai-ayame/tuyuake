export interface AppearanceState {
  theme: string;
  fontFamily: string;
  fontSize: number;
  opacity: number;
  useWebGlRenderer: boolean;
}

export interface KeybindingState {
  newTab: string;
  closeTab: string;
  nextTab: string;
  previousTab: string;
}
