import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { FakeEventSource } from "./fake-event-source";
import { watchGym } from "./watch-gym";

const api = vi.hoisted(() => ({ GET: vi.fn() }));
vi.mock("@/lib/api/browser", () => ({ browserApi: api }));

const picture = (name: string) => ({ takenAt: name });
const onGym = vi.fn();
const onConnection = vi.fn();
let stop = () => {};

const states = () => onConnection.mock.calls.map(([state]) => state as string);
const wait = (ms: number) => vi.advanceTimersByTimeAsync(ms);

beforeEach(() => {
  vi.resetAllMocks();
  vi.useFakeTimers();
  vi.stubGlobal("EventSource", FakeEventSource);
  FakeEventSource.reset();
  api.GET.mockResolvedValue({ data: picture("read") });
  stop = watchGym({ onGym, onConnection });
});

afterEach(() => {
  stop();
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

describe("watchGym", () => {
  it("passes on every picture of the stream and never asks for one itself", async () => {
    FakeEventSource.last.send(picture("first"));
    await wait(25_000);
    FakeEventSource.last.send(picture("second"));
    await wait(25_000);

    expect(FakeEventSource.last.url).toBe("/api/demos/gym/stream");
    expect(onGym.mock.calls).toEqual([[picture("first")], [picture("second")]]);
    expect(states()).toEqual(["live", "live"]);
    expect(api.GET).not.toHaveBeenCalled();
  });

  it("reads the gym when the stream is refused, and tries the stream again after each reading", async () => {
    FakeEventSource.last.refuse();
    await wait(0);
    expect(onGym).toHaveBeenLastCalledWith(picture("read"));
    expect(states()).toEqual(["polling"]);

    await wait(5_000);
    expect(FakeEventSource.opened).toHaveLength(2);
    FakeEventSource.last.refuse();
    await wait(0);
    expect(api.GET).toHaveBeenCalledTimes(2);

    await wait(5_000);
    FakeEventSource.last.send(picture("live again"));
    expect(states()).toEqual(["polling", "polling", "live"]);
    expect(onGym).toHaveBeenLastCalledWith(picture("live again"));
  });

  it.each([
    ["never says anything", 5_000, () => {}],
    ["falls silent", 40_000, () => FakeEventSource.last.send(picture("first"))],
  ])("doesn't trust a stream that %s", async (_, patience, begin) => {
    begin();
    const [stream] = FakeEventSource.opened;

    await wait(patience - 1);
    expect(api.GET).not.toHaveBeenCalled();
    await wait(1);

    expect(api.GET).toHaveBeenCalledTimes(1);
    expect(stream?.readyState).toBe(FakeEventSource.CLOSED);
    expect(states().at(-1)).toBe("polling");
  });

  it("leaves the browser time to connect again, but not for ever", async () => {
    FakeEventSource.last.send(picture("first"));
    FakeEventSource.last.drop();
    await wait(3_000);
    // A failed try of the browser doesn't start the clock again.
    FakeEventSource.last.drop();
    await wait(6_999);
    expect(states()).toEqual(["live", "reconnecting"]);
    expect(FakeEventSource.opened).toHaveLength(1);

    await wait(1);
    expect(states()).toEqual(["live", "reconnecting", "polling"]);
  });

  it("is live again as soon as the browser is", async () => {
    FakeEventSource.last.send(picture("first"));
    FakeEventSource.last.drop();
    await wait(3_000);
    FakeEventSource.last.send(picture("second"));
    await wait(20_000);

    expect(states()).toEqual(["live", "reconnecting", "live"]);
    expect(api.GET).not.toHaveBeenCalled();
  });

  it("says that the server doesn't answer, and keeps trying", async () => {
    api.GET.mockRejectedValue(new TypeError("Failed to fetch"));
    FakeEventSource.last.refuse();
    await wait(0);
    expect(states()).toEqual(["offline"]);
    expect(onGym).not.toHaveBeenCalled();

    await wait(5_000);
    expect(FakeEventSource.opened).toHaveLength(2);
  });

  it("does nothing any more once it is stopped, not even with an answer that was on its way", async () => {
    let answer: (value: unknown) => void = () => {};
    api.GET.mockReturnValue(new Promise((resolve) => (answer = resolve)));
    FakeEventSource.last.refuse();

    stop();
    answer({ data: picture("late") });
    await wait(60_000);

    expect(onGym).not.toHaveBeenCalled();
    expect(onConnection).not.toHaveBeenCalled();
    expect(FakeEventSource.opened).toHaveLength(1);
  });

  it("closes the stream when it is stopped", async () => {
    FakeEventSource.last.send(picture("first"));

    stop();
    await wait(60_000);

    expect(FakeEventSource.last.readyState).toBe(FakeEventSource.CLOSED);
    expect(api.GET).not.toHaveBeenCalled();
  });
});
