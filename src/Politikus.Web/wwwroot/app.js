// Petites aides d'interface appelées depuis Blazor.
window.politikus = {
    scrollToId: function (id) {
        const el = document.getElementById(id);
        if (el) el.scrollIntoView({ behavior: "smooth", block: "start" });
    }
};
