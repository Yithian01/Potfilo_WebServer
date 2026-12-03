"use strict";

const byId = (id) => document.getElementById(id);
const themeToggle = byId("theme-toggle");
const themeKey = "potfilo-admin-theme";
const loginPanel = byId("login-panel");
const loginForm = byId("login-form");
const loginButton = byId("login-button");
const loginStatus = byId("login-status");
const logout = byId("logout");
const workspace = byId("workspace");
const accounts = byId("accounts");
const characters = byId("characters");
const characterSort = byId("character-sort");
const characterSortControls = byId("character-sort-controls");
const characterDetail = byId("character-detail");
const itemsPanel = byId("items-panel");
const items = byId("items");
const charactersStatus = byId("characters-status");
const itemsStatus = byId("items-status");
const accountPath = "/api/admin/accounts";
const dateFormat = new Intl.DateTimeFormat("ko-KR", { dateStyle: "medium", timeStyle: "medium" });

let accessToken = null;
let characterRequest;
let itemRequest;
let characterRows = [];

function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    themeToggle.setAttribute("aria-pressed", String(theme === "dark"));
}

try {
    applyTheme(localStorage.getItem(themeKey) === "dark" ? "dark" : "light");
} catch {
    applyTheme("light");
}
byId("theme-fonts").media = "all";

themeToggle.addEventListener("click", () => {
    const theme = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
    applyTheme(theme);
    try {
        localStorage.setItem(themeKey, theme);
    } catch {
        // The current page can still change themes when storage is unavailable.
    }
});

function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
}

function setStatus(node, message = "", isError = false) {
    node.textContent = message;
    node.toggleAttribute("data-error", isError);
}

function renderProperties(entries) {
    const properties = element("dl", "record-properties");
    for (const [label, value, isCode] of entries) {
        const description = element("dd");
        description.append(isCode ? element("code", "", value) : String(value));
        properties.append(element("dt", "", label), description);
    }
    return properties;
}

function clearCharacterSelection() {
    itemRequest?.abort();
    characterDetail.querySelector("dl")?.remove();
    characterDetail.hidden = true;
    items.replaceChildren();
    itemsPanel.hidden = true;
    byId("item-character").textContent = "";
    setStatus(itemsStatus);
}

function clearCharacterList() {
    characterRows = [];
    characters.replaceChildren();
    characterSortControls.hidden = true;
    clearCharacterSelection();
}

function sortCharacterRows() {
    const sortByLevel = characterSort.value === "level";
    characterRows.sort((left, right) => {
        const byDeleted = Number(left.deleted) - Number(right.deleted);
        const byLevel = right.level - left.level;
        const byRecent = left.lastPlayed === right.lastPlayed ? 0 : right.lastPlayed - left.lastPlayed;
        return byDeleted || (sortByLevel ? byLevel || byRecent : byRecent || byLevel);
    });
    characters.replaceChildren(...characterRows.map(({ row }) => row));
}

characterSort.addEventListener("change", sortCharacterRows);

function showCharacterDetail(character) {
    characterDetail.querySelector("dl")?.remove();
    const date = (value) => value ? dateFormat.format(new Date(value)) : "—";
    characterDetail.append(renderProperties([
        ["이름", character.displayName],
        ["직업", character.className],
        ["직업 키", character.classKey, true],
        ["레벨", character.level],
        ["현재 경험치", character.experience.toLocaleString("ko-KR")],
        ["데이터 버전", character.revision.toLocaleString("ko-KR")],
        ["상태", character.deletedAt ? "삭제됨" : "미삭제"],
        ["생성 시각", date(character.createdAt)],
        ["마지막 플레이", character.lastPlayedAt ? date(character.lastPlayedAt) : "플레이 기록 없음"],
        ["삭제 시각", date(character.deletedAt)],
        ["캐릭터 ID", character.characterId, true],
        ["계정 ID", character.accountId, true]
    ]));
    characterDetail.hidden = false;
}

function buttonRow(list, title, description, select) {
    const row = element("li");
    const button = element("button", "selection");
    button.type = "button";
    button.setAttribute("aria-pressed", "false");
    button.append(element("span", "selection-title", title), element("span", "selection-meta", description));
    button.addEventListener("click", () => {
        list.querySelector('[aria-pressed="true"]')?.setAttribute("aria-pressed", "false");
        button.setAttribute("aria-pressed", "true");
        select();
    });
    row.append(button);
    list.append(row);
    return button;
}

function resetSession(message, isError = false) {
    accessToken = null;
    characterRequest?.abort();
    accounts.replaceChildren();
    clearCharacterList();
    characterSort.value = "recent";
    workspace.hidden = true;
    logout.hidden = true;
    loginPanel.hidden = false;
    setStatus(loginStatus, message, isError);
    byId("user-name").focus();
}

function adminFetch(path, token, signal) {
    return fetch(path, { headers: { Authorization: `Bearer ${token}` }, signal });
}

async function readAdminList(path, controller, status, onResult) {
    try {
        const response = await adminFetch(path, accessToken, controller.signal);
        if (controller.signal.aborted) return;
        if (response.status === 401 || response.status === 403) {
            resetSession(response.status === 401
                ? "로그인이 만료되었습니다. 다시 로그인하세요."
                : "관리자 권한이 없습니다.", true);
            return;
        }
        if (response.status === 404) {
            setStatus(status, "선택한 데이터를 찾을 수 없습니다.", true);
            return;
        }
        if (!response.ok) throw new Error("Admin request failed");
        const result = await response.json();
        if (!controller.signal.aborted) onResult(result);
    } catch {
        if (!controller.signal.aborted) {
            setStatus(status, "불러오지 못했습니다. 목록에서 다시 선택하세요.", true);
        }
    }
}

