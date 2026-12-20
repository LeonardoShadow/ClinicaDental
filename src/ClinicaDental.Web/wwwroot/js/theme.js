(function () {
    "use strict";

    const STORAGE_KEY = "clinica-theme";

    function normalize(theme) {
        return theme === "dark" ? "dark" : "light";
    }

    function getTheme() {
        const current = document.documentElement.getAttribute("data-theme");
        if (current === "dark" || current === "light") {
            return current;
        }

        try {
            const saved = window.localStorage.getItem(STORAGE_KEY);
            if (saved === "dark" || saved === "light") {
                return saved;
            }
        } catch {
            // Almacenamiento bloqueado por el navegador.
        }

        return window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches
            ? "dark"
            : "light";
    }

    function setTheme(theme) {
        const next = normalize(theme);
        document.documentElement.setAttribute("data-theme", next);
        try {
            window.localStorage.setItem(STORAGE_KEY, next);
        } catch {
            // Almacenamiento bloqueado por el navegador.
        }
        return next;
    }

    function toggleTheme() {
        return setTheme(getTheme() === "dark" ? "light" : "dark");
    }

    window.clinicaTheme = {
        get: getTheme,
        set: setTheme,
        toggle: toggleTheme
    };
})();
