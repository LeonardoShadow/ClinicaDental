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
