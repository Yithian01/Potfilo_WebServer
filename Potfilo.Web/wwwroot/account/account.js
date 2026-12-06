import { clearSession, readSession } from "../shared/auth.js";

const roster = document.querySelector("#roster");
const summary = document.querySelector("#summary");
const table = roster.querySelector("table");
const rows = table.querySelector("tbody");
const retry = document.querySelector("#retry");
const count = document.querySelector("#count");
const emptyGuide = document.querySelector("#empty-guide");
let request;
let expiryTimer;

function clearView() {
    request?.abort();
    clearTimeout(expiryTimer);
    rows.replaceChildren();
    summary.textContent = "";
    count.textContent = "";
    emptyGuide.hidden = true;
    retry.hidden = true;
    roster.hidden = true;
}

function leave(destination) {
    clearView();
    clearSession();
    location.replace(destination);
}

async function loadCharacters() {
    clearView();
    const session = readSession();
    if (!session) return location.replace("/login/");
    expiryTimer = setTimeout(() => leave("/login/?expired"), session.expiresAt - Date.now());
    roster.hidden = false;
    summary.textContent = "캐릭터를 불러오는 중입니다.";
    request = new AbortController();
    const { signal } = request;
    try {
        const response = await fetch("/api/characters", {
            headers: { Authorization: "Bearer " + session.accessToken },
            signal, cache: "no-store"
        });
        if (signal.aborted) return;
        if (response.status === 401 || response.status === 403) return leave("/login/?expired");
        if (!response.ok) throw new Error("Character lookup failed");
        const characters = await response.json();
        if (signal.aborted) return;
        for (const character of characters) {
            const row = rows.insertRow();
            for (const value of [character.displayName, character.level, character.className]) {
                row.insertCell().textContent = value;
            }
        }
        count.textContent = characters.length + "명";
        emptyGuide.hidden = characters.length > 0;
        summary.textContent = characters.length ? "" : "아직 등록된 캐릭터가 없습니다.";
    } catch {
        if (signal.aborted) return;
        summary.textContent = "캐릭터 목록을 불러오지 못했습니다.";
        retry.hidden = false;
    }
}

retry.addEventListener("click", loadCharacters);
document.querySelector("#logout").addEventListener("click", () => leave("/"));
window.addEventListener("pagehide", clearView);
window.addEventListener("pageshow", loadCharacters);
