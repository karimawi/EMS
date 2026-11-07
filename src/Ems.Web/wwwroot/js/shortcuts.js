// Ctrl+K (or ⌘K on a Mac) opens the command palette from anywhere in the app.
let listener;

export function listen(palette) {
  stop();
  listener = event => {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
      event.preventDefault();
      palette.invokeMethodAsync("OpenFromShortcut");
    }
  };
  document.addEventListener("keydown", listener);
}

export function stop() {
  if (listener) {
    document.removeEventListener("keydown", listener);
    listener = undefined;
  }
}
