// IndexedDB + Storage + File utilities for GymPilates Blazor WASM
(function () {
    const DB_NAME = "GymPilatesDB";
    const DB_VERSION = 1;
    const STORE_NAME = "collections";

    function openDb() {
        return new Promise((resolve, reject) => {
            const request = indexedDB.open(DB_NAME, DB_VERSION);
            request.onupgradeneeded = (e) => {
                const db = e.target.result;
                if (!db.objectStoreNames.contains(STORE_NAME)) {
                    db.createObjectStore(STORE_NAME, { keyPath: "name" });
                }
            };
            request.onsuccess = (e) => resolve(e.target.result);
            request.onerror = (e) => reject(e.target.error);
        });
    }

    window.gymDb = {
        getCollection: async function (collectionName) {
            const db = await openDb();
            return new Promise((resolve, reject) => {
                const tx = db.transaction(STORE_NAME, "readonly");
                const store = tx.objectStore(STORE_NAME);
                const req = store.get(collectionName);
                req.onsuccess = () => resolve(req.result ? req.result.data : null);
                req.onerror = () => reject(req.error);
            });
        },
        saveCollection: async function (collectionName, jsonData) {
            const db = await openDb();
            return new Promise((resolve, reject) => {
                const tx = db.transaction(STORE_NAME, "readwrite");
                const store = tx.objectStore(STORE_NAME);
                const req = store.put({ name: collectionName, data: jsonData, updatedAt: new Date().toISOString() });
                req.onsuccess = () => resolve(true);
                req.onerror = () => reject(req.error);
            });
        }
    };

    window.gymStorage = {
        getLocal: (key) => localStorage.getItem(key),
        setLocal: (key, val) => localStorage.setItem(key, val),
        removeLocal: (key) => localStorage.removeItem(key),
        getSession: (key) => sessionStorage.getItem(key),
        setSession: (key, val) => sessionStorage.setItem(key, val),
        removeSession: (key) => sessionStorage.removeItem(key),
        openExternal: (url) => window.open(url, "_blank", "noopener,noreferrer"),
        copyText: async (text) => {
            if (navigator.clipboard && navigator.clipboard.writeText) {
                await navigator.clipboard.writeText(text);
                return true;
            }
            const ta = document.createElement("textarea");
            ta.value = text;
            ta.style.position = "fixed";
            ta.style.opacity = "0";
            document.body.appendChild(ta);
            ta.select();
            document.execCommand("copy");
            document.body.removeChild(ta);
            return true;
        },
        downloadTextFile: (fileName, content, mimeType) => {
            const blob = new Blob([content], { type: mimeType || "application/json;charset=utf-8" });
            const url = URL.createObjectURL(blob);
            const a = document.createElement("a");
            a.href = url;
            a.download = fileName;
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            URL.revokeObjectURL(url);
        }
    };
})();
