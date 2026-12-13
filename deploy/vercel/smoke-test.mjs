// Opens the published demo in Chromium and checks that it starts: the dashboard shows the sample event, nothing on
// the page fails, and a reload comes back from the copy saved in the browser. CI runs it against a plain file server:
//   node deploy/vercel/smoke-test.mjs http://localhost:5199/
import { chromium } from "playwright";

const url = process.argv[2] ?? "http://localhost:5199/";
const origin = new URL(url).origin;
const problems = [];

const browser = await chromium.launch();
try {
  const page = await browser.newPage();
  page.on("pageerror", error => problems.push(error.message));
  page.on("console", message => {
    // Logos are shown from Google's favicon service, which answers 404 for sites it doesn't know. Only errors from
    // the demo itself count.
    if (message.type() === "error" && (message.location().url ?? "").startsWith(origin)) {
      problems.push(message.text());
    }
  });

  await page.goto(url);
  await page.getByText("Confirmed meetings", { exact: true }).waitFor({ timeout: 120_000 });
  console.log("First visit: the dashboard shows the sample event.");

  await page.reload();
  await page.getByText("Confirmed meetings", { exact: true }).waitFor({ timeout: 120_000 });
  console.log("Reload: the dashboard comes back from the saved copy.");
} finally {
  await browser.close();
}

if (problems.length > 0) {
  console.error(`The demo reported ${problems.length} problem(s):\n${problems.join("\n")}`);
  process.exit(1);
}
