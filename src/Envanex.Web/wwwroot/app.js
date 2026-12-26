// What a server cannot do for a page. Each part watches the document, so it works for whatever is on the page
// now and needs no word from the component that brought it.

// The page can be used before its connection stands. When it does, Blazor puts elements of its own in the place of
// the first HTML. What a quick reader has done by then goes over to them: the focus stays at its stop, and what was
// typed or chosen is told to the circuit as if it had just happened.
carryOverFromTheFirstHtml();

function carryOverFromTheFirstHtml() {
    const page = document.querySelector(".shell");

    if (!page) {
        return;
    }

    // The site's own. What an extension of the browser or a virus scanner adds to a page stands outside the shell.
    const controls = ".skip-link, .shell :is(a[href], button, input, select, [tabindex='0'])";
    const first = [...document.querySelectorAll(controls)];
    const changed = new Set();
    let focused = document.activeElement;

    const untilThen = new AbortController();
    const listen = (name, listener) => document.addEventListener(name, listener, { signal: untilThen.signal });

    listen("input", (event) => changed.add(event.target));
    listen("focusin", (event) => { focused = event.target; });
    listen("focusout", () => setTimeout(() => {
        // Some browsers say that the focus has left when they take the element away as well. That is not the reader.
        if (page.isConnected) {
            focused = document.activeElement;
        }
    }));

    new MutationObserver((_, observer) => {
        if (page.isConnected || !document.querySelector(".shell")) {
            return;
        }

        observer.disconnect();
        untilThen.abort();
        const second = document.querySelectorAll(controls);

        first.forEach((then, index) => {
            const now = second[index];

            if (now?.tagName !== then.tagName) {
                return;
            }

            // The field can hold a text from before this script ran.
            if (changed.has(then) || (then.type === "search" && then.value !== then.defaultValue)) {
                repeat(then, now);
            }

            if (then === focused) {
                now.focus({ preventScroll: true });

                if (then.type === "search") {
                    now.setSelectionRange(then.selectionStart, then.selectionEnd);
                }
            }
        });
    }).observe(document.body, { childList: true, subtree: true });
}

function repeat(then, now) {
    if (then.type === "radio") {
        if (then.checked) {
            now.click();
        }

        return;
    }

    now.value = then.value;
    now.dispatchEvent(new Event(then.tagName === "SELECT" ? "change" : "input", { bubbles: true }));
}

// "Kodu kopyala": a button with data-copy puts its value on the clipboard and says so for a moment.
document.addEventListener("click", async (event) => {
    const button = event.target.closest?.("[data-copy]");

    if (!button || !await copy(button.dataset.copy)) {
        return;
    }

    clearTimeout(button.copiedTimer);
    button.dataset.copied = "";
    announce(button, "Kod kopyalandı");
    button.copiedTimer = setTimeout(() => {
        delete button.dataset.copied;
        announce(button, "");
    }, 2000);
});

async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);

        return true;
    } catch {
        // No clipboard on a page without https, or no permission: the older way still works there. It needs a
        // text that is selected, and with it the focus.
        const focused = document.activeElement;
        const field = document.createElement("textarea");
        field.value = text;
        field.className = "visually-hidden";
        document.body.append(field);
        field.select();
        const isCopied = document.execCommand("copy");
        field.remove();
        focused?.focus();

        return isCopied;
    }
}

function announce(button, text) {
    const status = button.parentElement.querySelector("[data-copy-status]");

    if (status) {
        status.textContent = text;
    }
}

// Tab leaves Radzen's grid at the first press. The grid holds back every key until its server has told it
// not to, Tab among them, so without this the first Tab after an arrow key does nothing. Here the key
// never reaches Blazor, and the browser moves the focus as it always does.
document.addEventListener("keydown", (event) => {
    if (event.key === "Tab" && event.target.matches?.(".rz-data-grid-data")) {
        event.stopPropagation();
    }
}, true);

// The arrow keys move a mark through the grid's rows, not the focus, so the browser does not scroll along.
new MutationObserver((changes) => {
    for (const { target } of changes) {
        const row = document.getElementById(target.getAttribute("aria-activedescendant"));
        row?.scrollIntoView({ block: "nearest" });
    }
}).observe(document, { subtree: true, attributeFilter: ["aria-activedescendant"] });
