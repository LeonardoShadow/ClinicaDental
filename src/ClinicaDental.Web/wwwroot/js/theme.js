(function () {
    "use strict";

    const STORAGE_KEY = "clinica-theme";
    const COOKIE_MAX_AGE_SECONDS = 31536000;
    let enhancedNavigationBound = false;

    function normalize(theme) {
        return theme === "dark" ? "dark" : "light";
    }

    function readCookieTheme() {
        try {
            const entries = document.cookie ? document.cookie.split(";") : [];
            for (let i = 0; i < entries.length; i += 1) {
                const pair = entries[i].trim();
                if (pair.startsWith(`${STORAGE_KEY}=`)) {
                    const value = decodeURIComponent(pair.slice(STORAGE_KEY.length + 1));
                    if (value === "dark" || value === "light") {
                        return value;
                    }
                }
            }
        } catch {
            // Cookies no accesibles.
        }
        return null;
    }

    function writeCookieTheme(theme) {
        try {
            document.cookie = `${STORAGE_KEY}=${theme}; path=/; max-age=${COOKIE_MAX_AGE_SECONDS}; SameSite=Lax`;
        } catch {
            // Cookies bloqueadas por el navegador.
        }
    }

    function readStoredTheme() {
        try {
            const saved = window.localStorage.getItem(STORAGE_KEY);
            if (saved === "dark" || saved === "light") {
                return saved;
            }
        } catch {
            // Almacenamiento bloqueado por el navegador.
        }

        const cookieTheme = readCookieTheme();
        if (cookieTheme) {
            return cookieTheme;
        }

        return window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches
            ? "dark"
            : "light";
    }

    function applyStoredTheme() {
        const theme = readStoredTheme();
        if (document.documentElement.getAttribute("data-theme") !== theme) {
            document.documentElement.setAttribute("data-theme", theme);
        }
        writeCookieTheme(theme);
        return theme;
    }

    function getTheme() {
        return applyStoredTheme();
    }

    function setTheme(theme) {
        const next = normalize(theme);
        document.documentElement.setAttribute("data-theme", next);
        try {
            window.localStorage.setItem(STORAGE_KEY, next);
        } catch {
            // Almacenamiento bloqueado por el navegador.
        }
        writeCookieTheme(next);
        return next;
    }

    function toggleTheme() {
        return setTheme(readStoredTheme() === "dark" ? "light" : "dark");
    }

    function bindBlazorEnhancedNavigation() {
        if (enhancedNavigationBound) {
            return;
        }
        if (window.Blazor && typeof window.Blazor.addEventListener === "function") {
            window.Blazor.addEventListener("enhancedload", applyStoredTheme);
            enhancedNavigationBound = true;
        }
    }

    applyStoredTheme();
    bindBlazorEnhancedNavigation();
    document.addEventListener("DOMContentLoaded", bindBlazorEnhancedNavigation);
    window.addEventListener("load", bindBlazorEnhancedNavigation);

    function downloadCsv(fileName, csvContent) {
        const safeName = String(fileName || "reporte.csv")
            .replace(/[^a-zA-Z0-9._-]/g, "_")
            .slice(0, 120);
        const finalName = safeName.toLowerCase().endsWith(".csv") ? safeName : `${safeName}.csv`;
        const blob = new Blob(["\uFEFF" + String(csvContent || "")], { type: "text/csv;charset=utf-8;" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = finalName;
        link.style.display = "none";
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }

    window.clinicaTheme = {
        get: getTheme,
        set: setTheme,
        toggle: toggleTheme
    };

    window.clinicaFiles = {
        downloadCsv: downloadCsv
    };
})();
