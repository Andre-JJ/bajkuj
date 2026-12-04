const mobileMenu = document.querySelector(".mobile-menu");
const navigation = document.getElementById("prototype-navigation");
const mobileLayout = window.matchMedia("(max-width: 660px)");

function setNavigation(open) {
    navigation.hidden = !open;
    mobileMenu.setAttribute("aria-expanded", String(open));
}

function updateNavigation() {
    mobileMenu.hidden = !mobileLayout.matches;
    setNavigation(!mobileLayout.matches);
}

mobileMenu.addEventListener("click", () => setNavigation(navigation.hidden));
mobileLayout.addEventListener("change", updateNavigation);
updateNavigation();

const notificationMenu = document.querySelector("[data-notification-menu]");
const preferencesForm = document.getElementById("notification-preferences");
const preferenceKey = "bajkuj-notifications-" + notificationMenu.dataset.role;
const preferences = { renewal: true, ended: true, reminderDays: 7 };
const reminderDayOptions = [1, 3, 7, 14];

try {
    const saved = JSON.parse(localStorage.getItem(preferenceKey));
    for (const category of ["renewal", "ended"]) {
        if (typeof saved?.[category] === "boolean") {
            preferences[category] = saved[category];
        }
    }
    if (reminderDayOptions.includes(saved?.reminderDays)) {
        preferences.reminderDays = saved.reminderDays;
    }
} catch {
    // Use the defaults when local storage is unavailable.
}

function updateNotifications() {
    const items = [...notificationMenu.querySelectorAll("[data-notification]")];
    items.forEach((item) => {
        const outsideReminderWindow = item.dataset.notification === "renewal"
            && Number(item.dataset.daysUntilEnd) > preferences.reminderDays;
        item.hidden = !preferences[item.dataset.notification] || outsideReminderWindow;
    });
    const hasNotifications = items.some((item) => !item.hidden);
    notificationMenu.querySelector(".notification-dot").hidden = !hasNotifications;
    notificationMenu.querySelector("[data-notification-empty]").hidden = hasNotifications;
}

if (preferencesForm) {
    const reminderDays = document.getElementById("reminder-days");
    reminderDays.value = String(preferences.reminderDays);
    const options = [...preferencesForm.querySelectorAll("input[type=checkbox]")];
    options.forEach((option) => {
        option.checked = preferences[option.name];
    });
    preferencesForm.addEventListener("submit", (event) => {
        event.preventDefault();
        options.forEach((option) => {
            preferences[option.name] = option.checked;
        });
        preferences.reminderDays = Number(reminderDays.value);
        const status = document.querySelector("[data-preferences-status]");
        try {
            localStorage.setItem(preferenceKey, JSON.stringify(preferences));
            status.textContent = "Predvoľby boli uložené.";
        } catch {
            status.textContent = "Predvoľby platia na tejto stránke. Prehliadač ich nemohol uložiť.";
        }
        updateNotifications();
    });
}
updateNotifications();

const cardCheckout = document.getElementById("card-checkout");
if (cardCheckout) {
    const fields = [...cardCheckout.querySelectorAll("[data-test-value]")];
    const fillButton = cardCheckout.querySelector("[data-fill-test-card]");
    const message = cardCheckout.querySelector("[data-payment-message]");
    const digitsOnly = (value) => value.replace(/[^0-9]/g, "");
    const formatters = {
        "card-number": (digits) => digits.slice(0, 16).replace(/(\d{4})(?=\d)/g, "$1 "),
        "card-expiry": (digits, keepSlash) => {
            const month = digits.slice(0, 2);
            return digits.length > 2 || (digits.length === 2 && keepSlash)
                ? month + "/" + digits.slice(2, 4)
                : month;
        },
        "card-cvc": (digits) => digits.slice(0, 3)
    };

    fields.forEach((field) => {
        field.addEventListener("input", (event) => {
            const rawValue = field.value;
            const format = formatters[field.id];
            const keepSlash = !event.inputType?.startsWith("delete") || rawValue.includes("/");
            const formatted = format(digitsOnly(rawValue), keepSlash);
            if (formatted !== rawValue) {
                const digitsBeforeCaret = digitsOnly(rawValue.slice(0, field.selectionStart));
                const caret = format(digitsBeforeCaret, keepSlash).length;
                field.value = formatted;
                field.setSelectionRange(caret, caret);
            }
            field.setCustomValidity("");
            message.textContent = "";
        });
    });
    fillButton.addEventListener("click", () => {
        fields.forEach((field) => {
            field.value = field.dataset.testValue;
            field.setCustomValidity("");
        });
        message.textContent = "";
    });
    cardCheckout.addEventListener("submit", (event) => {
        event.preventDefault();
        const invalidField = fields.find((field) => field.value !== field.dataset.testValue);
        if (invalidField) {
            invalidField.setCustomValidity(cardCheckout.dataset.testError);
            invalidField.reportValidity();
            return;
        }
        cardCheckout.reset();
        message.textContent = message.dataset.success;
    });
    fillButton.hidden = false;
    cardCheckout.querySelector('button[type="submit"]').disabled = false;
}

