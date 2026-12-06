const key = "moorhaven.playerSession";

export function saveSession({ accessToken, expiresIn }) {
    if (!accessToken || !Number.isFinite(expiresIn) || expiresIn <= 0) {
        throw new Error("Invalid login response");
    }
    sessionStorage.setItem(key, JSON.stringify({ accessToken, expiresAt: Date.now() + expiresIn * 1000 }));
}

export function clearSession() {
    sessionStorage.removeItem(key);
}

export function readSession() {
    try {
        const session = JSON.parse(sessionStorage.getItem(key));
        if (session?.accessToken && session.expiresAt > Date.now()) return session;
        clearSession();
    } catch {
        // Storage can be unavailable in a restricted browser.
    }
    return null;
}
