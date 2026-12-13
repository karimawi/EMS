// How wide a picture is, or 0 when it doesn't load. A page may show another site's picture but not read it, so
// loading it into an image is the only way the demo can tell what a favicon service has. Answers are remembered for a
// few hours, as the server app does, so a site the service doesn't know isn't asked about on every visit.
const remembered = "ems-demo-icon-widths";
const rememberFor = 6 * 60 * 60 * 1000;

function recall() {
    try {
        return JSON.parse(localStorage.getItem(remembered)) ?? {};
    } catch {
        return {};
    }
}

function remember(url, width) {
    try {
        const now = Date.now();
        const all = Object.fromEntries(Object.entries(recall()).filter(([, answer]) => now - answer.at < rememberFor));
        all[url] = { width, at: now };
        localStorage.setItem(remembered, JSON.stringify(all));
    } catch {
        // Storage is full or turned off: the next visit just asks again.
    }
}

function load(url, timeoutMs) {
    return new Promise(resolve => {
        const image = new Image();
        const timer = setTimeout(() => finish(null), timeoutMs);
        function finish(width) {
            clearTimeout(timer);
            image.onload = image.onerror = null;
            resolve(width);
        }
        image.referrerPolicy = "no-referrer";
        image.onload = () => finish(image.naturalWidth);
        image.onerror = () => finish(0);
        image.src = url;
    });
}

export async function widthOf(url, timeoutMs) {
    const known = recall()[url];
    if (known && Date.now() - known.at < rememberFor) {
        return known.width;
    }

    const width = await load(url, timeoutMs);
    if (width === null) {
        return 0; // too slow this time, which says nothing about the site
    }

    remember(url, width);
    return width;
}
