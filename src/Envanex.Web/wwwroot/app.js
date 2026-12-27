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

    // Whatever can have the focus. The skip link gives it to main, which is no control.
    const stops = "a[href], button, input, select, [tabindex]";
    const first = byName(document.querySelectorAll(stops));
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
        const second = byName(document.querySelectorAll(stops));

        first.forEach((then, name) => {
            const now = second.get(name);

            if (!now) {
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

        followThePages();
    }).observe(document.body, { childList: true, subtree: true });
}

// Every stop under a name that the first HTML and the circuit share: what it is, and its number among its like. A
// number among all of them would not do. An extension of the browser may have put a button of its own between two of
// the site's, and "Aktif" would be taken for "Pasif".
function byName(stops) {
    const named = new Map();

    for (const stop of stops) {
        const value = stop.type === "radio" ? stop.value : "";
        const like = [stop.tagName, stop.type, stop.name || stop.className, value, stop.getAttribute("href")].join(" ");
        let number = 1;

        while (named.has(`${like} ${number}`)) {
            number++;
        }

        named.set(`${like} ${number}`, stop);
    }

    return named;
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

// From the circuit's first page on, the focus follows the pages. When one comes, or something in its place, its heading
// takes the focus, and on the way back from a product that product's row does. Either can be late, because its data is.
// Then it leaves the focus to a reader who has put it somewhere since, and only the browser knows about that.
function followThePages() {
    let heading = document.querySelector(".page-heading");
    let row = null;
    let next = [];
    let last = null;

    new MutationObserver(() => {
        const headingNow = document.querySelector(".page-heading");
        const rowNow = document.querySelector("[data-last-opened]");

        if (headingNow !== heading) {
            // Where the last page leaves the focus: nowhere, or on a control that stays, such as the logo.
            last = heading ? document.activeElement : last;
            heading = headingNow;
            next = [heading];
        }

        if (rowNow !== row) {
            row = rowNow;
            next.push(row);
        }

        // Nothing outside an open dialog can have the focus. The observer hears of it when the dialog closes.
        if (document.querySelector("dialog[open]")) {
            return;
        }

        for (const element of next.filter(Boolean)) {
            if (document.activeElement === document.body || document.activeElement === last) {
                // The browser scrolls to a row. On a wide window its link is hidden, and the heading keeps the focus.
                element.focus({ preventScroll: element === heading });
                last = document.activeElement;
            }
        }

        next = [];
    }).observe(document.body, { childList: true, subtree: true, attributeFilter: ["open"] });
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

// "Etiketi yazdır": a button with data-print-label has the browser print the page. While data-print is on the page, app.css
// leaves nothing on the paper but the label. The browser names a PDF after the title, which is the product's code then.
let untilBack = new AbortController();

document.addEventListener("click", (event) => {
    const button = event.target.closest?.("[data-print-label]");

    if (!button) {
        return;
    }

    // Not every click comes from a pointer or a key. So the last print may still wait for a sign of its reader.
    untilBack.abort();

    // Blazor writes the title and holds on to the texts in it. So they change here, and no new one takes their place.
    const texts = [...document.head.querySelector("title").childNodes];
    const title = texts.map((text) => text.data);
    const code = texts.map((_, index) => (index === 0 ? button.dataset.printLabel : ""));
    const rename = (from, to) => texts.forEach((text, index) => {
        text.data = text.data === from[index] ? to[index] : text.data;
    });

    document.documentElement.dataset.print = "";
    rename(title, code);

    // The page stands still in here until the dialog is closed, and its connection with it. If that is lost meanwhile, it
    // comes back like any other (ReconnectModal.razor.js).
    print();

    // Chrome on Android did not wait like that before version 151. There the dialog has only just opened by now, and the
    // browser lays the page out for the paper with every change in it. So the page stays ready for that until its reader
    // is back on it.
    untilBack = new AbortController();
    untilBack.signal.addEventListener("abort", () => {
        delete document.documentElement.dataset.print;
        rename(code, title);
    });

    for (const sign of ["focus", "pointerdown", "pointermove", "keydown"]) {
        addEventListener(sign, () => untilBack.abort(), { capture: true, signal: untilBack.signal });
    }
});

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
