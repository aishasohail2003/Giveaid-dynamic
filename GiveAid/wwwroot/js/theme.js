(function () {
    var key = "giveaid-theme";

    function current() {
        return document.documentElement.getAttribute("data-theme") === "dark" ? "dark" : "light";
    }

    function labelFor(theme) {
        return theme === "dark" ? "Switch to light mode" : "Switch to dark mode";
    }

    function apply(theme, persist) {
        document.documentElement.setAttribute("data-theme", theme);
        document.documentElement.setAttribute("data-bs-theme", theme);
        if (persist) {
            try { localStorage.setItem(key, theme); } catch (e) { }
        }
        var label = labelFor(theme);
        document.querySelectorAll("[data-theme-toggle]").forEach(function (button) {
            button.setAttribute("aria-pressed", theme === "dark" ? "true" : "false");
            button.setAttribute("aria-label", label);
            button.setAttribute("title", theme === "dark" ? "Light mode" : "Dark mode");
        });
        try {
            window.dispatchEvent(new CustomEvent("giveaid:themechange", { detail: { theme: theme } }));
        } catch (e) { }
    }

    document.addEventListener("click", function (event) {
        var button = event.target.closest("[data-theme-toggle]");
        if (!button) return;
        apply(current() === "dark" ? "light" : "dark", true);
    });

    apply(current(), false);
    requestAnimationFrame(function () {
        document.documentElement.classList.add("theme-ready");
    });

    var media = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;
    if (media && media.addEventListener) {
        media.addEventListener("change", function (event) {
            var saved = null;
            try { saved = localStorage.getItem(key); } catch (e) { }
            if (saved !== "dark" && saved !== "light") {
                apply(event.matches ? "dark" : "light", false);
            }
        });
    }
})();
