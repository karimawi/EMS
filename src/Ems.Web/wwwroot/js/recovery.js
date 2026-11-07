// When the server ends a page's session after an error, Blazor shows #blazor-error-ui and the page stops responding.
// Most pages wait for someone to press Reload. A lobby screen has nobody in front of it, so it reloads by itself.
const errorUi = document.getElementById("blazor-error-ui");
let reloading = false;

if (errorUi) {
  new MutationObserver(() => {
    const shown = errorUi.style.display && errorUi.style.display !== "none";
    if (shown && !reloading && document.querySelector(".ems-kiosk")) {
      reloading = true;
      setTimeout(() => location.reload(), 10000);
    }
  }).observe(errorUi, { attributes: true, attributeFilter: ["style"] });
}
