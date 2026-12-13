// The lobby's "later" board shows as many rows as fit on the screen and pages through the rest. This works out how
// many rows fit, both on their own and with the time line under them, and tells the page whenever that changes:
// when the window is resized, when the sections above grow or shrink, or when the fonts arrive.
let current;

export function watch(root, page) {
  unwatch();
  const state = { root, page, last: "", body: null, probe: null };
  state.observer = new ResizeObserver(() => measure(state));
  state.observer.observe(root);
  current = state;
  measure(state);
}

// For when the board has just appeared on the page, which doesn't always resize anything.
export function refresh() {
  if (current) {
    measure(current);
  }
}

export function unwatch() {
  current?.observer.disconnect();
  current = undefined;
}

function measure(state) {
  const body = state.root.querySelector(".ems-lobby-later-body");
  const probe = body?.querySelector(".ems-lobby-probe") ?? null;
  follow(state, "body", body);
  follow(state, "probe", probe);

  const timeline = body?.querySelector(".ems-lobby-timeline");
  if (!body || !probe || !timeline) {
    return;
  }

  const row = probe.getBoundingClientRect().height;
  if (row <= 0) {
    return;
  }

  // A pixel of slack, so rounding never costs a whole row.
  const space = body.clientHeight + 1;
  const below = timeline.getBoundingClientRect().height + (parseFloat(getComputedStyle(timeline).marginTop) || 0);
  const alone = Math.max(1, Math.floor(space / row));
  const withTimeline = Math.max(1, Math.floor((space - below) / row));
  const key = `${alone}:${withTimeline}`;
  if (key !== state.last) {
    state.last = key;
    state.page.invokeMethodAsync("FitRows", alone, withTimeline);
  }
}

// Watches the element now in that place on the page, and stops watching the one it replaced.
function follow(state, name, element) {
  if (state[name] === element) {
    return;
  }

  if (state[name]) {
    state.observer.unobserve(state[name]);
  }

  if (element) {
    state.observer.observe(element);
  }

  state[name] = element;
}