const addAdminForm = document.getElementById("add-admin-form");
if (addAdminForm) {
    const dialog = document.getElementById("add-admin-dialog");
    const openButton = document.getElementById("open-add-admin");
    const status = document.getElementById("add-admin-status");
    const password = document.getElementById("new-admin-password");
    const confirmPassword = document.getElementById("new-admin-confirm-password");

    function clearPasswordMismatch() {
        confirmPassword.setCustomValidity("");
    }

    openButton.addEventListener("click", () => {
        status.textContent = "";
        dialog.showModal();
    });
    document.getElementById("cancel-add-admin").addEventListener("click", () => dialog.close());
    dialog.addEventListener("close", () => {
        addAdminForm.reset();
        clearPasswordMismatch();
    });
    password.addEventListener("input", clearPasswordMismatch);
    confirmPassword.addEventListener("input", clearPasswordMismatch);
    addAdminForm.addEventListener("submit", (event) => {
        event.preventDefault();
        if (password.value !== confirmPassword.value) {
            confirmPassword.setCustomValidity(confirmPassword.dataset.mismatchMessage);
            confirmPassword.reportValidity();
            return;
        }
        dialog.close();
        status.textContent = status.dataset.previewComplete;
    });
    openButton.hidden = false;
}

const profileKey = "bajkuj-profile-" + notificationMenu.dataset.role;
const profileForm = document.getElementById("profile-preferences");
const profileName = document.getElementById("profile-name");
const profileEmail = document.getElementById("profile-email");

function showProfileName(name) {
    document.querySelectorAll("[data-profile-name]").forEach((element) => {
        element.textContent = name;
    });
}

try {
    const saved = JSON.parse(localStorage.getItem(profileKey));
    if (typeof saved?.displayName === "string" && saved.displayName.trim() && saved.displayName.length <= 80) {
        showProfileName(saved.displayName);
        if (profileForm) {
            profileName.value = saved.displayName;
        }
    }
    if (profileForm && typeof saved?.contactEmail === "string" && saved.contactEmail.length <= 254) {
        profileEmail.value = saved.contactEmail;
    }
} catch {
    // Keep the preview profile when local storage is unavailable.
}

if (profileForm) {
    profileForm.addEventListener("submit", (event) => {
        event.preventDefault();
        profileName.value = profileName.value.trim();
        if (!profileForm.reportValidity()) {
            return;
        }
        const profile = { displayName: profileName.value, contactEmail: profileEmail.value.trim() };
        showProfileName(profile.displayName);
        const status = document.querySelector("[data-profile-status]");
        try {
            localStorage.setItem(profileKey, JSON.stringify(profile));
            status.textContent = "Ukážkový profil bol uložený.";
        } catch {
            status.textContent = "Profil platí na tejto stránke. Prehliadač ho nemohol uložiť.";
        }
    });
}

document.addEventListener("click", (event) => {
    if (!notificationMenu.contains(event.target)) {
        notificationMenu.open = false;
    }
});
notificationMenu.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && notificationMenu.open) {
        notificationMenu.open = false;
        notificationMenu.querySelector("summary").focus();
    }
});

function openLinkedAgreement() {
    const agreement = document.getElementById(window.location.hash.slice(1));
    if (agreement instanceof HTMLDetailsElement) {
        agreement.open = true;
        agreement.scrollIntoView({ block: "nearest" });
    }
}
window.addEventListener("hashchange", openLinkedAgreement);
openLinkedAgreement();

document.querySelectorAll("select[data-filter]").forEach((select) => {
    const container = document.getElementById(select.dataset.filter);
    const empty = select.dataset.empty && document.getElementById(select.dataset.empty);
    const search = document.querySelector(`[data-filter-search="${select.dataset.filter}"]`);
    const rows = [...container.querySelectorAll("[data-filter-value]")];

    function updateFilter() {
        const query = search?.value.trim().toLocaleLowerCase() ?? "";

        rows.forEach((row) => {
            const matchesAvailability = !select.value || row.dataset.filterValue === select.value;
            const matchesSearch = !query || (row.dataset.searchValue ?? "").toLocaleLowerCase().includes(query);
            row.hidden = !matchesAvailability || !matchesSearch;
        });

        if (empty) {
            empty.hidden = rows.some((row) => !row.hidden);
        }
    }

    select.addEventListener("change", updateFilter);
    search?.addEventListener("input", updateFilter);
    updateFilter();
});

const feedbackForm = document.getElementById("feedback-form");

if (feedbackForm) {
    feedbackForm.addEventListener("submit", (event) => {
        event.preventDefault();

        const comment = document.getElementById("feedback-comment");
        if (!comment.value.trim()) {
            comment.focus();
            document.getElementById("feedback-confirmation").textContent = "Zadajte komentár.";
            return;
        }

        const topic = document.getElementById("feedback-topic").value;
        const rating = document.getElementById("feedback-rating").value.split(" ")[0];
        const item = document.createElement("li");
        const heading = document.createElement("strong");
        const body = document.createElement("p");

        heading.textContent = topic + " · " + rating + " / 5";
        body.textContent = comment.value.trim();
        item.append(heading, body);
        document.getElementById("feedback-history").prepend(item);
        document.getElementById("feedback-confirmation").textContent = "Hodnotenie bolo pridané do náhľadu.";
        feedbackForm.reset();
    });
}
