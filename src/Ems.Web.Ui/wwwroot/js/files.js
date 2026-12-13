// Takes a .NET stream and saves it as a file in the browser.
export async function download(fileName, streamReference) {
  const buffer = await streamReference.arrayBuffer();
  save(fileName, new Blob([buffer]));
}

export function print() {
  window.print();
}

// Saves an element as a PNG, drawn by the browser itself so it matches the page exactly. The drawing happens on a
// copy at its full printed size, so a phone gets the same picture as a laptop. The library comes with the app (see
// lib/html-to-image), so this works without the internet too.
export async function saveImage(element, fileName, width) {
  const { toBlob } = await imageLibrary();
  const holder = document.createElement("div");
  holder.style.cssText = `position: fixed; top: 0; left: -10000px; width: ${width}px; pointer-events: none;`;
  const copy = element.cloneNode(true);
  copy.classList.add("is-capture");
  holder.append(copy);
  document.body.append(holder);
  try {
    await document.fonts.ready;
    await Promise.all([...copy.querySelectorAll("img")].map(image => image.decode().catch(() => undefined)));
    const blob = await toBlob(copy, { pixelRatio: 2, backgroundColor: "#ffffff" });
    save(fileName, blob);
  } finally {
    holder.remove();
  }
}

let library;

function imageLibrary() {
  library ??= new Promise((resolve, reject) => {
    const script = document.createElement("script");
    script.src = "lib/html-to-image/html-to-image.js";
    script.onload = () => resolve(window.htmlToImage);
    script.onerror = () => {
      library = undefined;
      reject(new Error("The image library didn't load."));
    };
    document.head.append(script);
  });
  return library;
}

function save(fileName, blob) {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  anchor.click();
  anchor.remove();
  // Some browsers read the file after click() returns, so let go of it a moment later.
  setTimeout(() => URL.revokeObjectURL(url), 10000);
}
