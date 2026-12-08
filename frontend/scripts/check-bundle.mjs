// Post-build check on the browser bundle (.next/static): the backend URL and
// development mocks must not be in it.
// The backend URL is taken from BACKEND_URL and from the rewrites stored by the
// build. Run it after `npm run build`.
import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";

const STATIC_DIR = ".next/static";
const MANIFEST = ".next/routes-manifest.json";

if (!existsSync(STATIC_DIR) || !existsSync(MANIFEST)) {
  console.error("check-bundle: no build found. Run `npm run build` first.");
  process.exit(1);
}

const { rewrites } = JSON.parse(readFileSync(MANIFEST, "utf8"));
const destinations = (
  Array.isArray(rewrites) ? rewrites : Object.values(rewrites ?? {}).flat()
)
  .map((rewrite) => rewrite.destination)
  .filter((destination) => /^https?:\/\//.test(destination));

const backendUrls = [process.env.BACKEND_URL?.trim(), ...destinations].filter(
  Boolean,
);
// match on host:port, so a rewritten or re-joined URL is still found
const forbidden = new Set(backendUrls.map((url) => new URL(url).host));
if (forbidden.size === 0) {
  console.warn(
    "check-bundle: no backend URL configured, only the mock check runs.",
  );
}
forbidden.add("mockServiceWorker");

function* files(dir) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* files(path);
    else yield path;
  }
}

let scanned = 0;
let hits = 0;
for (const path of files(STATIC_DIR)) {
  scanned += 1;
  const content = readFileSync(path, "utf8");
  for (const text of forbidden) {
    if (content.includes(text)) {
      hits += 1;
      console.error(`check-bundle: "${text}" found in ${path}`);
    }
  }
}

if (hits > 0) process.exit(1);
console.log(
  `check-bundle: ${scanned} files clean (checked: ${[...forbidden].join(", ")}).`,
);
