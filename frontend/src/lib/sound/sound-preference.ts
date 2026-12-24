// UI sound on/off (P3-T9): the mechanical-keyboard sound of the home page's keyboard. Off by default (P3-T17): a site
// that makes noise nobody asked for is annoying, so only a visitor who presses the switch hears it. The choice lives
// in localStorage and is mirrored as data-sound="on" on <html> by the pre-paint script, so the switch's icon is right
// before React runs (the same pattern as the theme, src/lib/theme/theme.ts).

export const soundStorageKey = "sound";

/** The attribute on <html>; present (with "on") only when the visitor switched the sound on. */
const attribute = "data-sound";

/** Fired on window when the choice changes in this tab; other tabs hear the `storage` event. */
const changeEvent = "soundchange";

/** Source of the pre-paint script's sound part (plain ES5, see themeScript). */
export const soundScript =
  `(function(){try{if(localStorage.getItem(${JSON.stringify(soundStorageKey)})==="on")` +
  `document.documentElement.setAttribute(${JSON.stringify(attribute)},"on")}catch(e){}})()`;

/** Whether the sound is on now. */
export function soundEnabled(): boolean {
  return document.documentElement.getAttribute(attribute) === "on";
}

/** Turns the sound on or off, remembers it, and tells every subscriber. */
export function setSoundEnabled(enabled: boolean): void {
  if (enabled) document.documentElement.setAttribute(attribute, "on");
  else document.documentElement.removeAttribute(attribute);

  try {
    if (enabled) localStorage.setItem(soundStorageKey, "on");
    else localStorage.removeItem(soundStorageKey);
  } catch {
    // Storage blocked: the switch still works for this page view.
  }
  window.dispatchEvent(new Event(changeEvent));
}

/** Calls `onChange` when the choice changes, here or in another tab (for useSyncExternalStore). */
export function subscribeToSound(onChange: () => void): () => void {
  const fromOtherTab = (event: StorageEvent) => {
    if (event.key !== soundStorageKey) return;
    if (event.newValue === "on") document.documentElement.setAttribute(attribute, "on");
    else document.documentElement.removeAttribute(attribute);
    onChange();
  };

  window.addEventListener(changeEvent, onChange);
  window.addEventListener("storage", fromOtherTab);
  return () => {
    window.removeEventListener(changeEvent, onChange);
    window.removeEventListener("storage", fromOtherTab);
  };
}
