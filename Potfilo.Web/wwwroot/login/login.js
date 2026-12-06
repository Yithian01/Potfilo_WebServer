import { readSession, saveSession } from "../shared/auth.js";

const form = document.querySelector("#login");
const fields = form.querySelector("fieldset");
const password = document.querySelector("#password");
const status = document.querySelector("#status");
window.addEventListener("pageshow", () => {
    if (readSession()) return location.replace("/account/");
    fields.disabled = false;
    status.textContent = new URLSearchParams(location.search).has("expired")
        ? "로그인 상태를 다시 확인하려면 로그인해 주세요." : "";
});

form.addEventListener("submit", async event => {
    event.preventDefault();
    if (fields.disabled) return;
    fields.disabled = true;
    status.textContent = "로그인 중입니다.";
    try {
        const response = await fetch("/api/auth/login", {
            method: "POST", cache: "no-store",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ userName: document.querySelector("#user").value.trim(), password: password.value })
        });
        if (response.status === 401 || response.status === 422) {
            status.textContent = "아이디와 비밀번호를 확인해 주세요.";
        } else {
            if (!response.ok) throw new Error("Login failed");
            saveSession(await response.json());
            location.replace("/account/");
            return;
        }
    } catch {
        status.textContent = "로그인하지 못했습니다. 연결 상태와 브라우저 저장소 설정을 확인해 주세요.";
    } finally {
        password.value = "";
    }
    fields.disabled = false;
    password.focus();
});
