// Prints an HTML file to an A4 PDF with the locally installed Chrome or Edge (via puppeteer-core),
// after the Mermaid diagrams in the page have finished rendering.
//
//   node print_pdf.cjs <input.html> <output.pdf>
//
// Set CHROME_PATH to use a specific browser executable.
const fs = require("fs");
const path = require("path");
const puppeteer = require("puppeteer-core");

function findBrowser() {
  const candidates = [
    process.env.CHROME_PATH,
    "C:/Program Files/Google/Chrome/Application/chrome.exe",
    "C:/Program Files (x86)/Google/Chrome/Application/chrome.exe",
    "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe",
    "C:/Program Files/Microsoft/Edge/Application/msedge.exe",
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    "/usr/bin/google-chrome",
    "/usr/bin/chromium",
  ].filter(Boolean);
  const found = candidates.find((p) => fs.existsSync(p));
  if (!found) throw new Error("Chrome or Edge not found; set CHROME_PATH.");
  return found;
}

(async () => {
  const [input, output] = process.argv.slice(2);
  if (!input || !output) {
    console.error("usage: node print_pdf.cjs <input.html> <output.pdf>");
    process.exit(2);
  }
  const browser = await puppeteer.launch({
    executablePath: findBrowser(),
    headless: true,
    args: ["--allow-file-access-from-files", "--no-first-run", "--disable-gpu"],
  });
  try {
    const page = await browser.newPage();
    page.on("pageerror", (e) => console.error("page error:", e.message));
    await page.goto("file:///" + path.resolve(input).replace(/\\/g, "/"), { waitUntil: "load", timeout: 120000 });
    // wait for the diagram renderer in the page (sets window.__diagramsDone)
    await page.waitForFunction("window.__diagramsDone === true", { timeout: 180000 });
    const failed = await page.evaluate("window.__diagramErrors || []");
    if (failed.length) console.error("diagram errors:\n" + failed.join("\n"));
    await page.evaluate("document.fonts.ready");
    await page.pdf({
      path: output,
      format: "A4",
      printBackground: true,
      preferCSSPageSize: true,
      displayHeaderFooter: false,
      tagged: false,
      timeout: 300000,
    });
    console.log("wrote " + output);
  } finally {
    await browser.close();
  }
})().catch((e) => {
  console.error(e);
  process.exit(1);
});
