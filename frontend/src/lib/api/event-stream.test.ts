import { describe, expect, it, vi } from "vitest";
import { readEventStream } from "./event-stream";

/** A connection that delivers these pieces and then ends. */
function streamOf(pieces: Uint8Array[], onCancel = () => {}): ReadableStream<Uint8Array> {
  const rest = [...pieces];
  return new ReadableStream(
    {
      pull(controller) {
        const piece = rest.shift();
        if (piece) controller.enqueue(piece);
        else controller.close();
      },
      cancel: onCancel,
    },
    { highWaterMark: 0 },
  );
}

async function readAll(stream: ReadableStream<Uint8Array>): Promise<unknown[]> {
  const events: unknown[] = [];
  for await (const event of readEventStream(stream)) events.push(event);
  return events;
}

const bytes = (text: string) => new TextEncoder().encode(text);

describe("readEventStream", () => {
  it("finds the events wherever the network cuts, also inside a Persian letter", async () => {
    const wire = bytes('data: {"text":"سلام"}\n\ndata: {"text":"[۲]"}\n\n');
    const expected = [{ text: "سلام" }, { text: "[۲]" }];

    for (let cut = 1; cut < wire.length; cut++) {
      const stream = streamOf([wire.slice(0, cut), wire.slice(cut)]);
      expect(await readAll(stream), `cut after ${cut} bytes`).toEqual(expected);
    }
  });

  it("skips comments and drops an event that was cut off", async () => {
    const stream = streamOf([bytes(': still here\n\ndata: {"n":1}\n\ndata: {"n":')]);

    expect(await readAll(stream)).toEqual([{ n: 1 }]);
  });

  it("ends the request when the reader has heard enough", async () => {
    const onCancel = vi.fn();
    const stream = streamOf([bytes('data: {"n":1}\n\n'), bytes('data: {"n":2}\n\n')], onCancel);

    for await (const event of readEventStream(stream)) {
      expect(event).toEqual({ n: 1 });
      break;
    }

    expect(onCancel).toHaveBeenCalledOnce();
  });
});
