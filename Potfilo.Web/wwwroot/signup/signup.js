"use strict";

const form = document.querySelector("#signup");
const fields = form.querySelector("fieldset");
const button = form.querySelector("button");
const userName = document.querySelector("#userName");
const password = document.querySelector("#password");
const confirmation = document.querySelector("#confirm");
const statusMessage = document.querySelector("#status");
const nameRule = "아이디를 1~128자로 입력해 주세요.";
const passwordRule = "비밀번호를 공백만으로 구성하지 말고 8~128자로 입력해 주세요.";

function setError(input, message) {
    document.getElementById(input.id + "-error").textContent = message;
    input.setAttribute("aria-invalid", String(Boolean(message)));
}

form.addEventListener("input", event => {
    setError(event.target, "");
    statusMessage.textContent = "";
});

form.addEventListener("submit", async event => {
    event.preventDefault();
    if (fields.disabled) return;

    userName.value = userName.value.trim();
    setError(userName, userName.value && userName.value.length <= 128 ? "" : nameRule);
    const validPassword = password.value.trim() && password.value.length >= password.minLength && password.value.length <= 128;
    setError(password, validPassword ? "" : passwordRule);
    setError(confirmation, confirmation.value && confirmation.value === password.value ? "" : "같은 비밀번호를 다시 입력해 주세요.");
    statusMessage.textContent = "";
    const invalid = form.querySelector('[aria-invalid="true"]');
    if (invalid) {
        invalid.focus();
        return;
    }

    fields.disabled = true;
    button.textContent = "가입 중…";
    try {
        const response = await fetch("/api/auth/register", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ userName: userName.value, password: password.value })
        });
        if (response.status === 201) {
            const { loginName } = await response.json();
            if (typeof loginName !== "string" || !loginName) throw new Error("Missing login name");
            form.reset();
            document.querySelector("#login-name").textContent = loginName;
            document.querySelector("#registration").hidden = true;
            document.querySelector("#success").hidden = false;
            document.querySelector("#success-title").focus();
        } else if (response.status === 409) {
            setError(userName, "이미 사용 중인 아이디입니다.");
        } else if (response.status === 422) {
            const { errors } = await response.json();
            for (const key of Object.keys(errors ?? {})) {
                switch (key.toLowerCase()) {
                    case "username": setError(userName, nameRule); break;
                    case "password": setError(password, passwordRule); break;
                }
            }
            if (!form.querySelector('[aria-invalid="true"]')) {
                statusMessage.textContent = "입력한 계정 정보를 확인해 주세요.";
            }
        } else {
            throw new Error("Unexpected registration response");
        }
    } catch {
        statusMessage.textContent = "가입 결과를 확인하지 못했습니다. 연결 상태를 확인하고 다시 시도해 주세요.";
    } finally {
        fields.disabled = false;
        button.textContent = "가입하기";
        form.querySelector('[aria-invalid="true"]')?.focus();
    }
});

fields.disabled = false;
