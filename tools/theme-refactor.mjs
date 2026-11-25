import { readFileSync, writeFileSync } from "node:fs";

const files = [
  "wwwroot/css/site.css",
  "wwwroot/css/study.css",
  "wwwroot/css/lesson.css",
  "wwwroot/css/about.css",
  "wwwroot/css/privacy.css",
];

// Legacy dark-theme surfaces and text colours. These hex values are only used
// inside `html[data-dashboard-theme="dark"]` rules, so they can be migrated
// globally without touching the light theme.
const replacements = [
  ["#111827", "#0B1220"],
  ["#1e293b", "#17243A"],
  ["#172234", "#111C2E"],
  ["#263449", "#24344D"],
  ["#334155", "#2B3A52"],
  ["#475569", "#3A4B66"],
  ["#172554", "#0F1B2D"],
  ["#e7ecf5", "#E2E8F0"],
  ["#c4cede", "#CBD5E1"],
  ["#aab5c8", "#94A3B8"],
  ["#d1d9e8", "#B8C4D6"],
];

for (const file of files) {
  let css = readFileSync(file, "utf8");
  let count = 0;
  for (const [from, to] of replacements) {
    const pattern = new RegExp(from, "gi");
    const matches = css.match(pattern);
    if (!matches) continue;
    count += matches.length;
    css = css.replace(pattern, to);
  }
  writeFileSync(file, css);
  console.log(`${file}: ${count} replacements`);
}
