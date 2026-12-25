/**
 * The events of a Server-Sent Events answer, one by one as they arrive. EventSource, the browser's own reader, can only
 * send a GET without a body; this reads the answer to any request.
 *
 * On the wire an event is `data: {json}` and an empty line. A chunk of the network has nothing to do with an event: it
 * can end in the middle of one, even in the middle of a Persian letter (two bytes), so what is incomplete waits.
 */
export async function* readEventStream<T>(stream: ReadableStream<Uint8Array>): AsyncGenerator<T> {
  const reader = stream.getReader();
  const decoder = new TextDecoder();
  let waiting = "";

  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) return;

      const events = (waiting + decoder.decode(value, { stream: true })).split("\n\n");
      waiting = events.pop() ?? "";
      for (const event of events) {
        const data = event
          .split("\n")
          .filter((line) => line.startsWith("data:"))
          .map((line) => line.slice("data:".length))
          .join("\n");
        // An event without data is a comment that keeps the connection awake.
        if (data) yield JSON.parse(data) as T;
      }
    }
  } finally {
    // Whoever stops listening ends the request too. After a broken connection there is nothing left to end.
    await reader.cancel().catch(() => {});
  }
}
