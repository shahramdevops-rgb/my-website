// The real code behind a demo, as its page shows it. Each demo keeps copies in its own code-excerpt.ts;
// code-excerpt.test.ts fails when a line of one is no longer in the file named with it. (P11's X-Ray mode will extract
// such parts at build time.)

const repository = "https://github.com/shahramdevops-rgb/my-website/blob/main";

export type CodeExcerpt = { language: "C#" | "SQL"; file: string; url: string; code: string };

export function excerpt(
  language: CodeExcerpt["language"],
  file: string,
  code: string,
): CodeExcerpt {
  return { language, file, url: `${repository}/${file}`, code };
}
