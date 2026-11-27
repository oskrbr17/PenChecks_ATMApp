"use strict";

const money = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
const $ = (id) => document.getElementById(id);

const state = { accounts: [] };

/** Thin API client. Throws Error(message) using the server's problem-details `detail`. */
async function api(path, options) {
  const res = await fetch(path, {
    headers: { "Content-Type": "application/json" },
    ...options,
  });
  const body = await res.json().catch(() => null);
  if (!res.ok) {
    throw new Error(body?.detail ?? `Request failed (${res.status}).`);
  }
  return body;
}

function setMessage(text, kind) {
  const el = $("message");
  el.textContent = text;
  el.className = kind ?? "";
}

function option(value, text) {
  const o = document.createElement("option");
  o.value = value;
  o.textContent = text;
  return o;
}

function fillSelect(select, accounts, keepValue) {
  const previous = keepValue ? select.value : null;
  select.replaceChildren(...accounts.map((a) => option(a.id, a.name)));
  if (previous && accounts.some((a) => a.id === previous)) select.value = previous;
}

function renderAccounts() {
  $("accounts").replaceChildren(
    ...state.accounts.map((a) => {
      const card = document.createElement("div");
      card.className = "card";
      const name = document.createElement("div");
      name.className = "name";
      name.textContent = a.name;
      const bal = document.createElement("div");
      bal.className = "balance";
      bal.textContent = money.format(a.balance);
      card.append(name, bal);
      return card;
    })
  );
  fillSelect($("account"), state.accounts, true);
  fillSelect($("to-account"), state.accounts, true);
  fillSelect($("history-account"), state.accounts, true);
  syncTransferTarget();
}

/** Keep the "to" account different from the "from" account when possible. */
function syncTransferTarget() {
  const from = $("account").value;
  const to = $("to-account");
  if (to.value === from) {
    const other = state.accounts.find((a) => a.id !== from);
    if (other) to.value = other.id;
  }
}

async function renderHistory() {
  const id = $("history-account").value;
  if (!id) return;
  const items = await api(`/api/v1/accounts/${encodeURIComponent(id)}/transactions`);
  const body = $("history-body");
  body.replaceChildren(
    ...items.map((t) => {
      const credit = t.type === "Deposit" || t.type === "TransferIn";
      const tr = document.createElement("tr");
      const cells = [
        new Date(t.timestamp).toLocaleString(),
        t.description,
        (credit ? "+" : "−") + money.format(t.amount),
        money.format(t.balanceAfter),
      ];
      cells.forEach((text, i) => {
        const td = document.createElement("td");
        td.textContent = text;
        if (i >= 2) td.className = "num";
        if (i === 2) td.classList.add(credit ? "credit" : "debit");
        tr.append(td);
      });
      return tr;
    })
  );
  $("history-empty").hidden = items.length > 0;
}

async function refresh() {
  state.accounts = await api("/api/v1/accounts");
  renderAccounts();
  await renderHistory();
}

function updateFormForAction() {
  const action = $("action").value;
  $("to-field").hidden = action !== "transfer";
  $("account-label").textContent = action === "transfer" ? "From account" : "Account";
}

async function submit(event) {
  event.preventDefault();
  const action = $("action").value;
  const account = $("account").value;
  const amount = Number($("amount").value);

  if (!Number.isFinite(amount) || amount <= 0) {
    setMessage("Enter an amount greater than zero.", "error");
    return;
  }

  const button = $("submit");
  button.disabled = true;
  try {
    if (action === "transfer") {
      await api("/api/v1/transfers", {
        method: "POST",
        body: JSON.stringify({ fromAccountId: account, toAccountId: $("to-account").value, amount }),
      });
    } else {
      await api(`/api/v1/accounts/${encodeURIComponent(account)}/${action}`, {
        method: "POST",
        body: JSON.stringify({ amount }),
      });
    }
    $("amount").value = "";
    setMessage(`${money.format(amount)} ${action} completed.`, "ok");
    await refresh();
  } catch (err) {
    setMessage(err.message, "error");
  } finally {
    button.disabled = false;
  }
}

$("tx-form").addEventListener("submit", submit);
$("action").addEventListener("change", updateFormForAction);
$("account").addEventListener("change", syncTransferTarget);
$("history-account").addEventListener("change", () =>
  renderHistory().catch((e) => setMessage(e.message, "error"))
);

updateFormForAction();
refresh().catch((e) => setMessage(e.message, "error"));
