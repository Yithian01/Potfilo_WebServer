import { clearSession, readSession } from "./shared/auth.js";

let expiryTimer;
function showMenu() {
    clearTimeout(expiryTimer);
    const session = readSession();
    document.querySelector("#guest").hidden = Boolean(session);
    document.querySelector("#player").hidden = !session;
    if (session) expiryTimer = setTimeout(showMenu, session.expiresAt - Date.now());
}

document.querySelector("#logout").addEventListener("click", () => {
    clearSession();
    showMenu();
    document.querySelector("#guest a").focus();
});
window.addEventListener("pageshow", showMenu);
