// For tests: jsdom has no EventSource. The test plays the server and says what the browser would do.
export class FakeEventSource {
  static readonly CONNECTING = 0;
  static readonly OPEN = 1;
  static readonly CLOSED = 2;
  /** Every connection opened since `reset`, the newest last. */
  static opened: FakeEventSource[] = [];

  readyState: number = FakeEventSource.CONNECTING;
  onmessage: ((event: { data: string }) => void) | null = null;
  onerror: (() => void) | null = null;

  constructor(readonly url: string) {
    FakeEventSource.opened.push(this);
  }

  static reset(): void {
    FakeEventSource.opened = [];
  }

  static get last(): FakeEventSource {
    const last = FakeEventSource.opened.at(-1);
    if (!last) throw new Error("No EventSource was opened.");
    return last;
  }

  /** The server sends an event. */
  send(data: unknown): void {
    this.readyState = FakeEventSource.OPEN;
    this.onmessage?.({ data: JSON.stringify(data) });
  }

  /** The connection breaks; the browser is going to try again by itself. */
  drop(): void {
    this.readyState = FakeEventSource.CONNECTING;
    this.onerror?.();
  }

  /** The server refuses (204, or an error answer); the browser gives up. */
  refuse(): void {
    this.readyState = FakeEventSource.CLOSED;
    this.onerror?.();
  }

  close(): void {
    this.readyState = FakeEventSource.CLOSED;
  }
}
