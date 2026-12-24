// The columns of the project list (P6-T7): a large lead card with two smaller ones
// beside it, on 5 columns from lg; 2 columns at md. Whole class names: Tailwind finds them by scanning the source.
const half = "";
const fullAtMd = "md:col-span-2";
const three = "lg:col-span-3";
const two = "lg:col-span-2";
const five = "lg:col-span-5";
const twoRows = "lg:row-span-2";

/**
 * The span classes of card `index` out of `total`, so that no row has a hole:
 *
 *   [ 0: 3 columns, 2 rows ][ 1: 2 columns ]
 *   [                      ][ 2: 2 columns ]
 *   [ 3: 2 columns ][ 4: 3 columns         ]
 *   [ 5: 3 columns         ][ 6: 2 columns ]   … and a last card without a partner takes the whole row.
 */
export function showcaseSpan(index: number, total: number): string[] {
  if (total === 1) return [fullAtMd, five];
  if (total === 2) return [fullAtMd, index === 0 ? three : two];
  if (index === 0) return [fullAtMd, three, twoRows];

  // At md the lead has a row of its own and the others pair up after it.
  const md = index === total - 1 && index % 2 === 1 ? fullAtMd : half;
  if (index <= 2) return [md, two].filter(Boolean);

  const position = index - 3;
  if (index === total - 1 && position % 2 === 0) return [md, five].filter(Boolean);
  const wideFirst = Math.floor(position / 2) % 2 === 1;
  const isFirst = position % 2 === 0;
  return [md, isFirst === wideFirst ? three : two].filter(Boolean);
}
