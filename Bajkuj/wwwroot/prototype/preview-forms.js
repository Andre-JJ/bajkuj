document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!form.matches("[data-preview-form]") || event.defaultPrevented) {
        return;
    }
    event.preventDefault();

    if (form.dataset.previewAccount === "open") {
        document.cookie = "bajkuj-preview=1; Path=/; SameSite=Lax";
    } else if (form.dataset.previewAccount === "close") {
        document.cookie = "bajkuj-preview=; Path=/; Max-Age=0; SameSite=Lax";
    }

    if (form.dataset.previewNext) {
        const next = new URL(form.dataset.previewNext, window.location.href);
        if (form.hasAttribute("data-rental-form")) {
            next.searchParams.set("term", form.elements.term.value);
        }
        window.location.assign(next);
    } else {
        const status = form.querySelector("[data-preview-status]");
        if (status) {
            status.textContent = form.dataset.previewMessage;
            status.hidden = false;
        }
    }
});
