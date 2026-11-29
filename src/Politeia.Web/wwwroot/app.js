// Petites aides d'interface appelées depuis Blazor.
window.politeia = {
    scrollToId: function (id) {
        const el = document.getElementById(id);
        if (el) el.scrollIntoView({ behavior: "smooth", block: "start" });
    },
    // Même seuil que le tiroir de navigation (Breakpoint.Md de MudBlazor).
    isNarrow: function () {
        return window.matchMedia("(max-width: 959.98px)").matches;
    },
    // Préférences d'affichage propres au navigateur (ex. bulle de Plito repliée).
    getPref: function (key) {
        try { return localStorage.getItem(key); } catch { return null; }
    },
    setPref: function (key, value) {
        try {
            if (value === null || value === undefined) localStorage.removeItem(key);
            else localStorage.setItem(key, value);
        } catch { /* stockage bloqué : sans conséquence */ }
    }
};
