// Keeps the demo's database in this browser between visits: one copy, labelled with the schema it was made for.
const name = "ems-demo";
const table = "copies";
const key = "current";

function open() {
    return new Promise((resolve, reject) => {
        const request = indexedDB.open(name, 1);
        request.onupgradeneeded = () => request.result.createObjectStore(table);
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
    });
}

async function run(mode, work) {
    const db = await open();
    try {
        return await new Promise((resolve, reject) => {
            const transaction = db.transaction(table, mode);
            const result = work(transaction.objectStore(table));
            transaction.oncomplete = () => resolve(result.result);
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    } finally {
        db.close();
    }
}

/** The saved database, or null when there's none for this schema. */
export async function load(version) {
    const copy = await run("readonly", store => store.get(key));
    return copy && copy.version === version ? copy.bytes : null;
}

export function save(version, bytes) {
    return run("readwrite", store => store.put({ version, bytes, savedAt: new Date().toISOString() }, key));
}

export function clear() {
    return run("readwrite", store => store.delete(key));
}
