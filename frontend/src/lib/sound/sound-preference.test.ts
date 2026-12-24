import { afterEach, describe, expect, it, vi } from "vitest";
import { setSoundEnabled, soundEnabled, soundScript, subscribeToSound } from "./sound-preference";

describe("sound preference", () => {
  afterEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute("data-sound");
  });

  it("is off by default", () => {
    expect(soundEnabled()).toBe(false);
  });

  it("remembers switching on and tells subscribers", () => {
    const onChange = vi.fn();
    const unsubscribe = subscribeToSound(onChange);

    setSoundEnabled(true);

    expect(soundEnabled()).toBe(true);
    expect(localStorage.getItem("sound")).toBe("on");
    expect(document.documentElement.dataset.sound).toBe("on");
    expect(onChange).toHaveBeenCalledOnce();
    unsubscribe();
  });

  it("forgets the choice when switched back off, so the default applies again", () => {
    setSoundEnabled(true);
    setSoundEnabled(false);

    expect(soundEnabled()).toBe(false);
    expect(localStorage.getItem("sound")).toBeNull();
  });

  it("the pre-paint script restores a sound that was switched on before React runs", () => {
    localStorage.setItem("sound", "on");

    new Function(soundScript)();

    expect(document.documentElement.dataset.sound).toBe("on");
  });

  // Before P3-T17 the sound was on by default and muting stored "off".
  it.each([null, "off"])(
    "the pre-paint script stays silent when the saved value is %s",
    (saved) => {
      if (saved) localStorage.setItem("sound", saved);

      new Function(soundScript)();

      expect(soundEnabled()).toBe(false);
    },
  );
});