function showAccounts(list) {
    accounts.replaceChildren();
    byId("account-count").textContent = `${list.length}명`;
    setStatus(byId("accounts-status"), list.length ? "" : "조회할 다른 계정이 없습니다.");
    for (const account of list) {
        const state = account.deletedAt ? "탈퇴" : account.isEnabled ? "활성" : "비활성";
        buttonRow(accounts, account.loginName, state, () => loadCharacters(account));
    }
    byId("character-account").textContent = "";
    setStatus(charactersStatus, "유저를 선택하세요.");
}

function loadCharacters(account) {
    characterRequest?.abort();
    characterRequest = new AbortController();
    clearCharacterList();
    byId("character-account").textContent = account.loginName;
    setStatus(charactersStatus, "캐릭터를 불러오는 중입니다.");

    const path = `${accountPath}/${encodeURIComponent(account.accountId)}/characters`;
    return readAdminList(path, characterRequest, charactersStatus, (list) => {
        setStatus(charactersStatus, list.length ? "" : "보유한 캐릭터가 없습니다.");
        characterRows = list.map((character) => {
            const deleted = Boolean(character.deletedAt);
            const state = deleted ? "삭제됨" : "미삭제";
            const playHistory = character.lastPlayedAt ? "" : " · 플레이 기록 없음";
            const description = `${character.className} · 레벨 ${character.level} · 경험치 ${character.experience.toLocaleString("ko-KR")} · ${state}${playHistory}`;
            const button = buttonRow(characters, character.displayName, description, () => {
                showCharacterDetail(character);
                loadItems(path, character);
            });
            button.classList.toggle("selection-deleted", deleted);
            return {
                row: button.parentElement,
                deleted,
                level: character.level,
                lastPlayed: character.lastPlayedAt ? Date.parse(character.lastPlayedAt) : -Infinity
            };
        });
        sortCharacterRows();
        characterSortControls.hidden = list.length === 0;
    });
}

function loadItems(characterPath, character) {
    itemRequest?.abort();
    itemRequest = new AbortController();
    items.replaceChildren();
    byId("item-character").textContent = character.displayName;
    setStatus(itemsStatus, "아이템을 불러오는 중입니다.");
    itemsPanel.hidden = false;

    const path = `${characterPath}/${encodeURIComponent(character.characterId)}/items`;
    return readAdminList(path, itemRequest, itemsStatus, (list) => {
        setStatus(itemsStatus, list.length ? "" : "보유한 아이템이 없습니다.");
        if (list.length) {
            renderItemGroup("장착", list.filter((item) => item.location === "equipped"));
            renderItemGroup("가방", list.filter((item) => item.location === "bag"));
        }
    });
}

function renderItemGroup(title, list) {
    const group = element("section", "item-group");
    group.append(element("h3", "", `${title} (${list.length})`));
    if (!list.length) group.append(element("p", "status", "아이템이 없습니다."));
    for (const item of list) group.append(renderItem(item));
    items.append(group);
}

function renderItem(item) {
    const card = element("details", "item");
    const location = item.location === "equipped" ? item.slotKey : `가방 (${item.gridX}, ${item.gridY})`;
    card.append(
        element("summary", "", item.definitionKey),
        element("p", "item-meta", `${location} · ${item.qualityKey} · 수량 ${item.quantity}`)
    );
    card.append(renderProperties([
        ["아이템 레벨", item.itemLevel],
        ["요구 레벨", item.requiredLevel],
        ["크기", `${item.gridWidth} × ${item.gridHeight}`],
        ["양손 장비", item.twoHanded ? "예" : "아니요"],
        ["인스턴스 ID", item.itemUid, true],
        ["Unreal 에셋", item.ueAssetKey, true]
    ]));

    if (!item.affixes.length) {
        card.append(element("p", "status", "접두·접미사가 없습니다."));
        return card;
    }

    const affixes = element("ul", "affixes");
    for (const affix of item.affixes) {
        const kind = affix.affixKind === "Prefix" ? "접두사" : "접미사";
        const row = element("li", "", `${kind} · ${affix.displayNameSource || affix.affixKey}`);
        for (const modifier of affix.modifiers) {
            row.append(element("span", "affix-modifier",
                `${modifier.statKey} · ${modifier.operationKey} · ${modifier.statValue}`));
        }
        affixes.append(row);
    }
    card.append(affixes);
    return card;
}

loginForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (loginButton.disabled) return;
    const credentials = Object.fromEntries(new FormData(loginForm));
    byId("password").value = "";
    loginButton.disabled = true;
    setStatus(loginStatus, "로그인 중입니다.");

    try {
        const login = await fetch("/api/auth/login", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(credentials)
        });
        if (login.status === 401 || login.status === 422) {
            setStatus(loginStatus, "아이디와 비밀번호를 확인하세요.", true);
            return;
        }
        if (!login.ok) throw new Error("Login failed");
        const { accessToken: token } = await login.json();
        const response = await adminFetch(accountPath, token);
        if (response.status === 403) {
            setStatus(loginStatus, "관리자 권한이 없습니다.", true);
            return;
        }
        if (!response.ok) throw new Error("Account request failed");

        showAccounts(await response.json());
        accessToken = token;
        loginForm.reset();
        loginPanel.hidden = true;
        workspace.hidden = false;
        logout.hidden = false;
        byId("workspace-title").focus();
    } catch {
        setStatus(loginStatus, "로그인할 수 없습니다. 잠시 후 다시 시도하세요.", true);
    } finally {
        loginButton.disabled = false;
    }
});

logout.addEventListener("click", () => resetSession("로그아웃되었습니다."));
