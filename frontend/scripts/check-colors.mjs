// Token-only color rule: fails on any color that is not a design token.
// Usage: node scripts/check-colors.mjs [directory]   (default: src)
import { readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative, resolve } from "node:path";

const root = resolve(process.argv[2] ?? "src");
const TOKEN_FILE = "styles/tokens.css";

const NAMED = (
  "aliceblue antiquewhite aqua aquamarine azure beige bisque black blanchedalmond blue " +
  "blueviolet brown burlywood cadetblue chartreuse chocolate coral cornflowerblue cornsilk " +
  "crimson cyan darkblue darkcyan darkgoldenrod darkgray darkgreen darkgrey darkkhaki " +
  "darkmagenta darkolivegreen darkorange darkorchid darkred darksalmon darkseagreen " +
  "darkslateblue darkslategray darkslategrey darkturquoise darkviolet deeppink deepskyblue " +
  "dimgray dimgrey dodgerblue firebrick floralwhite forestgreen fuchsia gainsboro " +
  "ghostwhite gold goldenrod gray green greenyellow grey honeydew hotpink indianred indigo " +
  "ivory khaki lavender lavenderblush lawngreen lemonchiffon lightblue lightcoral lightcyan " +
  "lightgoldenrodyellow lightgray lightgreen lightgrey lightpink lightsalmon lightseagreen " +
  "lightskyblue lightslategray lightslategrey lightsteelblue lightyellow lime limegreen " +
  "linen magenta maroon mediumaquamarine mediumblue mediumorchid mediumpurple " +
  "mediumseagreen mediumslateblue mediumspringgreen mediumturquoise mediumvioletred " +
  "midnightblue mintcream mistyrose moccasin navajowhite navy oldlace olive olivedrab " +
  "orange orangered orchid palegoldenrod palegreen paleturquoise palevioletred papayawhip " +
  "peachpuff peru pink plum powderblue purple rebeccapurple red rosybrown royalblue " +
  "saddlebrown salmon sandybrown seagreen seashell sienna silver skyblue slateblue " +
  "slategray slategrey snow springgreen steelblue tan teal thistle tomato turquoise violet " +
  "wheat white whitesmoke yellow yellowgreen"
).replaceAll(" ", "|");

const UTILITY =
  "(?:bg|text|border(?:-[trblxyse])?|ring(?:-offset)?|outline|fill|stroke|decoration|accent|caret|shadow|from|via|to|divide|placeholder)";
const PALETTE =
  "slate|gray|zinc|neutral|stone|mauve|olive|mist|taupe|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose";

// CSS declarations, JS style properties and SVG attributes that take a color
const COLOR_PROPERTY =
  "(?:color|background(?:-color|Color)?|border[-\\w]*|outline(?:-color|Color)?|box-shadow|boxShadow|fill|stroke|[a-zA-Z]+Color)";

const RULES = [
  ["hex literal", /#(?:[0-9a-f]{8}|[0-9a-f]{6}|[0-9a-f]{3,4})(?![\w-])/gi],
  ["color function", /\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch|color)\(/gi],
  [
    "default palette class",
    new RegExp(
      `(?<![\\w-])${UTILITY}-(?:(?:${PALETTE})-\\d{2,3}|white|black)(?![\\w-])`,
      "g",
    ),
  ],
  [
    "named color",
    new RegExp(
      `(?<![\\w-])${COLOR_PROPERTY}\\s*[:=]\\s*[{"'\`]*[^;,"'\`}\\n]*?(?<![\\w-])(?:${NAMED})(?![\\w-])`,
      "g",
    ),
  ],
  ["named color", new RegExp(`-\\[(?:${NAMED})\\]`, "g")],
];

function* files(dir) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* files(path);
    else if (/\.(?:tsx?|jsx?|mjs|css)$/.test(name)) yield path;
  }
}

let hits = 0;
for (const path of files(root)) {
  const name = relative(root, path).replaceAll("\\", "/");
  if (name === TOKEN_FILE) continue;
  readFileSync(path, "utf8")
    .split(/\r?\n/)
    .forEach((line, index) => {
      for (const [label, pattern] of RULES) {
        for (const match of line.matchAll(pattern)) {
          hits += 1;
          console.error(`${name}:${index + 1}  ${label}: ${match[0]}`);
        }
      }
    });
}

if (hits > 0) {
  console.error(
    `\n${hits} color(s) outside the design tokens (${TOKEN_FILE}).`,
  );
  process.exit(1);
}
